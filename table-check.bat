@echo off
rem CabSound TableCheck: sound/SSF checks for VPX tables.
rem   table-check scan              all tables (report file in this folder; changes nothing)
rem   table-check check "<table.vpx>"
rem   table-check mono "<table.vpx>"   (backup in App\backups first; VPX and Popper must be closed)
rem   table-check backglass "<table.vpx>" SFX_* "Some Callout"   (those sounds to the backbox; same safety steps)
cd /d "%~dp0"
dotnet build tools\CabSound.TableCheck -c Release > build-results.txt 2>&1
if errorlevel 1 (
  type build-results.txt
  echo BUILD FAILED - results saved to build-results.txt
  exit /b 1
)
dotnet run --project tools\CabSound.TableCheck -c Release --no-build -- %*
