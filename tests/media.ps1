param([string]$Msys = "$env:LOCALAPPDATA\PocketPaneDev\msys64")
$ErrorActionPreference = 'Stop'
$env:MSYSTEM = 'UCRT64'
$env:CHERE_INVOKING = '1'
New-Item -Type Directory -Force .build | Out-Null
& "$Msys\usr\bin\bash.exe" -lc 'g++ -std=c++17 tests/media.cpp -o .build/media.exe $(pkg-config --cflags --libs gstreamer-video-1.0)'
if ($LASTEXITCODE) { throw 'Fixture compilation failed' }
Add-Type -AssemblyName System.Windows.Forms
$form = New-Object System.Windows.Forms.Form
$form.ClientSize = New-Object Drawing.Size(640,480)
$info = New-Object Diagnostics.ProcessStartInfo
$info.FileName = (Resolve-Path .build/media.exe).Path
$info.UseShellExecute = $false
$info.CreateNoWindow = $true
$info.EnvironmentVariables['POCKETPANE_HWND'] = $form.Handle.ToString()
$info.EnvironmentVariables['PATH'] = "$Msys\ucrt64\bin;$env:SystemRoot\System32"
$info.RedirectStandardOutput = $true
$p = [Diagnostics.Process]::Start($info)
$read = $p.StandardOutput.ReadToEndAsync()
try {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (!$p.HasExited -and $watch.Elapsed.TotalSeconds -lt 25) {
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 15
    }
    if (!$p.HasExited) { $p.Kill(); throw 'Timeout' }
    if ($p.ExitCode) { throw "Pipeline failed with exit code $($p.ExitCode)" }
    $runs = $read.Result.Split([string[]]@("eos"), [StringSplitOptions]::RemoveEmptyEntries)
    foreach ($i in 0,1) {
        $expected = @('size 360 640','size 640 360')[$i]
        if (!$runs[$i].Contains($expected)) { throw "Missing $expected caps event" }
        $matchesFound = [regex]::Matches($runs[$i], 'frames (\d+)')
        if (!$matchesFound.Count) { throw 'No rendered frames' }
        $count = [int]$matchesFound[$matchesFound.Count - 1].Groups[1].Value
        if ($count -lt 45) { throw "Too few frames $count" }
        "Surface $i reported $count / 60 frames before EOS"
    }
} finally { $form.Dispose(); $p.Dispose() }
