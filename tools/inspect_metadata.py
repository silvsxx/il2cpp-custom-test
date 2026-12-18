#!/usr/bin/env python3
"""Inspect a Unity IL2CPP global-metadata.dat without assuming the standard header.

This is a diagnostic helper, not a metadata parser or decryption tool.
"""
from __future__ import annotations

import argparse
import math
import re
import struct
from pathlib import Path


def entropy(data: bytes) -> float:
    if not data:
        return 0.0
    counts = [0] * 256
    for value in data:
        counts[value] += 1
    size = len(data)
    return -sum((n / size) * math.log2(n / size) for n in counts if n)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("metadata", type=Path)
    parser.add_argument("--words", type=int, default=64,
                        help="number of little-endian uint32 words to display")
    args = parser.parse_args()

    data = args.metadata.read_bytes()
    print(f"File: {args.metadata}")
    print(f"Size: {len(data):,} bytes (0x{len(data):X})")
    print(f"First 64 bytes: {data[:64].hex(' ')}")
    print(f"Standard IL2CPP magic present: {b'\\xaf\\x1b\\xb1\\xfa' in data}")
    print(f"Whole-file entropy: {entropy(data):.4f} bits/byte")

    count = min(args.words, len(data) // 4)
    print(f"\nFirst {count} little-endian uint32 values:")
    for start in range(0, count, 4):
        values = struct.unpack_from("<" + "I" * min(4, count - start),
                                    data, start * 4)
        print(f"  +0x{start * 4:04X}: " +
              "  ".join(f"0x{x:08X}" for x in values))

    strings = list(re.finditer(rb"[ -~]{4,}", data))
    print(f"\nPrintable ASCII runs (4+ chars): {len(strings):,}")
    for match in strings[:30]:
        value = match.group().decode("ascii", errors="replace")
        print(f"  0x{match.start():08X}: {value[:120]}")


if __name__ == "__main__":
    main()
