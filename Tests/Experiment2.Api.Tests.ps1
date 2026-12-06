# Runs the real request coroutine against deterministic network/Unity API substitutes.
# This does not replace testing in the Unity Editor or a WebGL browser build.
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets/实验二脚本') -Filter *.cs | ForEach-Object FullName)
$sources += Join-Path $PSScriptRoot 'Support/UnityApiStubs.cs'
Add-Type -Path $sources
$count = [Exp2ApiChecks]::Run()
Write-Output "PASS: all experiment-two scripts compile against API stubs; $count request processing checks."
