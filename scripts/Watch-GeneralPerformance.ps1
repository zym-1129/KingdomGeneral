param(
    [ValidateRange(1, 3600)][int]$Seconds = 120,
    [string]$OutputPath = ''
)

# Read-only OS sampling. Does not attach a debugger, launch/stop the game,
# change mods/settings, or read/write player saves. UI/render stalls still
# need an exact user timestamp or an engine trace for attribution.
$ErrorActionPreference = 'Stop'
if (!$OutputPath) {
    $OutputPath = Join-Path $PSScriptRoot '../.work/performance/live.jsonl'
}
$resolvedOutput = [IO.Path]::GetFullPath($OutputPath)
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($resolvedOutput)) | Out-Null
$previous = @{}
$until = [DateTime]::UtcNow.AddSeconds($Seconds)
$osMemory = $null
$iteration = 0
$writer = [IO.StreamWriter]::new($resolvedOutput, $true, [Text.UTF8Encoding]::new($false))
try {
    while ([DateTime]::UtcNow -lt $until) {
        $now = [DateTimeOffset]::Now
        if (($iteration % 5) -eq 0) {
            $os = Get-CimInstance Win32_OperatingSystem
            $osMemory = [ordered]@{
                physicalTotalBytes = [long]$os.TotalVisibleMemorySize * 1KB
                physicalFreeBytes = [long]$os.FreePhysicalMemory * 1KB
                commitLimitBytes = [long]$os.TotalVirtualMemorySize * 1KB
                commitAvailableBytes = [long]$os.FreeVirtualMemory * 1KB
            }
        }
        $processes = @(Get-Process -Name SlayTheSpire2 -ErrorAction SilentlyContinue)
        $samples = @($processes | ForEach-Object {
            $process = $_
            $cpu = $process.TotalProcessorTime.TotalSeconds
            $cpuOneCore = $null
            if ($previous.ContainsKey($process.Id)) {
                $last = $previous[$process.Id]
                $elapsed = ($now - $last.time).TotalSeconds
                if ($elapsed -gt 0) { $cpuOneCore = [math]::Round(100 * ($cpu - $last.cpu) / $elapsed, 2) }
            }
            $previous[$process.Id] = @{time = $now; cpu = $cpu}
            [ordered]@{
                pid = $process.Id; responding = $process.Responding
                privateBytes = $process.PrivateMemorySize64; workingSetBytes = $process.WorkingSet64
                threads = $process.Threads.Count; handles = $process.HandleCount
                cpuPercentOneCore = $cpuOneCore
            }
        })
        $line = [ordered]@{time = $now.ToString('o'); memory = $osMemory; games = $samples} | ConvertTo-Json -Depth 5 -Compress
        $writer.WriteLine($line)
        $writer.Flush()
        if (($iteration % 10) -eq 0) { Write-Output $line }
        $iteration++
        Start-Sleep -Milliseconds 1000
    }
}
finally { $writer.Dispose() }
Write-Output "Read-only samples saved: $resolvedOutput"
