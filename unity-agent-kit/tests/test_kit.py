"""Security, determinism, parser, and preservation regressions; no Unity required."""

from __future__ import annotations

import json
import os
from pathlib import Path
import shutil
import stat
import subprocess
import sys
import tempfile
import unittest
import zipfile

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "scripts"))
from build_package import build
from kitlib import BEGIN, END, KitError, digest, validate_archive, validate_project, validate_source


class KitTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.base = Path(self.temporary.name).resolve()
        self.root = self.base / "kit"
        self.root.mkdir()
        self.write("INSTALL.md", "# Install\n[Skill](skills/install/SKILL.md)\n")
        self.write("skills/install/SKILL.md", "---\nname: install-kit\ndescription: Install a kit.\n---\n[Guide](../../INSTALL.md)\n")
        self.write("templates/agents/gameplay.toml.tmpl", 'name = "{{gameplay_role}}"\ndescription = "A role"\ndeveloper_instructions = "Read AGENTS.md"\n')
        self.write("templates/skills/dev/SKILL.md.tmpl", "---\nname: {{development_skill}}\ndescription: Development.\n---\n[Project](../../../AGENTS.md)\n")
        self.metadata()

    def tearDown(self):
        self.temporary.cleanup()

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")
        return path

    def metadata(self, extra=()):
        files = ["package.json", "INSTALL.md", "skills/install/SKILL.md",
                 "templates/agents/gameplay.toml.tmpl", "templates/skills/dev/SKILL.md.tmpl", *extra]
        self.write("package.json", json.dumps({"name": "unity-agent-kit", "version": "1.0.0", "files": files}))

    def installed(self):
        project = self.base / "project"
        project.mkdir()
        shutil.copytree(self.root, project / "Tools/kit")
        contents = {
            "AGENTS.md": "User-owned text\n" + BEGIN + "\n[Skills](SKILLS.md)\n" + END + "\n",
            "SKILLS.md": BEGIN + "\n[Development](.agents/skills/dev/SKILL.md)\n" + END + "\n",
            ".codex/agents/kit_gameplay.toml": 'name = "kit_gameplay"\ndescription = "Role"\ndeveloper_instructions = "Read AGENTS.md"\n',
            ".agents/skills/dev/SKILL.md": "---\nname: dev\ndescription: Develop project.\n---\n[Policy](../../../AGENTS.md)\n",
        }
        entries = []
        for name, text in contents.items():
            path = project / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(text, encoding="utf-8")
            entries.append({"path": name, "sha256": digest(path.read_bytes())})
        state = {"kit_version": "1.0.0", "managed_files": entries,
                 "roles": {"gameplay": "kit_gameplay"}, "features": {"unity_mcp": False},
                 "backups": [], "package_path": "Tools/kit", "status": "complete", "pending": []}
        state_path = project / ".codex/unity-agent-kit.json"
        state_path.write_text(json.dumps(state), encoding="utf-8")
        return project, state_path, state

    def test_deterministic_build_roundtrip_and_source_preservation(self):
        before = {str(path.relative_to(self.root)): path.read_bytes() for path in self.root.rglob("*") if path.is_file()}
        self.write("private.txt", "not allowed")
        output = build(self.root)
        first = output.read_bytes()
        for path in self.root.rglob("*"):
            os.utime(path, (1700000000, 1700000000))
        build(self.root)
        self.assertEqual(first, output.read_bytes())
        self.assertTrue(validate_archive(output).ok)
        for name, data in before.items():
            self.assertEqual(data, (self.root / name).read_bytes())
        with zipfile.ZipFile(output) as archive:
            self.assertNotIn("unity-agent-kit/private.txt", archive.namelist())
            self.assertTrue(all(info.date_time == (1980, 1, 1, 0, 0, 0) for info in archive.infolist()))

    def test_allowlist_traversal_absolute_glob_and_duplicates(self):
        for unsafe in ("../secret", "/secret", "C:/secret", "a\\b", "a/./b", "a//b", "templates/*", "INSTALL.md"):
            with self.subTest(unsafe=unsafe):
                self.metadata([unsafe])
                self.assertFalse(validate_source(self.root).ok)
                with self.assertRaises(KitError):
                    build(self.root)

    def test_symlink_file_and_ancestor_are_rejected(self):
        target = self.base / "outside.md"
        target.write_text("Outside")
        (self.root / "INSTALL.md").unlink()
        (self.root / "INSTALL.md").symlink_to(target)
        self.assertFalse(validate_source(self.root).ok)
        with self.assertRaises(KitError):
            build(self.root)
        (self.root / "INSTALL.md").unlink()
        self.write("INSTALL.md", "Guide")
        (self.root / "skills/install/SKILL.md").unlink()
        (self.root / "skills/install").rmdir()
        (self.root / "skills/install").symlink_to(self.base, target_is_directory=True)
        self.assertFalse(validate_source(self.root).ok)

    def test_output_cannot_mutate_source_or_follow_symlink(self):
        with self.assertRaises(KitError):
            build(self.root, self.root / "INSTALL.md")
        link = self.base / "output.zip"
        link.symlink_to(self.root / "INSTALL.md")
        with self.assertRaises(KitError):
            build(self.root, link)

    def test_existing_unrelated_outputs_are_rejected_and_preserved(self):
        markdown = self.base / "AGENTS.md"
        markdown.write_bytes(b"User-owned agent instructions\n")
        invalid_zip = self.base / "invalid.zip"
        invalid_zip.write_bytes(b"Not an archive\n")
        unrelated_zip = self.base / "other.zip"
        with zipfile.ZipFile(unrelated_zip, "w") as archive:
            archive.writestr("other-package/README.md", "Another package")
        for output in (markdown, invalid_zip, unrelated_zip):
            with self.subTest(output=output.name):
                before = output.read_bytes()
                with self.assertRaises(KitError):
                    build(self.root, output)
                self.assertEqual(before, output.read_bytes())
                self.assertFalse(list(self.base.glob(".unity-agent-kit-*.zip")))
        missing_markdown = self.base / "missing.md"
        with self.assertRaises(KitError):
            build(self.root, missing_markdown)
        self.assertFalse(missing_markdown.exists())

    def test_frontmatter_plain_colon_requires_quotes_and_valid_escaping(self):
        invalid = ("Foo: Bar", "Foo:", "Foo:\tBar", "'Foo' Bar'")
        valid = ('"Foo: Bar"', "'Foo: Bar'", "'Author''s description: safe'", "https://example.com")
        for description in invalid:
            with self.subTest(description=description):
                self.write("skills/install/SKILL.md", f"---\nname: install-kit\ndescription: {description}\n---\n")
                self.assertFalse(validate_source(self.root).ok)
        for description in valid:
            with self.subTest(description=description):
                self.write("skills/install/SKILL.md", f"---\nname: install-kit\ndescription: {description}\n---\n")
                self.assertTrue(validate_source(self.root).ok)

    def test_invalid_toml_frontmatter_and_broken_local_links(self):
        cases = [
            ("templates/agents/gameplay.toml.tmpl", 'name = "unclosed'),
            ("skills/install/SKILL.md", "---\nname: install\n---\n"),
            ("skills/install/SKILL.md", "---\nname: install\nname: other\ndescription: Good\n---\n"),
            ("skills/install/SKILL.md", "---\nname: install\ndescription: |\n  multiline\n---\n"),
            ("INSTALL.md", "[Broken](missing.md)"),
            ("INSTALL.md", "[Broken][guide]\n\n[guide]: missing.md"),
            ("INSTALL.md", "[Escape](../outside.md)"),
        ]
        original = {name: (self.root / name).read_text() for name, _ in cases}
        for name, text in cases:
            with self.subTest(name=name, text=text):
                self.write(name, text)
                self.assertFalse(validate_source(self.root).ok)
                self.write(name, original[name])

    def test_template_target_links_and_code_are_not_source_links(self):
        self.write("INSTALL.md", "```md\n[Example](missing.md)\n```\n`[Example](missing.md)`\n[External](https://example.com)\n")
        self.assertTrue(validate_source(self.root).ok)

    def test_cli_creates_no_source_bytecode_or_other_files(self):
        scripts = Path(__file__).resolve().parents[1] / "scripts"
        extras = [f"scripts/{name}" for name in ("kitlib.py", "build_package.py", "validate.py")]
        for name in extras:
            self.write(name, (scripts / Path(name).name).read_text())
        self.metadata(extras)
        before = {str(path.relative_to(self.root)): path.read_bytes() for path in self.root.rglob("*") if path.is_file()}
        for script in ("validate.py", "build_package.py"):
            result = subprocess.run([sys.executable, str(self.root / "scripts" / script)], capture_output=True, text=True)
            self.assertEqual(0, result.returncode, result.stderr + result.stdout)
        self.assertEqual(before, {str(path.relative_to(self.root)): path.read_bytes() for path in self.root.rglob("*") if path.is_file()})

    def test_duplicate_json_keys_and_symlink_source_root(self):
        self.write("package.json", '{"name":"unity-agent-kit","name":"different"}')
        self.assertFalse(validate_source(self.root).ok)
        self.metadata()
        alias = self.base / "alias"
        alias.symlink_to(self.root, target_is_directory=True)
        self.assertFalse(validate_source(alias).ok)

    def test_archive_valid_checksums_do_not_hide_broken_document_links(self):
        self.write("INSTALL.md", "[Host-only link](host-only.md)")
        self.write("host-only.md", "Not in allowlist")
        self.assertTrue(validate_source(self.root).ok)
        with self.assertRaisesRegex(KitError, "broken archive local link"):
            build(self.root)
        self.assertFalse((self.base / "unity-agent-kit-1.0.0.zip").exists())

    def test_archive_traversal_symlink_duplicate_and_wrong_root(self):
        for name, mode, duplicate in (("../escape", 0, False), ("unity-agent-kit/../../escape", 0, False),
                                     ("other/file", 0, False), ("unity-agent-kit/file", stat.S_IFLNK | 0o777, False),
                                     ("unity-agent-kit/file", stat.S_IFREG | 0o644, True)):
            with self.subTest(name=name, mode=mode):
                path = self.base / "unsafe.zip"
                with zipfile.ZipFile(path, "w") as archive:
                    info = zipfile.ZipInfo(name)
                    info.external_attr = mode << 16
                    archive.writestr(info, "target")
                    if duplicate:
                        import warnings
                        with warnings.catch_warnings():
                            warnings.simplefilter("ignore", UserWarning)
                            archive.writestr(info, "again")
                self.assertFalse(validate_archive(path).ok)

    def test_archive_checksum_and_allowlist_tampering(self):
        output = build(self.root)
        with zipfile.ZipFile(output) as archive:
            original = {info.filename: archive.read(info) for info in archive.infolist()}
        for variant in ("checksum", "extra", "manifest"):
            data = dict(original)
            if variant == "checksum":
                data["unity-agent-kit/INSTALL.md"] = b"tampered"
            elif variant == "extra":
                data["unity-agent-kit/secret"] = b"secret"
            else:
                manifest = json.loads(data["unity-agent-kit/MANIFEST.json"])
                manifest["files"].append(manifest["files"][0])
                data["unity-agent-kit/MANIFEST.json"] = json.dumps(manifest).encode()
            with zipfile.ZipFile(output, "w") as archive:
                for name, body in data.items():
                    archive.writestr(name, body)
            self.assertFalse(validate_archive(output).ok)

    def test_installed_drift_is_reported_without_overwriting_user_files(self):
        project, _, _ = self.installed()
        path = project / "AGENTS.md"
        path.write_text(path.read_text() + "\n[User link](nonexistent.md)\n{{user_template}}\n")
        (project / ".agents/skills/unmanaged").mkdir()
        (project / ".agents/skills/unmanaged/SKILL.md").write_text("Not frontmatter; host-owned")
        (project / ".codex/agents/unmanaged.toml").write_text("invalid host TOML")
        before = {p: p.read_bytes() for p in project.rglob("*") if p.is_file()}
        report = validate_project(project)
        self.assertTrue(report.ok, report.errors)
        self.assertIn("Managed file modified: AGENTS.md", report.drift)
        self.assertEqual(before, {p: p.read_bytes() for p in project.rglob("*") if p.is_file()})

    def test_installed_invalid_managed_content_and_unresolved_tokens(self):
        for name, text in ((".codex/agents/kit_gameplay.toml", 'name = "unterminated'),
                           (".agents/skills/dev/SKILL.md", "No frontmatter"),
                           (".agents/skills/dev/SKILL.md", "{{development_skill}}"),
                           ("AGENTS.md", BEGIN + "\n[Broken](absent.md)\n" + END),
                           ("SKILLS.md", "No managed block")):
            with self.subTest(name=name):
                project, _, _ = self.installed()
                (project / name).write_text(text)
                self.assertFalse(validate_project(project).ok)
                shutil.rmtree(project)

    def test_installed_duplicate_path_traversal_symlink_and_partial_state(self):
        for variant in ("duplicate", "traversal", "symlink", "partial", "role", "backup"):
            with self.subTest(variant=variant):
                project, state_path, state = self.installed()
                if variant == "duplicate":
                    state["managed_files"].append(state["managed_files"][0])
                elif variant == "traversal":
                    state["managed_files"][0]["path"] = "../outside"
                elif variant == "symlink":
                    (project / "AGENTS.md").unlink()
                    (project / "AGENTS.md").symlink_to(self.root / "INSTALL.md")
                elif variant == "partial":
                    state["status"] = "partial"
                    state["pending"] = ["config"]
                elif variant == "role":
                    state["roles"]["gameplay"] = "unmanaged"
                else:
                    state["backups"] = [{"path": "AGENTS.md", "backup_path": "../escape", "sha256": "0" * 64}]
                state_path.write_text(json.dumps(state))
                self.assertFalse(validate_project(project).ok)
                shutil.rmtree(project)


if __name__ == "__main__":
    unittest.main()
