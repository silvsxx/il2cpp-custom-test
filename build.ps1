$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root
git submodule update --init --recursive
python tools/apply_adaptation.py
dotnet build upstream/Il2CppDumper/Il2CppDumper.sln -c Release -f net8.0
