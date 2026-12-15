#!/usr/bin/env python3
"""Build one deterministic archive. Never write into the kit source or a project."""

from __future__ import annotations

import argparse
import os
from pathlib import Path
import stat
import sys
import tempfile
import zipfile

sys.dont_write_bytecode = True

from kitlib import KIT_NAME, MANIFEST_NAME, KitError, manifest_bytes, source_files, validate_archive, validate_source


def check_output(output: Path) -> None:
    if output.suffix.lower() != ".zip":
        raise KitError("Output must have a .zip extension")
    for path in (output, *output.parents):
        if path.is_symlink():
            raise KitError(f"Symlink path is not allowed: {path}")
    if output.exists():
        if not output.is_file():
            raise KitError("Existing output must be a regular kit ZIP file")
        report = validate_archive(output)
        if not report.ok:
            raise KitError("Refusing to replace existing output: it is not a validated Unity Agent Kit archive")


def build(root: Path, output: Path | None = None) -> Path:
    root = root.absolute()
    report = validate_source(root)
    if not report.ok:
        raise KitError("Source validation failed:\n" + "\n".join(report.errors))
    package, files = source_files(root)
    output = (output or root.parent / f"{KIT_NAME}-{package['version']}.zip").absolute()
    # Reject symlinked ancestors before resolving; resolving alone conceals links.
    for path in (root, *root.parents, output, *output.parents):
        if path.is_symlink():
            raise KitError(f"Symlink path is not allowed: {path}")
    if output.resolve().is_relative_to(root.resolve()):
        raise KitError("Output must be outside the kit source")
    if not output.parent.is_dir():
        raise KitError("Output directory must already exist")
    check_output(output)
    files[MANIFEST_NAME] = manifest_bytes(package, files)
    descriptor, temporary = tempfile.mkstemp(prefix=".unity-agent-kit-", suffix=".zip", dir=output.parent)
    temporary_path = Path(temporary)
    try:
        with os.fdopen(descriptor, "wb") as stream:
            with zipfile.ZipFile(stream, "w", compression=zipfile.ZIP_STORED) as archive:
                for name, data in sorted(files.items()):
                    info = zipfile.ZipInfo(f"{KIT_NAME}/{name}", date_time=(1980, 1, 1, 0, 0, 0))
                    info.create_system = 3
                    info.external_attr = (stat.S_IFREG | 0o644) << 16
                    info.compress_type = zipfile.ZIP_STORED
                    archive.writestr(info, data)
        result = validate_archive(temporary_path)
        if not result.ok:
            raise KitError("Built archive validation failed:\n" + "\n".join(result.errors))
        os.chmod(temporary_path, 0o644)
        check_output(output)
        os.replace(temporary_path, output)
    finally:
        temporary_path.unlink(missing_ok=True)
    return output


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1], help="Kit source directory")
    parser.add_argument("--output", type=Path, help="Output .zip outside source; existing file must be a validated kit ZIP")
    args = parser.parse_args()
    try:
        print(build(args.root, args.output))
    except (KitError, OSError) as error:
        print(str(error), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
