"""Fails the build when line coverage for Services/ and Detectors/ is below the threshold.

Cobertura reports from the test runner can list the same class more than once, so lines are
merged by taking the highest hit count per file and line number before computing the ratio.

Usage: python scripts/check-coverage.py <cobertura.xml> [--threshold 80]
"""

import argparse
import collections
import sys
import xml.etree.ElementTree as ET

GATED_SEGMENTS = ("/Services/", "/Detectors/")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("report")
    parser.add_argument("--threshold", type=float, default=80.0)
    args = parser.parse_args()

    hits: dict[str, dict[str, int]] = collections.defaultdict(dict)
    for cls in ET.parse(args.report).getroot().iter("class"):
        filename = (cls.get("filename") or "").replace("\\", "/")
        if not any(segment in f"/{filename}" for segment in GATED_SEGMENTS):
            continue
        for line in cls.iter("line"):
            number = line.get("number", "")
            count = int(line.get("hits", "0"))
            hits[filename][number] = max(hits[filename].get(number, 0), count)

    total = sum(len(lines) for lines in hits.values())
    if total == 0:
        print("error: no Services/ or Detectors/ lines found in the coverage report", file=sys.stderr)
        return 1

    covered = sum(1 for lines in hits.values() for count in lines.values() if count > 0)
    percent = 100.0 * covered / total
    print(f"Services/Detectors line coverage: {covered}/{total} = {percent:.1f}% (threshold {args.threshold:.0f}%)")

    if percent < args.threshold:
        print("error: line coverage is below the threshold", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
