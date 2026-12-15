"""Render the shipped templates in disposable projects; never install into a real project."""

from __future__ import annotations

import json
from pathlib import Path
import re
import shutil
import sys
import tempfile
import tomllib
import unittest

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "scripts"))
from kitlib import digest, validate_project

TOKEN = re.compile(r"\{\{([a-z_]+)\}\}")


def substitute(text, values):
    return TOKEN.sub(lambda match: values[match[1]], text)


def render(path, values):
    text = path.read_text(encoding="utf-8")
    if path.name == "SKILL.md.tmpl":
        _, front, body = text.split("---", 2)
        fields = {}
        for line in front.strip().splitlines():
            key, value = line.split(":", 1)
            value = value.strip()
            if value.startswith('"'):
                value = json.loads(value)
            fields[key] = substitute(value, values)
        return "---\n" + "\n".join(
            f"{key}: {json.dumps(value, ensure_ascii=False)}"
            for key, value in fields.items()
        ) + "\n---" + substitute(body, values)
    if path.name.endswith(".toml.tmpl"):
        values = {key: json.dumps(value, ensure_ascii=False)[1:-1]
                  for key, value in values.items()}
    return substitute(text, values)


class TemplateTests(unittest.TestCase):
    def check_project(self, include_imgui, prefix, project_name, *, blender=False):
        with tempfile.TemporaryDirectory() as temporary:
            project = Path(temporary)
            roles = {name: prefix + name for name in (
                "architecture", "gameplay", "unity_presentation", "qa", "reviewer")}
            skills = {name: prefix.replace("_", "-") + name for name in (
                "unity-project-development", "atomic-commit", "ui-imgui")}
            values = {
                "project_name": project_name,
                "development_skill": skills["unity-project-development"],
                "commit_skill": skills["atomic-commit"],
                "imgui_skill": skills["ui-imgui"],
                "platform_profile": "iOS first. Existing device coverage is unknown.",
                "tooling_sections": ("[Blender](.agents/skills/blender-skills/blender-director/SKILL.md)"
                                     if blender else ""),
                "project_rules": "Use the existing project structure.",
                "project_evidence": "Synthetic fixture; no game behavior was tested.",
                "architecture_rules": "No new framework is required.",
                "validation_map": "Use the project's existing acceptance scene.",
                "features": "IMGUI present." if include_imgui else "IMGUI absent.",
                "specialization": "Project-owned code and documented validation paths",
                "optional_skill_rows": (
                    f'| [{skills["ui-imgui"]}](.agents/skills/{skills["ui-imgui"]}/SKILL.md) | IMGUI |'
                    if include_imgui else ""),
                **{f"{name}_role": actual for name, actual in roles.items()
                   if name != "unity_presentation"},
                "presentation_role": roles["unity_presentation"],
            }
            outputs = {}
            for name in ("AGENTS.md", "SKILLS.md"):
                outputs[name] = render(ROOT / "templates" / (name + ".tmpl"), values)
            for logical, actual in roles.items():
                outputs[f".codex/agents/{actual}.toml"] = render(
                    ROOT / "templates/agents" / (logical + ".toml.tmpl"),
                    {**values, "role_name": actual})
            for logical, actual in skills.items():
                if logical == "ui-imgui" and not include_imgui:
                    continue
                source = ROOT / "templates/skills" / logical
                for path in source.rglob("*"):
                    if path.is_file():
                        relative = str(path.relative_to(source)).removesuffix(".tmpl")
                        outputs[f".agents/skills/{actual}/{relative}"] = render(path, values)
            outputs[".codex/config.toml"] = "[agents]\nenabled = true\nmax_concurrent_threads_per_session = 3\n"
            for name, text in outputs.items():
                path = project / name
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text(text, encoding="utf-8")
                self.assertNotRegex(text, TOKEN)
                if name.endswith(".toml") and "/agents/" in name:
                    role = tomllib.loads(text)
                    self.assertEqual(role["name"], path.stem)
                    self.assertNotIn("model", role)
                    self.assertNotIn("model_reasoning_effort", role)
            vendor_files = []
            skills_root = project / ".agents/skills"
            if blender:
                blender_root = skills_root / "blender-skills"
                shutil.copytree(ROOT / "vendor/blender-skills", blender_root)
                self.assertEqual(sum(1 for path in blender_root.glob("*/SKILL.md")), 94)
                vendor_files.extend(path for path in blender_root.rglob("*") if path.is_file())
            package = json.loads((ROOT / "package.json").read_text())
            for name in package["files"]:
                target = project / "Tools/unity-agent-kit" / name
                target.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(ROOT / name, target)
            state = {
                "kit_version": package["version"], "package_path": "Tools/unity-agent-kit",
                "status": "complete", "pending": [], "roles": roles,
                "features": {"imgui": {"status": "active" if include_imgui else "absent"}},
                "managed_files": [{"path": name, "sha256": digest((project / name).read_bytes())}
                                  for name in [*outputs, *(path.relative_to(project).as_posix()
                                                            for path in vendor_files)]], "backups": [],
            }
            (project / ".codex/unity-agent-kit.json").write_text(json.dumps(state))
            before = {name: (project / name).read_bytes() for name in outputs}
            report = validate_project(project)
            self.assertTrue(report.ok, report.errors)
            self.assertFalse(report.drift)
            self.assertEqual(before, {name: (project / name).read_bytes() for name in outputs})
            if include_imgui:
                self.assertTrue((project / f'.agents/skills/{skills["ui-imgui"]}/LICENSE.md').is_file())
            else:
                self.assertNotIn("ui-imgui", outputs["SKILLS.md"])
                self.assertFalse((project / ".agents/skills/ui-imgui").exists())

    def test_base_templates_without_imgui(self):
        self.check_project(False, "", "Orbit Puzzle")

    def test_optional_imgui_renamed_roles_and_escaped_project_name(self):
        self.check_project(True, "uak_", 'Orbit: "Puzzle" \\ Tools')

    def test_ios_profile_with_optional_blender_bundle(self):
        self.check_project(False, "", "Orbit iOS", blender=True)


if __name__ == "__main__":
    unittest.main()
