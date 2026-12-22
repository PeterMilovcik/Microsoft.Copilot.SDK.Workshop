param([string]$Slot = 'main', [Parameter(ValueFromRemainingArguments)][string[]]$Settings)

$ErrorActionPreference = 'Stop'
if ($Slot -cnotin 'main','tester','developer') { throw 'Expected main, tester or developer.' }
$name = 'WORKSHOP_' + $Slot.ToUpperInvariant()
Remove-Item "Env:$name" -ErrorAction SilentlyContinue
if ($Slot -eq 'main') { Remove-Item Env:WORKSHOP_MODEL -ErrorAction SilentlyContinue }
$app = Join-Path $PSScriptRoot 'modules\00-Preflight\bin\Debug\net10.0\Preflight.dll'
if (!(Test-Path -LiteralPath $app)) { throw 'First run: dotnet build Workshop.slnx' }
$selection = & dotnet $app setup $Slot @Settings
if ($LASTEXITCODE -or !$selection -or $selection -isnot [string]) { throw 'Profile not selected.' }
Set-Item "Env:$name" $selection
