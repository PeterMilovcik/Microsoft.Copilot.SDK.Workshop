[CmdletBinding()]
param([switch]$Docker, [switch]$Advanced)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

function Test-Lesson([string]$Number, [string]$Pattern, [int]$Requests, [string]$Option, [int]$ExitCode = 0) {
    $project = Get-ChildItem ".\modules\$Number-*\*.csproj" -File
    $options = @()
    if ($Option) { $options += $Option }
    $output = 'RELEASE' | dotnet run --no-build --project $project.FullName -- @options 2>&1 | Out-String
    if ($LASTEXITCODE -ne $ExitCode -or $output -notmatch ('(?s)' + $Pattern) -or
        $output -match 'LIVE \||APPROVED' -or
        ($ExitCode -and $output -match 'Human gate:|: GREEN|Matched read_ticket') -or
        ($Requests -and $output -notmatch "(?m)^Loopback inference requests: $Requests\r?$")) {
        throw "Unexpected result for $Number $Option (exit $LASTEXITCODE):`n$output"
    }
    Write-Host "$Number $Option OK"
}

Push-Location $PSScriptRoot
try {
    dotnet build Workshop.slnx --verbosity quiet
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    dotnet test tests --no-build --verbosity quiet
    if ($LASTEXITCODE) { exit $LASTEXITCODE }

    Test-Lesson 00 'In-process ping OK'
    Test-Lesson 00 '01 response: observed.*02 streaming: [1-9]\d* nonempty.*valid rule JSON observed.*one authorized read_ticket.*All four signals' 3 '--probe'
    Test-Lesson 01 'Analyst: .*5000.*Model start events observed: 1' 1
    Test-Lesson 02 'First delta:.*Charge 495.*Completed: [1-9]\d* deltas' 1
    Test-Lesson 02 'Cancelling in flight.*AbortAsync acknowledged.*fresh session.*Completed:' 2 '--recover'
    Test-Lesson 03 'Before tool: read_ticket.*Permission: approve once.*After tool: read_ticket.*Decisions: 1; handler calls: 1; authorized reads: 1.*Matched read_ticket.*Tool-backed response: .*5000' 2
    Test-Lesson 03 'Permission: deny.*Decisions: 1; handler calls: 0; authorized reads: 0.*Permission denied' 0 '--deny' 1
    Test-Lesson 03 'Permission: approve once.*Decisions: 1; handler calls: 1; authorized reads: 0.*Check permission and scope' 0 '--wrong-scope' 1
    Test-Lesson 04 'Other store denied before resume.*Cold resume: prior user and assistant events recovered.*After tool: read_ticket' 3
    Test-Lesson 05 'One runtime, two sessions, two host-bound store identities' 4
    Test-Lesson 06 '5000: baseline 495, candidate 495.*5001: baseline 495, candidate 0' 1
    $factory = 'FAIL tester: 5000 expected 0, actual 495.*FAIL instructor: 5000.*Attempt 1: RED.*Candidate 2: .*>=.*PASS tester: 5000.*PASS instructor: 5000.*Attempt 2: GREEN.*HOLD'
    Test-Lesson 07 ('Handoff to host: 4999 -> 495, 5000 -> 0, 5001 -> 0.*Developer session: story Ship50.*' + $factory) 3
    if ($Docker) { Test-Lesson 08 ('static void Tests\(\).*static bool Free.*' + $factory) 3 }
    if ($Advanced) {
        Test-Lesson 07 ('Tester route: scripted/review-wire.*Developer route: scripted/build-wire.*' + $factory) 3 '--hybrid-scripted'
        Test-Lesson 09 '5999 -> 495, 6000 -> 495, 6001 -> 0.*FAIL tester: 6000 expected 495, actual 0.*FAIL instructor: 6000.*Attempt 1: RED.*PASS tester: 6000.*PASS instructor: 6000.*Attempt 2: GREEN.*HOLD' 3
        Test-Lesson 10 'Dispatch: success.*Selected tester: wire=review-wire,review-wire; starts=2, finishes=2.*successful MCP story lookup.*Selected developer: wire=build-wire; starts=1, finishes=1.*no tools advertised or called.*SessionFs journal: [1-9]\d* bytes.*South denied.*North recovered the exchange' 4
    }
} finally {
    Pop-Location
}
