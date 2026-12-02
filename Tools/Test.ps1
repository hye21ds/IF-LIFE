param([string]$EditorData = 'C:\Program Files\Unity\Hub\Editor\6000.3.16f1\Editor\Data')
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskMono = Join-Path $EditorData 'MonoBleedingEdge\bin\mono.exe'
$taskCompiler = Join-Path $EditorData 'MonoBleedingEdge\lib\mono\4.5\csc.exe'
$taskOutput = Join-Path ([IO.Path]::GetTempPath()) ('if-life-check-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskOutput | Out-Null
$taskSources = @(Get-ChildItem (Join-Path $taskRoot 'Assets\IFLife\Core') -Filter '*.cs')
$taskSources += Get-ChildItem (Join-Path $taskRoot 'Assets\IFLife\Network') -Filter '*.cs'
$taskExecutable = Join-Path $taskOutput 'Regression.exe'
& $taskMono $taskCompiler /nologo /r:System.Runtime.Serialization.dll "/out:$taskExecutable" @($taskSources.FullName) @((Get-ChildItem (Join-Path $PSScriptRoot 'Tests') -Filter '*.cs').FullName)
if ($LASTEXITCODE -ne 0) { throw 'Regression compilation failed.' }
& $taskMono $taskExecutable (Join-Path $taskRoot 'Assets\IFLife\Resources\IFLife\Cards.json')
if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed.' }
$taskArgs = @('/nologo','/target:library','/define:UNITY_EDITOR',('/out:"' + (Join-Path $taskOutput 'IFLife.dll') + '"'))
$taskArgs += Get-ChildItem (Join-Path $EditorData 'Managed') -Filter 'Unity*.dll' -Recurse | ForEach-Object { '/r:"' + $_.FullName + '"' }
$taskArgs += '/r:"' + (Join-Path $EditorData 'MonoBleedingEdge\lib\mono\4.5\Facades\netstandard.dll') + '"'
$taskArgs += Get-ChildItem (Join-Path $taskRoot 'Assets\IFLife') -Filter '*.cs' -Recurse | ForEach-Object { '"' + $_.FullName + '"' }
$taskResponse = Join-Path $taskOutput 'Compile.rsp'
[IO.File]::WriteAllLines($taskResponse,$taskArgs)
& $taskMono $taskCompiler "@$taskResponse"
if ($LASTEXITCODE -ne 0) { throw 'Unity assembly compilation failed.' }
Write-Output 'PASS: runtime and editor scripts compile against the supplied Unity assemblies.'
