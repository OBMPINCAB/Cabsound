@echo off
rem CabSound VpxMigrate: one folder per table for VPX 10.9 (docs\vpx-109-migration-plan.md).
rem   vpx-migrate plan                  all tables (docs\vpx-109-migration-report.md; changes nothing)
rem   vpx-migrate copy "<table>" ...    copy tables to C:\VPinball 10.9\Tables (VPX and Popper must be closed)
rem   vpx-migrate verify "<table>" ...  compare the copies with the 10.8 files (changes nothing)
rem   vpx-migrate media "<table>" ...   Popper media, playlists (tags) and title for 10.9's own launcher (Popper is only read)
cd /d "%~dp0"
dotnet build tools\CabSound.VpxMigrate -c Release > build-results.txt 2>&1
if errorlevel 1 (
  type build-results.txt
  echo BUILD FAILED - results saved to build-results.txt
  exit /b 1
)
dotnet run --project tools\CabSound.VpxMigrate -c Release --no-build -- %*
