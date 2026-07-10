#!/usr/bin/env python3
"""Verify repository text files are UTF-8 without BOM and use LF endings."""

from __future__ import annotations

import pathlib
import sys


ROOT = pathlib.Path(__file__).resolve().parents[1]
SKIP_DIRS = {
    ".git",
    ".dotnet-home",
    ".nuget-packages",
    ".gpt56-explorer",
    ".vs",
    "artifacts",
    "bin",
    "coverage",
    "obj",
    "reports",
    "TestResults",
}
TEXT_SUFFIXES = {
    ".cs",
    ".csproj",
    ".editorconfig",
    ".json",
    ".md",
    ".props",
    ".ps1",
    ".py",
    ".slnx",
    ".sh",
    ".txt",
    ".xml",
    ".yaml",
    ".yml",
}
TEXT_NAMES = {
    ".gitattributes",
    ".gitignore",
    "LICENSE",
    "NuGet.config",
}


def is_text_file(path: pathlib.Path) -> bool:
    return path.name in TEXT_NAMES or path.suffix in TEXT_SUFFIXES


def should_skip(path: pathlib.Path) -> bool:
    return any(part in SKIP_DIRS for part in path.relative_to(ROOT).parts)


def main() -> int:
    failures: list[str] = []

    for path in sorted(ROOT.rglob("*")):
        if not path.is_file() or should_skip(path) or not is_text_file(path):
            continue

        data = path.read_bytes()
        relative = path.relative_to(ROOT).as_posix()

        if data.startswith(b"\xef\xbb\xbf"):
            failures.append(f"{relative}: UTF-8 BOM is not allowed")

        try:
            data.decode("utf-8")
        except UnicodeDecodeError as error:
            failures.append(f"{relative}: invalid UTF-8 at byte {error.start}")

        if b"\r\n" in data:
            failures.append(f"{relative}: CRLF line endings are not allowed")

    for failure in failures:
        print(failure)

    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
