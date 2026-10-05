param(
    [Parameter(Mandatory)][ValidateSet('Install', 'Remove')][string]$Mode,
    [string]$GameDirectory = 'D:\steam\steamapps\common\Slay the Spire 2'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$modsDirectory = [IO.Path]::GetFullPath((Join-Path $GameDirectory 'mods'))
$targetDirectory = [IO.Path]::GetFullPath((Join-Path $modsDirectory 'KingdomGeneral'))
if ((Split-Path $targetDirectory -Parent) -ne $modsDirectory -or (Split-Path $targetDirectory -Leaf) -ne 'KingdomGeneral') {
    throw '部署目标必须是指定游戏mods目录中的KingdomGeneral子目录。'
}
if (Get-Process 'SlayTheSpire2' -ErrorAction SilentlyContinue) {
    throw '请先退出游戏，再部署或删除临时Mod，避免程序集仍被占用。'
}
$receiptPath = Join-Path $projectRoot '.work/deployment/KingdomGeneral.json'
$fileNames = @('KingdomGeneral.dll', 'KingdomGeneral.json')

if ($Mode -eq 'Install') {
    if (Test-Path -LiteralPath $targetDirectory) { throw '目标目录已存在；不覆盖未知文件，请先核对现有部署。' }
    $packageDirectory = Join-Path $projectRoot 'artifacts/KingdomGeneral'
    foreach ($name in $fileNames) {
        if (!(Test-Path -LiteralPath (Join-Path $packageDirectory $name))) { throw '缺少部署包，请先执行Build-General.ps1。' }
    }
    $manifest = Get-Content -LiteralPath (Join-Path $packageDirectory 'KingdomGeneral.json') -Raw | ConvertFrom-Json
    if ($manifest.id -ne 'KingdomGeneral' -or $manifest.has_pck -or !$manifest.has_dll) { throw '清单与DLL原型不匹配。' }
    $files = @($fileNames | ForEach-Object {
        @{ name = $_; sha256 = (Get-FileHash -LiteralPath (Join-Path $packageDirectory $_) -Algorithm SHA256).Hash }
    })
    New-Item -ItemType Directory -Path (Split-Path $receiptPath -Parent) -Force | Out-Null
    $receipt = @{ directory = $targetDirectory; status = 'installing'; files = $files; installedAt = [DateTimeOffset]::Now.ToString('o') }
    $receipt | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $receiptPath -Encoding utf8
    New-Item -ItemType Directory -Path $targetDirectory | Out-Null
    foreach ($name in $fileNames) {
        Copy-Item -LiteralPath (Join-Path $packageDirectory $name) -Destination (Join-Path $targetDirectory $name)
    }
    foreach ($file in $files) {
        if ((Get-FileHash -LiteralPath (Join-Path $targetDirectory $file.name) -Algorithm SHA256).Hash -ne $file.sha256) { throw '部署文件哈希不匹配。' }
    }
    $receipt.status = 'installed-awaiting-user-test'
    $receipt | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $receiptPath -Encoding utf8
    Write-Output "已部署：$targetDirectory；用户测试结束后执行Remove。"
    return
}

if (!(Test-Path -LiteralPath $receiptPath)) { throw '没有本项目部署记录，不删除未知目录。' }
$receipt = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json
if ($receipt.directory -ne $targetDirectory) { throw '部署记录与清理目标不符。' }
# Check every target and its ownership before removing any file; no recursive deletion.
foreach ($file in $receipt.files) {
    if ($file.name -notin $fileNames) { throw '部署记录包含非本Mod文件。' }
    $filePath = [IO.Path]::GetFullPath((Join-Path $targetDirectory $file.name))
    if ((Split-Path $filePath -Parent) -ne $targetDirectory) { throw '文件路径超出临时部署目录。' }
    if ((Test-Path -LiteralPath $filePath) -and (Get-FileHash -LiteralPath $filePath -Algorithm SHA256).Hash -ne $file.sha256) {
        throw "文件已被外部修改，未删除：$filePath"
    }
}
foreach ($file in $receipt.files) {
    $filePath = Join-Path $targetDirectory $file.name
    if (Test-Path -LiteralPath $filePath) { Remove-Item -LiteralPath $filePath }
}
if (Test-Path -LiteralPath $targetDirectory) {
    if (@(Get-ChildItem -LiteralPath $targetDirectory -Force).Count -eq 0) {
        Remove-Item -LiteralPath $targetDirectory
    } else {
        throw '本次部署文件已删除，目录中有其他文件，保留目录待核对。'
    }
}
$receipt.status = 'removed'
$receipt | Add-Member -NotePropertyName removedAt -NotePropertyValue ([DateTimeOffset]::Now.ToString('o')) -Force
$receipt | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $receiptPath -Encoding utf8
Write-Output "已清理本次临时部署：$targetDirectory"
