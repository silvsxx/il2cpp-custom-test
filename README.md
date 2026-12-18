# Il2CppDumper — Rec Room custom metadata adapter

This repository wraps the upstream [Perfare/Il2CppDumper](https://github.com/Perfare/Il2CppDumper) source as a submodule and applies a build-specific adapter for the supplied Rec Room 2024 metadata.

## What the adapter does

- Detects the custom metadata by validating its 64 shuffled header words and exact region layout.
- Reconstructs a canonical IL2CPP metadata **v29** header.
- Restores the core string, literal, type, method, field, parameter, property, event, generic, interface, and vtable table references.
- Repairs invalid `genericContainerIndex` values in the type-definition table.
- Adds a synthetic `Assembly-CSharp` image/assembly so the stock metadata reader can load the recovered definitions.

## Build

Clone with the upstream submodule:

```powershell
git clone --recurse-submodules https://github.com/silvsxx/il2cpp-custom-test.git
cd il2cpp-custom-test
.\build.ps1
```

Requirements: Git, Python 3, and the .NET 8 SDK.

## Run

```powershell
.\run.ps1 -GameAssembly "C:\path\GameAssembly.dll" -Metadata "C:\path\global-metadata.dat" -Output ".\dump"
```

The adapter is build-specific and validates the expected metadata size and shuffled-header values before changing the file. Standard metadata files continue through the original Il2CppDumper path unchanged.

## Current reduced-mode limitations

The custom image/assembly directory has not yet been reconstructed into its original partitions. The adapter exposes the recovered definitions through one synthetic `Assembly-CSharp` image. Custom-attribute data and optional Windows Runtime tables are omitted. Native registration discovery may therefore need manual addresses if the stock auto-search does not succeed.

Upstream source remains under its original license; see the upstream `LICENSE` file.
