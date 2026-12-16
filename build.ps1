param([string]$Msys = "$env:LOCALAPPDATA\PocketPaneDev\msys64", [switch]$Install, [switch]$ShellOnly)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Invoke-Checked {
    $Command, $Arguments = $args
    & $Command @Arguments
    if ($LASTEXITCODE) { throw "$Command failed with $LASTEXITCODE" }
}
$out = "$PSScriptRoot\artifacts\win-x64"
New-Item -Type Directory -Force $out | Out-Null
if (!$ShellOnly) {
    $env:MSYSTEM = 'UCRT64'
    $env:CHERE_INVOKING = '1'
    $bash = "$Msys\usr\bin\bash.exe"
    if ($Install) {
        Invoke-Checked $bash -lc 'pacman -S --needed --noconfirm mingw-w64-ucrt-x86_64-{cmake,gcc,openssl,libplist,gstreamer,gst-plugins-base,pkgconf,gst-plugins-good,gst-plugins-bad,gst-libav}'
    }
    $revision = '90adc43ffe041434cc14a4591c9758771b1c2da1'
    $source = ".build\uxplay-$revision"
    if (!(Test-Path "$source\.git")) {
        Invoke-Checked git init $source
    }
    if (!(Test-Path "$source\.git\FETCH_HEAD")) {
        Invoke-Checked git -C $source fetch --depth 1 https://github.com/FDH2/UxPlay $revision
    }
    # Re-export into a private generated tree so repeated builds never stack patches.
    Invoke-Checked git -C $source archive --format=tar -o ../source.tar $revision
    New-Item -Type Directory -Force .build\src | Out-Null
    Invoke-Checked tar -xf .build\source.tar -C .build\src
    Invoke-Checked git apply --directory=.build/src native/uxplay.patch
    Copy-Item native\host.hpp .build\src
    Invoke-Checked $bash -lc 'cmake -S .build/src -B .build/bin -G Ninja -DCMAKE_BUILD_TYPE=Release -DNO_X11_DEPS=ON -DNO_MARCH_NATIVE=ON && cmake --build .build/bin --parallel 6'
    Copy-Item .build\bin\uxplay.exe "$out\PocketPane.Receiver.exe"
    Copy-Item .build\src\lib\llhttp\LICENSE-MIT "$out\llhttp-LICENSE.txt"
    Copy-Item .build\src\LICENSE "$out\UxPlay-LICENSE.txt"
    Invoke-Checked $bash -lc 'pacman -Q > artifacts/win-x64/packages.txt'
    [IO.File]::WriteAllText("$out\runtime.txt", (Resolve-Path "$Msys\ucrt64").Path)
}
Invoke-Checked dotnet publish src -c Release -r win-x64 --self-contained false -o $out
Invoke-Checked dotnet run --project tests -c Release
Copy-Item THIRD-PARTY.md $out
New-Item -Type Directory -Force "$out\licenses" | Out-Null
Copy-Item licenses\*.txt "$out\licenses"
