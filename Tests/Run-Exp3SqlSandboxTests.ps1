$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$outputDir = Join-Path $repoRoot 'Temp/Exp3SqlSandboxTests'
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null
$sdkLine = (& dotnet --list-sdks | Select-Object -Last 1)
if ($LASTEXITCODE -ne 0 -or !$sdkLine) { throw 'A .NET SDK is required.' }
$sdkVersion = ($sdkLine -split ' ')[0]
$sdkRoot = [regex]::Match($sdkLine, '\[(.*)\]').Groups[1].Value
$dotnetRoot = Split-Path -Parent $sdkRoot
$compiler = Join-Path $sdkRoot "$sdkVersion/Roslyn/bincore/csc.dll"
$refVersion = Get-ChildItem (Join-Path $dotnetRoot 'packs/Microsoft.NETCore.App.Ref') -Directory |
    Sort-Object { [version]$_.Name } | Select-Object -Last 1
$refDir = Get-ChildItem (Join-Path $refVersion.FullName 'ref') -Directory | Select-Object -First 1
$references = Get-ChildItem $refDir.FullName -Filter '*.dll' | ForEach-Object { '/reference:' + $_.FullName }
$assembly = Join-Path $outputDir 'Exp3SqlSandboxTests.dll'
$sandboxSource = Get-ChildItem (Join-Path $repoRoot 'Assets') -Recurse -Filter 'Exp3SqlSandbox.cs' |
    Select-Object -First 1 -ExpandProperty FullName
$compileArgs = @('/nologo', '/langversion:9', '/target:exe', '/nostdlib+', ('/out:' + $assembly)) +
    $references + @($sandboxSource,
        (Join-Path $PSScriptRoot 'Exp3SqlSandboxTests.cs'))
& dotnet $compiler @compileArgs
if ($LASTEXITCODE -ne 0) { throw 'SQL sandbox test compilation failed.' }
$runtimeVersion = (& dotnet --list-runtimes | Where-Object { $_ -like 'Microsoft.NETCore.App *' } | Select-Object -Last 1) -split ' '
$runtimeConfig = @{ runtimeOptions = @{ tfm = $refDir.Name; framework = @{
    name = 'Microsoft.NETCore.App'; version = $runtimeVersion[1] } } } | ConvertTo-Json -Depth 4
[IO.File]::WriteAllText((Join-Path $outputDir 'Exp3SqlSandboxTests.runtimeconfig.json'), $runtimeConfig)
& dotnet $assembly
if ($LASTEXITCODE -ne 0) { throw 'SQL sandbox tests failed.' }
