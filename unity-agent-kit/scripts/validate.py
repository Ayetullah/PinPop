#!/usr/bin/env python3
"""Validate kit source, a ZIP, or manifest-managed installed files without writes."""

from __future__ import annotations

import argparse
import json
from pathlib import Path
import sys

sys.dont_write_bytecode = True

from kitlib import validate_archive, validate_project, validate_source


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--source", type=Path, help="Kit source root (default: parent of scripts)")
    mode.add_argument("--archive", type=Path, help="ZIP to inspect without extraction")
    mode.add_argument("--project", type=Path, help="Installed project root; inspect only kit-managed content")
    args = parser.parse_args()
    if args.archive is not None:
        report = validate_archive(args.archive)
    elif args.project is not None:
        report = validate_project(args.project)
    else:
        report = validate_source(args.source or Path(__file__).resolve().parents[1])
    print(json.dumps(report.as_dict(), indent=2))
    return 0 if report.ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
