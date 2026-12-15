# Measures the RAM, CPU, GPU and thread use of a running program (Windows).
# Usage:  powershell -ExecutionPolicy Bypass -File .\Measure-Usage.ps1
# Other program:  add  -Name "process name without .exe"
param(
    [string]$Name = "MDRG Analyzer Multi-Platform",
    [int]$IdleSeconds = 30
)

$p = Get-Process -Name $Name -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $p) { Write-Host "Start '$Name' first, then run this script again."; exit 1 }

$cores = [Environment]::ProcessorCount
$samples = @()
$peakWorkingSet = 0

Write-Host "Don't touch the program for $IdleSeconds seconds (idle test)."
$start = Get-Date
$lastTime = $start
$lastCpu = $p.TotalProcessorTime.TotalSeconds
$told = $false

while ($true) {
    Start-Sleep -Milliseconds 500
    $p.Refresh()
    if ($p.HasExited) { break }

    try {
        $now = Get-Date
        $cpu = $p.TotalProcessorTime.TotalSeconds
        $cpuPercent = 100 * ($cpu - $lastCpu) / ($now - $lastTime).TotalSeconds / $cores
        $threads = $p.Threads.Count
        $peakWorkingSet = [math]::Max($peakWorkingSet, $p.PeakWorkingSet64)

        # "Private working set" is the memory figure Task Manager shows.
        $mem = Get-CimInstance Win32_PerfFormattedData_PerfProc_Process -Filter "IDProcess=$($p.Id)"

        $like = "Name LIKE 'pid[_]$($p.Id)[_]%'"
        $engines = Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Filter $like -ErrorAction SilentlyContinue
        $gpu = ($engines | Group-Object { $_.Name -replace '^.*engtype_', '' } |
            ForEach-Object { ($_.Group | Measure-Object UtilizationPercentage -Sum).Sum } |
            Measure-Object -Maximum).Maximum
        $gpuMem = (Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory -Filter $like -ErrorAction SilentlyContinue |
            Measure-Object DedicatedUsage -Sum).Sum
    } catch { continue }

    $idle = ($now - $start).TotalSeconds -le $IdleSeconds
    if (-not $idle -and -not $told) {
        Write-Host "Now use the program normally (load, switch slots, save a COPY). Close it when done."
        $told = $true
    }

    $samples += [pscustomobject]@{
        Idle = $idle
        RamMB = $mem.WorkingSetPrivate / 1MB
        CPU = $cpuPercent
        GPU = [double]$gpu
        GpuMemMB = $gpuMem / 1MB
        Threads = $threads
    }
    $lastTime = $now
    $lastCpu = $cpu
}

function Show($label, $set) {
    if (-not $set) { return }
    $ram = $set | Measure-Object RamMB -Average -Maximum
    $c = $set | Measure-Object CPU -Average -Maximum
    $g = $set | Measure-Object GPU -Average -Maximum
    $v = $set | Measure-Object GpuMemMB -Maximum
    $t = $set | Measure-Object Threads -Maximum
    "{0}:" -f $label
    "  RAM (private): {0:N0} MB average, {1:N0} MB highest" -f $ram.Average, $ram.Maximum
    "  CPU:           {0:N1} % average, {1:N1} % highest" -f $c.Average, $c.Maximum
    "  GPU:           {0:N1} % average, {1:N1} % highest" -f $g.Average, $g.Maximum
    "  GPU memory:    {0:N0} MB highest (dedicated)" -f $v.Maximum
    "  Threads:       {0} highest" -f $t.Maximum
}

""
"Program: $Name"
"PC: $((Get-CimInstance Win32_Processor).Name), $cores logical processors"
"GPU: $((Get-CimInstance Win32_VideoController).Name -join ', ')"
Show "Idle" ($samples | Where-Object Idle)
Show "In use" ($samples | Where-Object { -not $_.Idle })
"Peak total working set: {0:N0} MB" -f ($peakWorkingSet / 1MB)