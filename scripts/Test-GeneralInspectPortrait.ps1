param([string]$ModAssembly = '')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
if (!$ModAssembly) { $ModAssembly = Join-Path $projectRoot 'artifacts/KingdomGeneral/KingdomGeneral.dll' }
$env:MSBuildEnableWorkloadResolver = 'false'
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.work/dotnet-home'
$previousInspectMode = $env:KG_INSPECT_PORTRAIT_ONLY
try {
    $env:KG_INSPECT_PORTRAIT_ONLY = '1'
    & dotnet run --project (Join-Path $projectRoot 'tests/KingdomGeneral.SmokeTests') -c Release -- $ModAssembly 'D:/steam/steamapps/common/Slay the Spire 2/data_sts2_windows_x86_64' 'D:/steam/steamapps/workshop/content/2868840/3737335127/BaseLib'
    if ($LASTEXITCODE -ne 0) { throw '图鉴详情卡图回归失败。' }
} finally {
    $env:KG_INSPECT_PORTRAIT_ONLY = $previousInspectMode
}
