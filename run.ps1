[CmdletBinding(PositionalBinding = $false)]
param(
    [Parameter(Position = 0)][string]$Module,
    [switch]$Live,
    [switch]$Scripted,
    [switch]$Probe,
    [switch]$CheckTester,
    [switch]$CheckDeveloper,
    [switch]$Hybrid,
    [switch]$HybridScripted
)
$ErrorActionPreference = 'Stop'
$modes = @(@{
    '--live'=$Live; '--scripted'=$Scripted; '--probe'=$Probe
    '--check-tester'=$CheckTester; '--check-developer'=$CheckDeveloper
    '--hybrid'=$Hybrid; '--hybrid-scripted'=$HybridScripted
}.GetEnumerator() | Where-Object Value | ForEach-Object Key)
if ($Module -notmatch '^(0?[0-9]|10)$' -or $modes.Count -gt 1) {
    [Console]::Error.WriteLine('Usage: .\run.ps1 00-10 [-Live | -Scripted], 00 [-Probe | -CheckTester | -CheckDeveloper], 07 [-Hybrid | -HybridScripted]')
    exit 2
}
Push-Location $PSScriptRoot
try {
    $prefix = '{0:D2}-*' -f [int]$Module
    $projects = @(Get-ChildItem -Path ".\modules\$prefix\*.csproj" -File)
    if ($projects.Count -ne 1) { throw "Expected one project for $Module" }
    if ($Live -or $Hybrid -or $CheckTester -or $CheckDeveloper) {
        $app = Join-Path $projects[0].DirectoryName "bin\Debug\net10.0\$($projects[0].BaseName).dll"
        if (!(Test-Path -LiteralPath $app)) { throw 'First run: dotnet build Workshop.slnx' }
        dotnet $app @modes
    } else {
        dotnet run --project $projects[0].FullName -- @modes
    }
    exit $LASTEXITCODE
} finally {
    Pop-Location
}
