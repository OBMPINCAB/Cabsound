# Popper and VPX 10.9 (docs\vpx-109-migration-plan.md, phase 5). Popper must be closed. Always backs up first.
#   popper-109.ps1 add-emulator                       adds the "VPX 10.9" emulator (a copy of "Visual Pinball X")
#   popper-109.ps1 move "<table>" ...                 those tables start in 10.9
#   popper-109.ps1 back "<table>" ...                 those tables start in 10.8 again
#   popper-109.ps1 show                               lists the tables in 10.9 (changes nothing)
# A table = its file name without .vpx. -Database for a test copy.
param(
    [Parameter(Mandatory)][ValidateSet('add-emulator', 'move', 'back', 'show')][string]$Action,
    [string[]]$Tables = @(),
    [string]$Database = 'C:\vPinball\PinUPSystem\PUPDatabase.db',
    [string]$BackupDir = 'C:\vPinball\CabSound\App\backups'
)
$ErrorActionPreference = 'Stop'
$emuName = 'VPX 10.9'
$dirEmu = 'C:\VPinball 10.9'

Add-Type -TypeDefinition @'
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public static class PopDb {
  const string L = "winsqlite3.dll"; const CallingConvention C = CallingConvention.StdCall;
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_open_v2(byte[] f, out IntPtr db, int flags, IntPtr v);
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_close(IntPtr db);
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] s, int n, out IntPtr st, IntPtr t);
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_bind_text(IntPtr st, int i, byte[] v, int n, IntPtr d);
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_step(IntPtr st);
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_finalize(IntPtr st);
  [DllImport(L, CallingConvention = C)] static extern int sqlite3_column_count(IntPtr st);
  [DllImport(L, CallingConvention = C)] static extern IntPtr sqlite3_column_text(IntPtr st, int i);
  [DllImport(L, CallingConvention = C)] static extern IntPtr sqlite3_errmsg(IntPtr db);
  static IntPtr db;
  static byte[] U(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }
  static string P(IntPtr p) { if (p == IntPtr.Zero) return null; int n = 0; while (Marshal.ReadByte(p, n) != 0) n++; var b = new byte[n]; Marshal.Copy(p, b, 0, n); return Encoding.UTF8.GetString(b); }
  public static void Open(string f, bool write) { if (sqlite3_open_v2(U(f), out db, write ? 2 : 1, IntPtr.Zero) != 0) throw new Exception("open: " + P(sqlite3_errmsg(db))); }
  public static void Close() { sqlite3_close(db); db = IntPtr.Zero; }
  public static string[][] Run(string sql, params string[] values) {
    IntPtr st; if (sqlite3_prepare_v2(db, U(sql), -1, out st, IntPtr.Zero) != 0) throw new Exception(P(sqlite3_errmsg(db)) + ": " + sql);
    var rows = new List<string[]>();
    try {
      for (int i = 0; i < values.Length; i++) sqlite3_bind_text(st, i + 1, U(values[i]), -1, new IntPtr(-1));
      int r; while ((r = sqlite3_step(st)) == 100) { var row = new string[sqlite3_column_count(st)]; for (int i = 0; i < row.Length; i++) row[i] = P(sqlite3_column_text(st, i)); rows.Add(row); }
      if (r != 101) throw new Exception(P(sqlite3_errmsg(db)) + ": " + sql);
    } finally { sqlite3_finalize(st); }
    return rows.ToArray();
  }
}
'@

# One value of one row (Windows PowerShell unrolls single-row arrays).
function Get-One([string]$Sql, [string[]]$Values = @()) {
    $rows = [PopDb]::Run($Sql, $Values)
    if ($rows.Length -eq 0) { return $null }
    return $rows[0][0]
}

# No full-screen options: 10.9 does not know them and stops. No "START /min": the player window would start minimized.
$launch = @'
START "" "[STARTDIR]Launch\VPXSTARTER.exe" 30 10 60 "Visual Pinball Player" 2
cd /d "[DIREMU]"

