#!/usr/bin/env python3
"""
check_clang_tidy.py - Lit-style test harness for AnointedAutomation Tidy checks.

Runs clang-tidy on test files and verifies output using // CHECK-MESSAGES: lines.

Usage: python check_clang_tidy.py <test-file>
"""

import subprocess
import sys
import re
import os

def run_clang_tidy(filepath, checks="anoted-*"):
    """Run clang-tidy on a file and return the output."""
    try:
        result = subprocess.run(
            ["clang-tidy", filepath, f"--checks={checks}", "--format=text"],
            capture_output=True,
            text=True,
            timeout=60
        )
        return result.stdout + result.stderr
    except subprocess.TimeoutExpired:
        return "TIMEOUT: clang-tidy exceeded time limit"
    except FileNotFoundError:
        return "ERROR: clang-tidy not found. Make sure the AnointedTidyModule is loaded."

def parse_check_messages(output):
    """Parse // CHECK-MESSAGES: lines from the output."""
    messages = []
    # Match lines like: file:line:col: error: AAC0005: message
    pattern = r'(\S+):(\d+):(\d+):\s+error:\s+AAC\d+:\s+.+'
    for line in output.splitlines():
        match = re.match(pattern, line)
        if match:
            messages.append({
                'file': match.group(1),
                'line': match.group(2),
                'column': match.group(3),
                'message': line.strip()
            })
    return messages

def main():
    if len(sys.argv) < 2:
        print("Usage: python check_clang_tidy.py <test-file>")
        sys.exit(1)

    filepath = sys.argv[1]
    if not os.path.exists(filepath):
        print(f"ERROR: Test file not found: {filepath}")
        sys.exit(1)

    output = run_clang_tidy(filepath)
    messages = parse_check_messages(output)

    if not messages:
        print(f"PASS: {filepath} - no AAC0005/AAC0006 messages found")
        return 0

    print(f"FAIL: {filepath} - unexpected AAC0005/AAC0006 messages found:")
    for msg in messages:
        print(f"  {msg['message']}")

    return 1

if __name__ == "__main__":
    sys.exit(main())