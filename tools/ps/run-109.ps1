# Runs tables in VPX 10.9 one after another (about 30 s each), takes a playfield screenshot, and reports crashes and log errors.
# The screens are in use meanwhile. VPX and Popper must be closed.
#   run-109.ps1 -Out <folder> "<table>" "<table>" ...
param([Parameter(Mandatory)][string]$Out, [int]$Seconds = 32, [Parameter(Mandatory, ValueFromRemainingArguments)][string[]]$Tables)
$ErrorActionPreference = 'Stop'
$root = 'C:\VPinball 10.9'
$log = "$env:APPDATA\VPinballX\10.9\vpinball.log"
if (Get-Process | Where-Object { $_.ProcessName -match '^(VPinball|PinUp)' }) { throw 'close VPX and Popper first' }
New-Item -ItemType Directory -Force $Out | Out-Null
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition 'using System.Runtime.InteropServices; public static class Dpi { [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); }'
[void][Dpi]::SetProcessDPIAware()

# Known harmless lines.
$ignore = 'DummyClass|deprecated|Late flip|AH100|StopSound|SetWindowAutofit|LabelSet|Font not found|Duplicate playlist|PlayFile not found|Glass height'

foreach ($t in $Tables) {
    $vpx = "$root\Tables\$t\$t.vpx"
    if (-not (Test-Path -LiteralPath $vpx)) { "FAIL  $t : not copied"; continue }
    $from = (Get-Item $log).Length
    $start = Get-Date
    $p = Start-Process -FilePath "$root\VPinballX_BGFX64.exe" -ArgumentList "-minimized -play `"$vpx`"" -PassThru
    $alive = $true; $up = $null
    for ($i = 0; $i -lt 60; $i++) {
        Start-Sleep 1
        if ($p.HasExited) { $alive = $false; break }
        if ($null -eq $up) {
            $s = [IO.File]::Open($log, 'Open', 'Read', 'ReadWrite'); [void]$s.Seek($(if ($s.Length -lt $from) { 0 } else { $from }), 'Begin'); $txt = (New-Object IO.StreamReader $s).ReadToEnd(); $s.Close()
            if ($txt -match 'Static PreRender done|Startup done') { $up = $i }
        }
        elseif ($i - $up -ge $Seconds - 10) { break }
    }
    if ($alive) {
        try {
            $b = New-Object Drawing.Bitmap 3840, 2160; $g = [Drawing.Graphics]::FromImage($b); $g.CopyFromScreen(0, 0, 0, 0, $b.Size); $g.Dispose()
            $small = New-Object Drawing.Bitmap $b, 960, 540; $small.RotateFlip('Rotate90FlipNone'); $small.Save("$Out\$t.png"); $small.Dispose(); $b.Dispose()
        } catch { "      screenshot failed: $($_.Exception.Message)" }
        [void]$p.CloseMainWindow()
        $how = 'closed'
        if (-not $p.WaitForExit(12000)) { Stop-Process -Id $p.Id -Force -Confirm:$false; $how = 'forced close' }
    }
    Start-Sleep 3
    $s = [IO.File]::Open($log, 'Open', 'Read', 'ReadWrite'); [void]$s.Seek($(if ($s.Length -lt $from) { 0 } else { $from }), 'Begin'); $txt = (New-Object IO.StreamReader $s).ReadToEnd(); $s.Close()
    $lines = $txt -split "`r?`n"
    $errors = @($lines | Where-Object { $_ -match ' (ERROR|WARN|FATAL) ' -and $_ -notmatch $ignore } | ForEach-Object { ($_ -replace '^\S+ \S+ +', '').Substring(0, [Math]::Min(150, ($_ -replace '^\S+ \S+ +', '').Length)) } | Select-Object -Unique)
    $color = if ($txt -match 'Serum:.*Loaded .*\.c') { 'Serum' } elseif ($txt -match 'Loading VNI') { 'pal+vni' } elseif ($txt -match 'Loading PAL') { 'pal only' } else { '-' }
    $parts = @(); $parts += "color $color"
    if ($txt -match 'Found altsound') { $parts += 'AltSound' }
    if ($txt -match 'PUP path: ') { $parts += 'PuP' }
    if ($txt -match 'WemosD1MPStripController LED Strips 0 initialized') { $parts += 'LEDs' }
    if ($txt -match 'Game found: name=(\w+)') { $parts += "ROM $($Matches[1])" }
    $scriptErrors = [regex]::Matches($txt, 'OnScriptError').Count
    $state = if (-not $alive) { 'CRASH' } elseif ($scriptErrors -gt 0) { 'ERROR' } elseif ($null -eq $up) { 'SLOW ' } else { 'OK   ' }
    $end = if ($alive) { "up after $up s, $how" } else { "exited after $([int]((Get-Date)-$start).TotalSeconds) s, code 0x{0:X8}" -f $p.ExitCode }
    "$state $t : $end; $($parts -join ', ')$(if ($scriptErrors) { "; $scriptErrors script errors" })"
    $errors | Select-Object -First 6 | ForEach-Object { "        $_" }
}