SET VPXEXE=VPinballX_BGFX64.exe
if NOT "[ALTEXE]"=="" (SET VPXEXE=[ALTEXE] )

START "" %VPXEXE% -minimized -play "[GAMEFULLNAME]"

START "" /B curl -s -m 2 -X POST --data-urlencode "table=[GAMEFULLNAME]" --data-urlencode "emu=[DIREMU]" http://127.0.0.1:8089/service/gameLaunch
'@ -replace "`r`n", "`n" -replace "`n", "`r`n"

if ($Action -ne 'show') {
    $running = @(Get-Process | Where-Object { $_.ProcessName -match '^(PinUp|PuP|VPinball)' } | ForEach-Object { $_.ProcessName })
    if ($running.Count -gt 0) { throw "close these first: $($running -join ', ')" }
    $backup = Join-Path $BackupDir "PUPDatabase.db.$(Get-Date -f yyyyMMdd-HHmmss-fff).bak"
    Copy-Item -LiteralPath $Database -Destination $backup
    if ((Get-FileHash -LiteralPath $Database).Hash -ne (Get-FileHash -LiteralPath $backup).Hash) { throw 'backup differs' }
    "backup: $backup"
}

[PopDb]::Open($Database, $Action -ne 'show')
try {
    $emu = Get-One 'select EMUID from Emulators where EmuName = ?' @($emuName)
    if ($Action -eq 'show') {
        [PopDb]::Run("select GameFileName from Games where EMUID in (select EMUID from Emulators where EmuName = ?) order by GameFileName", ([string[]]@($emuName))) | ForEach-Object { $_ }
        return
    }
    [void][PopDb]::Run('begin immediate')
    try {
        if ($Action -eq 'add-emulator') {
            if ($emu) { throw "'$emuName' is already there" }
            $id = Get-One 'select max(EMUID) + 1 from Emulators'
            [void][PopDb]::Run('create temp table newemu as select * from Emulators where EMUID = 1')
            [void][PopDb]::Run('update newemu set EMUID = cast(? as integer), EmuName = ?, Description = ?, EmuDisplay = ?, DirGames = ?, EmuLaunchDir = ?, DirRoms = ?, LaunchScript = ?',
                ([string[]]@($id, $emuName, $emuName, $emuName, "$dirEmu\Tables", $dirEmu, '', $launch)))
            [void][PopDb]::Run('insert into Emulators select * from newemu')
            "added emulator $id '$emuName'"
        }
        else {
            if (-not $emu) { throw "add the '$emuName' emulator first" }
            if ($Tables.Count -eq 0) { throw 'no tables given' }
            foreach ($t in $Tables) {
                $old = "$t.vpx"; $new = "$t\$t.vpx"
                if ($Action -eq 'move') {
                    if (-not (Test-Path -LiteralPath "$dirEmu\Tables\$new")) { throw "not copied yet: $t" }
                    $from = $old; $to = $new; $fromEmu = '1'; $toEmu = $emu
                } else { $from = $new; $to = $old; $fromEmu = $emu; $toEmu = '1' }
                $n = Get-One 'select count(*) from Games where GameFileName = ? and EMUID = cast(? as integer)' @($from, $fromEmu)
                if ($n -ne '1') { throw "expected 1 game '$from', found $n" }
                [void][PopDb]::Run('update Games set GameFileName = ?, EMUID = cast(? as integer) where GameFileName = ? and EMUID = cast(? as integer)', ([string[]]@($to, $toEmu, $from, $fromEmu)))
                "$Action`: $t"
            }
        }
        $ok = Get-One 'pragma integrity_check'
        if ($ok -ne 'ok') { throw "integrity: $ok" }
        [void][PopDb]::Run('commit')
    }
    catch { [void][PopDb]::Run('rollback'); throw }
}
finally { [PopDb]::Close() }
