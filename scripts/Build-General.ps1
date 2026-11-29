param(
    [string]$GameDirectory = 'D:\steam\steamapps\common\Slay the Spire 2',
    [string]$BaseLibDirectory = 'D:\steam\steamapps\workshop\content\2868840\3737335127\BaseLib'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$project = Join-Path $projectRoot 'src/KingdomGeneral/KingdomGeneral.csproj'
$env:MSBuildEnableWorkloadResolver = 'false'
$env:DOTNET_CLI_HOME = Join-Path $projectRoot '.work/dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
& python (Join-Path $PSScriptRoot 'generate_card_catalog.py') --check
if ($LASTEXITCODE -ne 0) { throw '卡牌目录未同步，请先执行generate_card_catalog.py。' }
& python (Join-Path $PSScriptRoot 'sync_dialogue_catalog.py') --check
if ($LASTEXITCODE -ne 0) { throw '对话目录未同步，请先执行sync_dialogue_catalog.py。' }
& python (Join-Path $PSScriptRoot 'audit_localizations.py') --summary
if ($LASTEXITCODE -ne 0) { throw '本地化键、元数据或格式变量不一致，请同步简体/繁体/英语文本。' }
& dotnet build $project -c Release '-p:NuGetAudit=false' '--ignore-failed-sources' "-p:GameDirectory=$GameDirectory" "-p:BaseLibDirectory=$BaseLibDirectory"
if ($LASTEXITCODE -ne 0) { throw '构建失败，未生成部署包。' }
$packageDirectory = Join-Path $projectRoot 'artifacts/KingdomGeneral'
New-Item -ItemType Directory -Path $packageDirectory -Force | Out-Null
foreach ($name in @('KingdomGeneral.dll', 'KingdomGeneral.json')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "src/KingdomGeneral/bin/Release/net9.0/$name") -Destination (Join-Path $packageDirectory $name)
}
Write-Output "部署包：$packageDirectory（仅DLL和清单，不包含游戏或依赖程序集）"
