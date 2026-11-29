#!/usr/bin/env python3
"""Backend line-coverage gate (spec 0021, R10).

Merges Cobertura reports from several test runs (unit and integration), counting a line as
covered when any run hit it, prints the coverage per assembly and fails when the total is below
the floor. Usage:

    python3 scripts/coverage-gate.py --min 94 [--summary coverage-summary.md] report.xml [...]

Standard library only. The floor lives in .github/workflows/ci.yml and .docs/QA.md §1.
"""
import argparse
import os
import sys
import xml.etree.ElementTree as ElementTree
from collections import defaultdict


def merge(paths):
    # (assembly, file) -> {line number: covered}
    lines = defaultdict(dict)
    for path in paths:
        root = ElementTree.parse(path).getroot()
        for package in root.iter("package"):
            assembly = package.get("name")
            for cls in package.iter("class"):
                filename = cls.get("filename").replace("\\", "/")
                if "/Migrations/" in filename:
                    continue
                known = lines[(assembly, filename)]
                for line in cls.iter("line"):
                    number = int(line.get("number"))
                    known[number] = known.get(number, False) or int(line.get("hits")) > 0
    return lines


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--min", type=float, required=True, help="floor for total line coverage, in percent")
    parser.add_argument("--summary", help="also write the table as Markdown to this file")
    parser.add_argument("reports", nargs="+")
    args = parser.parse_args()

    totals = defaultdict(lambda: [0, 0])
    for (assembly, _), file_lines in merge(args.reports).items():
        totals[assembly][0] += sum(file_lines.values())
        totals[assembly][1] += len(file_lines)

    covered = sum(value[0] for value in totals.values())
    measured = sum(value[1] for value in totals.values())
    if measured == 0:
        print("coverage gate: no lines found in the reports", file=sys.stderr)
        return 1

    total = 100 * covered / measured
    rows = ["| Assembly | Lines | Coverage |", "| --- | ---: | ---: |"]
    for assembly in sorted(totals):
        hit, count = totals[assembly]
        rows.append(f"| {assembly} | {hit}/{count} | {100 * hit / count:.1f}% |")
    rows.append(f"| **Total** | {covered}/{measured} | **{total:.2f}%** |")
    verdict = "passes" if total >= args.min else "FAILS"
    table = "\n".join(rows) + f"\n\nLine coverage without migrations: {total:.2f}% (floor {args.min:.2f}%): {verdict}.\n"

    print(table)
    for target in filter(None, [args.summary, os.environ.get("GITHUB_STEP_SUMMARY")]):
        with open(target, "a", encoding="utf-8") as handle:
            handle.write("## Backend coverage\n\n" + table)

    if total < args.min:
        print(f"coverage gate: {total:.2f}% is below the floor of {args.min:.2f}%", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
