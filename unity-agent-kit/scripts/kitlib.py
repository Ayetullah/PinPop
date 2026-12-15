"""Read-only validation helpers for the portable kit (Python 3.11+)."""

from __future__ import annotations

import hashlib
import json
import re
import stat
import tomllib
import zipfile
from dataclasses import dataclass, field
from pathlib import Path, PurePosixPath
from urllib.parse import unquote, urlsplit

KIT_NAME = "unity-agent-kit"
MANIFEST_NAME = "MANIFEST.json"
BEGIN = "<!-- unity-agent-kit:begin -->"
END = "<!-- unity-agent-kit:end -->"
TOKEN = re.compile(r"\{\{\s*[a-zA-Z_][a-zA-Z0-9_]*\s*\}\}")
SHA = re.compile(r"[0-9a-f]{64}\Z")
SLUG = re.compile(r"[a-z][a-z0-9_-]*\Z")


class KitError(ValueError):
    """Invalid or unsafe kit input."""


@dataclass
class Report:
    errors: list[str] = field(default_factory=list)
    drift: list[str] = field(default_factory=list)
    checked: int = 0

    @property
    def ok(self) -> bool:
        return not self.errors

    def as_dict(self) -> dict:
        return {"ok": self.ok, "checked": self.checked,
                "errors": self.errors, "drift": self.drift}


def relative_path(value: object) -> str:
    if not isinstance(value, str) or not value or "\\" in value or "\x00" in value:
        raise KitError(f"Invalid relative path: {value!r}")
    path = PurePosixPath(value)
    if path.is_absolute() or any(part in ("", ".", "..") for part in value.split("/")):
        raise KitError(f"Unsafe relative path: {value!r}")
    if any(char in value for char in ":*?[]") or any(ord(char) < 32 for char in value):
        raise KitError(f"Unsafe relative path: {value!r}")
    return value


def contained_file(root: Path, value: object) -> Path:
    if root.is_symlink():
        raise KitError(f"Symlink root is not allowed: {root}")
    name = relative_path(value)
    current = root
    for part in PurePosixPath(name).parts:
        current = current / part
        if current.is_symlink():
            raise KitError(f"Symlink is not allowed: {name}")
    if not current.is_file():
        raise KitError(f"Missing regular file: {name}")
    if not current.resolve().is_relative_to(root.resolve()):
        raise KitError(f"Path escapes root: {name}")
    return current


