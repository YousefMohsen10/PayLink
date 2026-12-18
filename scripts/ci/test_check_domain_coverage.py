#!/usr/bin/env python3
"""Unit tests for check_domain_coverage.py."""

import os
import subprocess
import sys
import tempfile
import unittest

SCRIPT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "check_domain_coverage.py")


def write_cobertura(directory: str, name: str, domain_covered: int, domain_total: int) -> None:
    lines = []
    for i in range(1, domain_total + 1):
        hits = 1 if i <= domain_covered else 0
        lines.append(f'<line number="{i}" hits="{hits}" />')
    xml = f"""<?xml version="1.0" encoding="utf-8"?>
<coverage>
  <packages>
    <package name="PayLink.Modules.Sample.Domain">
      <classes>
        <class name="SampleEntity" filename="SampleEntity.cs">
          <lines>
            {''.join(lines)}
          </lines>
        </class>
      </classes>
    </package>
    <package name="PayLink.Modules.Sample.Infrastructure">
      <classes>
        <class name="SampleRepo" filename="SampleRepo.cs">
          <lines>
            <line number="1" hits="0" />
          </lines>
        </class>
      </classes>
    </package>
  </packages>
</coverage>
"""
    os.makedirs(directory, exist_ok=True)
    with open(os.path.join(directory, name), "w", encoding="utf-8") as handle:
        handle.write(xml)


class CoverageGateTests(unittest.TestCase):
    def test_passes_when_domain_coverage_meets_threshold(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            write_cobertura(os.path.join(tmp, "run1"), "coverage.cobertura.xml", 7, 10)
            md_path = os.path.join(tmp, "out", "domain.md")
            result = subprocess.run(
                [sys.executable, SCRIPT, "--results-dir", tmp, "--threshold", "70", "--markdown-out", md_path],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertTrue(os.path.isfile(md_path))
            with open(md_path, encoding="utf-8") as handle:
                content = handle.read()
            self.assertIn("70.00%", content)
            self.assertIn("PASS", content)

    def test_fails_when_domain_coverage_is_below_threshold(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            write_cobertura(os.path.join(tmp, "run1"), "coverage.cobertura.xml", 69, 100)
            result = subprocess.run(
                [sys.executable, SCRIPT, "--results-dir", tmp, "--threshold", "70"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertNotEqual(result.returncode, 0)
            self.assertIn("below the required 70.00% threshold", result.stderr)

    def test_deduplicates_lines_across_multiple_test_assemblies(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            # Run 1 covers lines 1..4 of 10; Run 2 covers lines 1..8 of 10 -> union is 80%
            write_cobertura(os.path.join(tmp, "run1"), "coverage.cobertura.xml", 4, 10)
            write_cobertura(os.path.join(tmp, "run2"), "coverage.cobertura.xml", 8, 10)
            result = subprocess.run(
                [sys.executable, SCRIPT, "--results-dir", tmp, "--threshold", "70"],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(result.returncode, 0, result.stderr)
            self.assertIn("80.00%", result.stdout)


if __name__ == "__main__":
    unittest.main()
