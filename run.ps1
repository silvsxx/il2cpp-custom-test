param(
    [Parameter(Mandatory = $true)][string]$GameAssembly,
    [Parameter(Mandatory = $true)][string]$Metadata,
    [string]$Output = ".\dump"
)
$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Dll = Join-Path $Root "upstream\Il2CppDumper\Il2CppDumper\bin\Release\net8.0\Il2CppDumper.dll"
if (-not (Test-Path $Dll)) { throw "Il2CppDumper is not built. Run .\build.ps1 first." }
dotnet $Dll $GameAssembly $Metadata $Output
