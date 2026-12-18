#!/usr/bin/env python3
"""Enforce minimum domain line coverage from Coverlet Cobertura XML reports."""

from __future__ import annotations

import argparse
import glob
import os
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict


def parse_coverage(files: list[str]) -> dict[str, tuple[int, int]]:
    line_hits: dict[str, dict[tuple[str, int], int]] = defaultdict(lambda: defaultdict(int))

    for path in files:
        root = ET.parse(path).getroot()
        for pkg in root.findall(".//package"):
            pkg_name = pkg.attrib["name"]
            for cls in pkg.findall(".//class"):
                filename = cls.attrib.get("filename", "")
                for line in cls.findall(".//line"):
                    key = (filename, int(line.attrib["number"]))
                    hits = int(line.attrib["hits"])
                    if hits > line_hits[pkg_name][key]:
                        line_hits[pkg_name][key] = hits

    summary: dict[str, tuple[int, int]] = {}
    for pkg_name, lines in line_hits.items():
        covered = sum(1 for h in lines.values() if h > 0)
        total = len(lines)
        summary[pkg_name] = (covered, total)
    return summary


def format_markdown(summary: dict[str, tuple[int, int]], threshold: float) -> tuple[str, float]:
    domain_packages = {k: v for k, v in summary.items() if k.endswith(".Domain")}
    dom_covered = sum(v[0] for v in domain_packages.values())
    dom_total = sum(v[1] for v in domain_packages.values())
    dom_pct = (dom_covered / dom_total * 100.0) if dom_total else 0.0
    status = "PASS" if dom_total > 0 and dom_pct >= threshold else "FAIL"

    lines = [
        "## Domain Line Coverage Gate",
        "",
        f"- **Domain line coverage:** **{dom_pct:.2f}%** ({dom_covered}/{dom_total} lines)",
        f"- **Required threshold:** {threshold:.2f}%",
        f"- **Gate status:** **{status}**",
        "",
        "| Assembly | Covered Lines | Total Lines | Line Coverage |",
        "|---|---:|---:|---:|",
    ]
    for pkg_name in sorted(domain_packages):
        covered, total = domain_packages[pkg_name]
        pct = (covered / total * 100.0) if total else 0.0
        lines.append(f"| `{pkg_name}` | {covered} | {total} | {pct:.2f}% |")

    return "\n".join(lines) + "\n", dom_pct


def main() -> int:
    parser = argparse.ArgumentParser(description="Check domain line coverage threshold.")
    parser.add_argument("--results-dir", required=True, help="Directory containing Cobertura XML files.")
    parser.add_argument("--threshold", type=float, default=70.0, help="Minimum required domain line coverage percentage.")
    parser.add_argument("--markdown-out", help="Optional path to write a Markdown coverage summary.")
    args = parser.parse_args()

    pattern = os.path.join(args.results_dir, "**", "coverage.cobertura.xml")
    files = sorted(glob.glob(pattern, recursive=True))
    if not files:
        print(f"ERROR: No coverage.cobertura.xml files found under '{args.results_dir}'.", file=sys.stderr)
        return 1

    summary = parse_coverage(files)
    markdown, dom_pct = format_markdown(summary, args.threshold)
    print(markdown)

    if args.markdown_out:
        os.makedirs(os.path.dirname(os.path.abspath(args.markdown_out)), exist_ok=True)
        with open(args.markdown_out, "w", encoding="utf-8") as handle:
            handle.write(markdown)

    domain_lines = sum(v[1] for k, v in summary.items() if k.endswith(".Domain"))
    if domain_lines == 0:
        print("ERROR: No executable lines found in *.Domain assemblies.", file=sys.stderr)
        return 1

    if dom_pct < args.threshold:
        print(
            f"ERROR: Domain line coverage {dom_pct:.2f}% is below the required {args.threshold:.2f}% threshold.",
            file=sys.stderr,
        )
        return 1

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
