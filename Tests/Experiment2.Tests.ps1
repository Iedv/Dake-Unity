$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Add-Type -Path @(
    (Join-Path $projectRoot 'Assets/实验二脚本/Exp2RuleParser.cs'),
    (Join-Path $projectRoot 'Assets/实验二脚本/Exp2Session.cs')
)
$script:checks = 0
function Assert-True([bool]$condition, [string]$description) {
    if (-not $condition) { throw "FAIL: $description" }
    $script:checks++
}
function Parse-Rule([string]$inputRule, [bool]$valid, [bool]$matches = $false) {
    $parsed = $null
    $problem = $null
    $actual = [Exp2RuleParser]::TryParse($inputRule, [ref]$parsed, [ref]$problem)
    Assert-True ($actual -eq $valid) "Parse: $inputRule ($problem)"
    if ($valid) { Assert-True ($parsed.MatchesSimulation() -eq $matches) "Match: $inputRule" }
    else { Assert-True (-not [string]::IsNullOrWhiteSpace($problem)) 'Invalid rules explain the error' }
    return $parsed
}

$syn = 'alert tcp $EXTERNAL_NET any -> $HOME_NET any (msg:"SYN test"; flags:S; detection_filter:track by_src, count 5, seconds 10; sid:1000004; rev:2;)'
$parsed = Parse-Rule $syn $true $true
Assert-True ($parsed.Sid -eq 1000004 -and $parsed.Revision -eq 2 -and $parsed.Message -eq 'SYN test') 'Use the matching rule identity'
$null = Parse-Rule 'alert tcp flags:S' $false
$null = Parse-Rule ($syn.Replace('msg:"SYN test"; ', '')) $false
$null = Parse-Rule ($syn.Replace('SYN test"', 'SYN test')) $false
$null = Parse-Rule ($syn.Replace('flags:S;', 'flags:SA;')) $true $false
$null = Parse-Rule ($syn.Replace('SYN test', 'flags:S').Replace('flags:S;','flags:A;')) $true $false
$null = Parse-Rule ($syn.Replace('alert tcp','notalert tcp')) $false
$null = Parse-Rule ($syn.Replace('flags:S;','flags: S;')) $true $true
$null = Parse-Rule ($syn.Replace('msg:"SYN test"','msg:"SYN; flags:A"')) $true $true
$null = Parse-Rule ($syn.Replace('SYN test','SYN \"quoted\"')) $true $true
$null = Parse-Rule ($syn.Replace('SYN test','')) $false
$null = Parse-Rule ($syn.Replace('SYN test','[msg]')) $false
$null = Parse-Rule ($syn.Replace('flags:S;', 'flags:S; flags:A;')) $false
$null = Parse-Rule ($syn.Replace('sid:1000004','sid:999999999999999999999')) $false
$null = Parse-Rule ($syn.Replace('sid:1000004','sid:-1')) $false
$null = Parse-Rule ($syn.Replace('rev:2;', 'rev:2')) $false
$null = Parse-Rule ($syn.Replace('count 5','count 6')) $true $false
$null = Parse-Rule ($syn.Replace('seconds 10','seconds 1')) $true $false
$null = Parse-Rule ($syn.Replace('seconds 10','seconds 0')) $false
$null = Parse-Rule ($syn.Replace('flags:S;','flags:FPU;')) $true $false
$null = Parse-Rule ($syn.Replace('flags:S;','flags:0;')) $true $false
$null = Parse-Rule ($syn.Replace('tcp','udp').Replace('flags:S; ','')) $true $false
$null = Parse-Rule ($syn.Replace('flags:S;','content:"|00 00 00 00|"; depth:4; offset:8;')) $true $false
$null = Parse-Rule ($syn.Replace('$HOME_NET', '192.168.2.2')) $false
$null = Parse-Rule ('x' * 5000) $false

[Exp2Session]::Reset('alice')
Assert-True ($null -ne [Exp2Session]::SubmissionBlockReason()) 'Cannot submit before starting'
[Exp2Session]::ConfirmDetection()
Assert-True (-not [Exp2Session]::DetectionSaved) 'Cannot detect before starting'
[Exp2Session]::ConfirmStart('started')
[Exp2Session]::ConfirmCompletion()
Assert-True (-not [Exp2Session]::Completed) 'Cannot complete without a saved detection'
Assert-True ($null -ne [Exp2Session]::SubmissionBlockReason()) 'Starting alone does not unlock submission'
[Exp2Session]::ConfirmDetection()
Assert-True ($null -eq [Exp2Session]::SubmissionBlockReason()) 'Saved detection unlocks submission'
[Exp2Session]::IsSaving = $true
Assert-True ($null -ne [Exp2Session]::SubmissionBlockReason()) 'Block duplicate submissions while saving'
[Exp2Session]::IsSaving = $false
[Exp2Session]::ConfirmCompletion()
Assert-True ($null -ne [Exp2Session]::SubmissionBlockReason()) 'Block submissions after completion'
[Exp2Session]::EnsureUser('alice')
Assert-True ([Exp2Session]::Completed) 'Preserve the current user session'
[Exp2Session]::EnsureUser('bob')
Assert-True (-not [Exp2Session]::Started -and -not [Exp2Session]::Completed) 'Reset when the user changes'
[Exp2Session]::ConfirmStart('detected')
Assert-True ([Exp2Session]::DetectionSaved -and -not [Exp2Session]::Completed) 'Resume saved detection'
[Exp2Session]::ConfirmStart('completed')
Assert-True ([Exp2Session]::Completed) 'Resume a completed record without rewriting it'
Write-Output "PASS: $script:checks experiment-two parser and progress checks."