def digest(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def json_object(data: bytes, label: str) -> dict:
    def unique(pairs):
        result = {}
        for key, value in pairs:
            if key in result:
                raise KitError(f"Duplicate JSON key {key!r} in {label}")
            result[key] = value
        return result
    try:
        result = json.loads(data, object_pairs_hook=unique)
    except (ValueError, UnicodeError) as error:
        raise KitError(f"Invalid JSON in {label}: {error}") from error
    if not isinstance(result, dict):
        raise KitError(f"{label} must be a JSON object")
    return result


def package_metadata(data: bytes) -> dict:
    package = json_object(data, "package.json")
    if package.get("name") != KIT_NAME:
        raise KitError(f"package.json name must be {KIT_NAME}")
    if not isinstance(package.get("version"), str) or not re.fullmatch(r"\d+\.\d+\.\d+", package["version"]):
        raise KitError("package.json version must have major.minor.patch format")
    files = package.get("files")
    if not isinstance(files, list) or not files:
        raise KitError("package.json files must be a nonempty explicit file allowlist")
    names = [relative_path(name) for name in files]
    if len(set(names)) != len(names):
        raise KitError("Duplicate package.json files entry")
    if "package.json" not in names or MANIFEST_NAME in names:
        raise KitError("Allowlist must include package.json and exclude generated MANIFEST.json")
    return package


def simple_frontmatter(text: str, label: str, *, nested_metadata: bool = False) -> None:
    lines = text.splitlines()
    if not lines or lines[0] != "---":
        raise KitError(f"{label}: skill frontmatter must start with ---")
    try:
        end = lines.index("---", 1)
    except ValueError as error:
        raise KitError(f"{label}: unclosed skill frontmatter") from error
    values = {}
    in_metadata = False
    for line in lines[1:end]:
        if nested_metadata and line == "metadata:":
            in_metadata = True
            continue
        if in_metadata and line.startswith(" "):
            continue
        in_metadata = False
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        match = re.fullmatch(r"([a-z][a-z0-9_-]*):\s*(.+)", line)
        if not match or match[1] in values:
            raise KitError(f"{label}: only unique, one-line frontmatter fields are supported")
        value = match[2].strip()
        if value.startswith('"'):
            try:
                value = json.loads(value)
            except ValueError as error:
                raise KitError(f"{label}: invalid quoted frontmatter") from error
        elif value.startswith("'"):
            if not re.fullmatch(r"'(?:[^']|'')*'", value):
                raise KitError(f"{label}: invalid quoted frontmatter")
            value = value[1:-1].replace("''", "'")
        elif value.startswith(("|", ">", "[", "{", "&", "*", "!")):
            raise KitError(f"{label}: multiline/complex YAML is unsupported")
        elif re.search(r":(?:\s|$)", value):
            raise KitError(f"{label}: colon followed by whitespace or end requires quoted frontmatter")
        values[match[1]] = value
    if not isinstance(values.get("name"), str) or not SLUG.fullmatch(values["name"]):
        raise KitError(f"{label}: missing or invalid skill name")
    if not isinstance(values.get("description"), str) or not values["description"].strip():
        raise KitError(f"{label}: missing skill description")


def without_code(text: str) -> str:
    text = re.sub(r"^\s*(`{3,}|~{3,}).*?^\s*\1\s*$", "", text, flags=re.M | re.S)
    return re.sub(r"`+[^`\n]*`+", "", text)


def markdown_targets(text: str) -> list[str]:
    text = without_code(text)
    # Balanced nested parentheses are outside this deliberately small Markdown subset.
    targets = re.findall(r"!?\[[^\]\n]*\]\(\s*(<[^>]+>|[^\s)]+)(?:\s+[^)]*)?\)", text)
    targets += re.findall(r"^\s*\[[^\]\n]+\]:\s*(<[^>]+>|\S+)", text, re.M)
    return [target[1:-1] if target.startswith("<") else target for target in targets]


def check_links(text: str, path: Path, root: Path) -> None:
    for target in markdown_targets(text):
        parsed = urlsplit(target)
        if parsed.scheme or parsed.netloc or not parsed.path:
            continue
        decoded = unquote(parsed.path)
        if "\\" in decoded or "\x00" in decoded or decoded.startswith("/"):
            raise KitError(f"{path.name}: unsafe local link {target}")
        candidate = path.parent / decoded
        if not candidate.resolve().is_relative_to(root.resolve()):
            raise KitError(f"{path.name}: local link escapes root: {target}")
        # Check lexical components as well as containment, including symlinked directories.
        current = candidate
        while current != root and current != current.parent:
            if current.is_symlink():
                raise KitError(f"{path.name}: symlink local link: {target}")
            current = current.parent
        if not candidate.exists():
            raise KitError(f"{path.name}: broken local link: {target}")


def check_content(data: bytes, name: str, path: Path | None = None,
                  root: Path | None = None, template: bool = False,
                  reject_tokens: bool = True) -> None:
    if not (name.endswith((".md", ".toml", ".tmpl"))):
        return
    try:
        text = data.decode("utf-8")
    except UnicodeError as error:
        raise KitError(f"{name}: expected UTF-8 text") from error
    blender_skill = "blender-skills" in PurePosixPath(name).parts
    if template:
        text = TOKEN.sub("example", text)
    elif reject_tokens and not blender_skill and ("{{" in text or "}}" in text):
        raise KitError(f"{name}: unresolved template token")
    effective_name = name.removesuffix(".tmpl")
    if effective_name.endswith(".toml"):
        try:
            tomllib.loads(text)
        except tomllib.TOMLDecodeError as error:
            raise KitError(f"{name}: invalid TOML: {error}") from error
    if PurePosixPath(effective_name).name == "SKILL.md":
        simple_frontmatter(text, name, nested_metadata=blender_skill)
    if effective_name.endswith(".md") and not template and path is not None:
        check_links(text, path, root)


def source_files(root: Path) -> tuple[dict, dict[str, bytes]]:
    package = package_metadata(contained_file(root, "package.json").read_bytes())
    files = {name: contained_file(root, name).read_bytes() for name in sorted(package["files"])}
    return package, files


def validate_source(root: Path) -> Report:
    report = Report()
    try:
        _, files = source_files(root)
    except (KitError, OSError) as error:
        report.errors.append(str(error))
        return report
    for name, data in files.items():
        report.checked += 1
        try:
            check_content(data, name, root / name, root, name.endswith(".tmpl"), reject_tokens=False)
            if name.endswith((".md", ".tmpl", ".toml")):
                text = data.decode("utf-8")
                forbidden = ("Green" + " Energy", "green" + "-energy", "Assets/" + "_Project", "6000.3." + "24f1", "atomic_" + "committer")
                if any(value in text for value in forbidden):
                    raise KitError(f"{name}: contains project-specific or deprecated content")
        except (KitError, OSError, UnicodeError) as error:
            report.errors.append(str(error))
    return report


def check_archive_links(data: bytes, name: str, files: dict[str, bytes]) -> None:
    if not name.endswith(".md"):
        return
    for target in markdown_targets(data.decode("utf-8")):
        parsed = urlsplit(target)
        if parsed.scheme or parsed.netloc or not parsed.path:
            continue
        decoded = unquote(parsed.path)
        if "\\" in decoded or "\x00" in decoded or decoded.startswith("/"):
            raise KitError(f"{name}: unsafe local link: {target}")
        parts = list(PurePosixPath(name).parent.parts)
        for part in decoded.split("/"):
            if part in ("", "."):
                continue
            if part == "..":
                if not parts:
                    raise KitError(f"{name}: local link escapes archive: {target}")
                parts.pop()
            else:
                parts.append(part)
        resolved = "/".join(parts)
        if resolved not in files and not any(key.startswith(resolved + "/") for key in files):
            raise KitError(f"{name}: broken archive local link: {target}")


def manifest_bytes(package: dict, files: dict[str, bytes]) -> bytes:
    value = {"name": package["name"], "version": package["version"],
             "files": [{"path": name, "sha256": digest(data)} for name, data in sorted(files.items())]}
    return (json.dumps(value, indent=2, sort_keys=True) + "\n").encode("utf-8")


def records(value: object, label: str) -> dict[str, str]:
    if not isinstance(value, list):
        raise KitError(f"{label} must be a list")
    result = {}
    for entry in value:
        if not isinstance(entry, dict):
            raise KitError(f"Invalid {label} entry")
        name = relative_path(entry.get("path"))
        sha = entry.get("sha256")
        if not isinstance(sha, str) or not SHA.fullmatch(sha):
            raise KitError(f"Invalid sha256 for {name}")
        if name in result:
            raise KitError(f"Duplicate {label} path: {name}")
        result[name] = sha
    return result


def validate_archive(path: Path) -> Report:
    report = Report()
    try:
        with zipfile.ZipFile(path) as archive:
            files = {}
            total = 0
            infos = archive.infolist()
            if len(infos) > 4096:
                raise KitError("Too many archive entries")
            if len({info.filename for info in infos}) != len(infos):
                raise KitError("Duplicate archive entry")
            for info in infos:
                name = relative_path(info.filename)
                if not name.startswith(KIT_NAME + "/") or info.is_dir():
                    raise KitError(f"Archive must contain files under one {KIT_NAME}/ root")
                name = name[len(KIT_NAME) + 1:]
                relative_path(name)
                mode = info.external_attr >> 16
                if stat.S_IFMT(mode) not in (0, stat.S_IFREG) or info.flag_bits & 1:
                    raise KitError(f"Unsafe archive entry: {name}")
                if name in files:
                    raise KitError(f"Duplicate archive entry: {name}")
                total += info.file_size
                if info.file_size > 32 * 1024 * 1024 or total > 128 * 1024 * 1024:
                    raise KitError("Archive size limit exceeded")
                files[name] = archive.read(info)
            if "package.json" not in files or MANIFEST_NAME not in files:
                raise KitError("Archive is missing package.json or MANIFEST.json")
            package = package_metadata(files["package.json"])
            manifest = json_object(files.pop(MANIFEST_NAME), MANIFEST_NAME)
            if manifest.get("name") != package["name"] or manifest.get("version") != package["version"]:
                raise KitError("Manifest package identity mismatch")
            entries = records(manifest.get("files"), "manifest files")
            if set(files) != set(package["files"]) or set(files) != set(entries):
                raise KitError("Archive files do not match explicit allowlist and manifest")
            for name, data in files.items():
                if digest(data) != entries[name]:
                    raise KitError(f"Archive checksum mismatch: {name}")
                check_content(data, name, template=name.endswith(".tmpl"), reject_tokens=False)
                check_archive_links(data, name, files)
                report.checked += 1
    except (KitError, OSError, zipfile.BadZipFile, RuntimeError) as error:
        report.errors.append(str(error))
    return report


def managed_block(text: str, name: str) -> str:
    if text.count(BEGIN) != 1 or text.count(END) != 1 or text.index(BEGIN) > text.index(END):
        raise KitError(f"{name}: expected one ordered managed block")
    return text.split(BEGIN, 1)[1].split(END, 1)[0]


def validate_project(root: Path) -> Report:
    report = Report()
    try:
        state = json_object(contained_file(root, ".codex/unity-agent-kit.json").read_bytes(), "installed state")
        if not isinstance(state.get("kit_version"), str) or not re.fullmatch(r"\d+\.\d+\.\d+", state["kit_version"]):
            raise KitError("Invalid installed kit_version")
        entries = records(state.get("managed_files"), "managed_files")
        if not entries:
            raise KitError("managed_files must not be empty")
        roles, features = state.get("roles"), state.get("features")
        if not isinstance(roles, dict) or not all(isinstance(k, str) and SLUG.fullmatch(k) and isinstance(v, str) and SLUG.fullmatch(v) for k, v in roles.items()):
            raise KitError("Invalid installed roles mapping")
        if len(set(roles.values())) != len(roles):
            raise KitError("Installed roles must map to distinct names")
        if not isinstance(features, dict):
            raise KitError("Invalid installed features mapping")
        if state.get("status") not in ("complete", "partial") or not isinstance(state.get("pending"), list):
            raise KitError("Invalid installed status/pending")
        if state["status"] == "complete" and state["pending"]:
            raise KitError("Complete installation has pending work")
        if state["status"] == "partial":
            report.errors.append("Installation is partial; pending work remains")
        package_path = relative_path(state.get("package_path"))
        current = root
        for part in PurePosixPath(package_path).parts:
            current = current / part
            if current.is_symlink():
                raise KitError("Installed package_path is a symlink")
        if not current.is_dir():
            raise KitError("Installed package_path is missing")
        source_report = validate_source(current)
        report.errors.extend(f"package: {message}" for message in source_report.errors)
        backups = state.get("backups")
        if not isinstance(backups, list):
            raise KitError("Invalid installed backups")
        seen_backups = set()
        for entry in backups:
            if not isinstance(entry, dict):
                raise KitError("Invalid backup entry")
            original_name = relative_path(entry.get("path"))
            original = root
            for part in PurePosixPath(original_name).parts:
                original = original / part
                if original.is_symlink():
                    raise KitError(f"Symlink backup original path: {original_name}")
            backup_name = relative_path(entry.get("backup_path"))
            if backup_name in seen_backups:
                raise KitError("Duplicate backup_path")
            seen_backups.add(backup_name)
            expected = entry.get("sha256")
            if not isinstance(expected, str) or not SHA.fullmatch(expected):
                raise KitError("Invalid backup sha256")
            backup = contained_file(root, backup_name)
            if digest(backup.read_bytes()) != expected:
                report.drift.append(f"Backup modified: {backup_name}")
        for logical, actual in roles.items():
            role_path = f".codex/agents/{actual}.toml"
            if role_path not in entries:
                raise KitError(f"Role {logical} is not manifest-managed: {role_path}")
            try:
                role = tomllib.loads(contained_file(root, role_path).read_text(encoding="utf-8"))
            except tomllib.TOMLDecodeError as error:
                raise KitError(f"{role_path}: invalid TOML: {error}") from error
            if role.get("name") != actual:
                raise KitError(f"Role name mismatch: {role_path}")
        for name, expected in entries.items():
            try:
                path = contained_file(root, name)
                data = path.read_bytes()
                if digest(data) != expected:
                    report.drift.append(f"Managed file modified: {name}")
                if name in ("AGENTS.md", "SKILLS.md"):
                    block = managed_block(data.decode("utf-8"), name)
                    check_content(block.encode("utf-8"), name, path, root)
                else:
                    check_content(data, name, path, root)
                report.checked += 1
            except (KitError, OSError, UnicodeError) as error:
                report.errors.append(str(error))
    except (KitError, OSError, UnicodeError) as error:
        report.errors.append(str(error))
    return report
