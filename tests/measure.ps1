# Windows PowerShell 5.1. Emit only numeric samples from the running desktop app.
param([ValidateRange(1,86400)][int]$Seconds = 900)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient,Accessibility
if (!('PaneMetrics' -as [type])) {
    Add-Type -ReferencedAssemblies Accessibility -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using Accessibility;
public class PaneMetrics {
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint id, ref Guid guid,
        [MarshalAs(UnmanagedType.Interface)] out IAccessible result);

    public static string Read(IntPtr handle) {
        IAccessible surface;
        var guid = typeof(IAccessible).GUID;
        if (AccessibleObjectFromWindow(handle, 0xFFFFFFFC, ref guid, out surface) != 0)
            return "";
        return surface.get_accDescription(0);
    }
}
"@
}
$uia = [Windows.Automation.AutomationElement]
$condition = New-Object Windows.Automation.PropertyCondition($uia::NameProperty, 'Mirrored video')
$app = Get-Process PocketPane
$clock = [Diagnostics.Stopwatch]::StartNew()
$previousWorker = 0
while (!$app.HasExited -and $clock.Elapsed.TotalSeconds -lt $Seconds) {
    $worker = Get-Process PocketPane.Receiver -ErrorAction SilentlyContinue
    $app.Refresh()
    $ms = $clock.ElapsedMilliseconds
    $row = [ordered]@{elapsedMs=$ms; app=$app.Id; worker=$null; session=$null; age=$null
        fps=$null; firstFrameMs=$null; cpuPercent=$null; workingMiB=$null; width=$null; height=$null}
    if ($worker -and !$worker.HasExited) {
        $row.worker = $worker.Id
        $cpu = $worker.TotalProcessorTime.TotalMilliseconds + $app.TotalProcessorTime.TotalMilliseconds
        if ($previousWorker -eq $worker.Id -and $ms -gt $previous) {
            $row.cpuPercent = [Math]::Round(100 * ($cpu - $previousCpu) / ($ms - $previous) / [Environment]::ProcessorCount, 2)
        }
        $previous = $ms
        $previousCpu = $cpu
        $previousWorker = $worker.Id
        $row.workingMiB = [Math]::Round(($worker.WorkingSet64 + $app.WorkingSet64) / 1MB, 1)
    }
    try {
        $window = $uia::FromHandle($app.MainWindowHandle)
        $surface = $window.FindFirst([Windows.Automation.TreeScope]::Children, $condition)
        if ($surface) {
            $row.width = $surface.Current.BoundingRectangle.Width
            $row.height = $surface.Current.BoundingRectangle.Height
            $description = [PaneMetrics]::Read([IntPtr]$surface.Current.NativeWindowHandle)
            if ($description -match '^#(\d+)\s+([0-9:]+)\s+([0-9,.]+) FPS.*First frame (\d+) ms$') {
                $row.session = [int]$Matches[1]
                $row.age = $Matches[2]
                $row.fps = [double]$Matches[3].Replace(',', '.')
                $row.firstFrameMs = [int]$Matches[4]
            }
        }
    }
    catch [Windows.Automation.ElementNotAvailableException] { } # Surface changed between samples.
    [pscustomobject]$row
    Start-Sleep -Milliseconds 1000
}
