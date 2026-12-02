param([string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.16f1\Editor\Unity.exe')
$ErrorActionPreference='Stop'
$taskRoot=Split-Path $PSScriptRoot -Parent
$taskScratch=Join-Path ([IO.Path]::GetTempPath()) ('if-life-unity-smoke-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $taskScratch 'Assets\Editor'),(Join-Path $taskScratch 'Assets\Scenes'),(Join-Path $taskScratch 'ProjectSettings'),(Join-Path $taskScratch 'Packages') | Out-Null
Copy-Item -LiteralPath (Join-Path $taskRoot 'Assets\IFLife') -Destination (Join-Path $taskScratch 'Assets\IFLife') -Recurse
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'UnitySmoke.cs') -Destination (Join-Path $taskScratch 'Assets\Editor\UnitySmoke.cs')
$taskVersion=(Get-Item -LiteralPath $Editor).VersionInfo.ProductVersion
if ($taskVersion -notmatch '^(\d+\.\d+\.\d+[abfp]\d+)') { throw 'Could not determine the installed editor version.' }
[IO.File]::WriteAllText((Join-Path $taskScratch 'ProjectSettings\ProjectVersion.txt'),"m_EditorVersion: $($Matches[1])`n")
$taskModuleRoot=Join-Path (Split-Path $Editor -Parent) 'Data\Resources\PackageManager\BuiltInPackages'
$taskModules=@{}
Get-ChildItem -LiteralPath $taskModuleRoot -Directory | Where-Object {$_.Name -like 'com.unity.modules.*'} | ForEach-Object {$taskModules[$_.Name]='1.0.0'}
[IO.File]::WriteAllText((Join-Path $taskScratch 'Packages\manifest.json'),(@{dependencies=$taskModules} | ConvertTo-Json))
$taskSettings="%YAML 1.1`n%TAG !u! tag:unity3d.com,2011:`n--- !u!129 &1`nPlayerSettings:`n  m_ObjectHideFlags: 0`n  serializedVersion: 28`n  companyName: IFLifeTests`n  productName: Smoke_$([guid]::NewGuid().ToString('N'))`n"
[IO.File]::WriteAllText((Join-Path $taskScratch 'ProjectSettings\ProjectSettings.asset'),$taskSettings)
$taskLog=Join-Path $taskScratch 'UnitySmoke.log'
Write-Output ('SMOKE_PROJECT='+$taskScratch)
& $Editor -batchmode -nographics -projectPath $taskScratch -executeMethod IFLifeSmoke.Run -logFile $taskLog -quit | Out-Null
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $taskScratch 'SmokeResult.txt'))) {
    Get-Content -LiteralPath $taskLog -Tail 70
    throw "Unity smoke failed. See $taskLog"
}
Get-Content -LiteralPath (Join-Path $taskScratch 'SmokeResult.txt')
Write-Output ('LOG='+$taskLog)
