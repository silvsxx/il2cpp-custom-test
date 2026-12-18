#!/usr/bin/env python3
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UPSTREAM = ROOT / "upstream" / "Il2CppDumper"
PROJECT = UPSTREAM / "Il2CppDumper"
PROGRAM = PROJECT / "Program.cs"
ADAPTER_SOURCE = ROOT / "src" / "CustomMetadataAdapter.cs"
ADAPTER_TARGET = PROJECT / "Il2Cpp" / "CustomMetadataAdapter.cs"

if not PROGRAM.exists():
    raise SystemExit("Upstream Il2CppDumper submodule is missing. Run: git submodule update --init --recursive")

program = PROGRAM.read_text(encoding="utf-8-sig")
if "CustomMetadataAdapter.IsSupportedCustomMetadata(file)" not in program:
    old = "if (BitConverter.ToUInt32(file, 0) == 0xFAB11BAF)"
    new = "if (BitConverter.ToUInt32(file, 0) == 0xFAB11BAF || CustomMetadataAdapter.IsSupportedCustomMetadata(file))"
    if old not in program:
        raise SystemExit("Could not locate the metadata file detection code in upstream Program.cs")
    program = program.replace(old, new, 1)

if "CustomMetadataAdapter.Normalize(metadataBytes)" not in program:
    old = "var metadataBytes = File.ReadAllBytes(metadataPath);"
    new = old + "\n            metadataBytes = CustomMetadataAdapter.Normalize(metadataBytes);"
    if old not in program:
        raise SystemExit("Could not locate metadata initialization in upstream Program.cs")
    program = program.replace(old, new, 1)

PROGRAM.write_text(program, encoding="utf-8")
ADAPTER_TARGET.parent.mkdir(parents=True, exist_ok=True)
ADAPTER_TARGET.write_text(ADAPTER_SOURCE.read_text(encoding="utf-8"), encoding="utf-8")
print("Applied the Rec Room custom metadata adapter to upstream Il2CppDumper.")
