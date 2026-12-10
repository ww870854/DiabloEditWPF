@echo off
cd /d "%~dp0"
title DiabloEdit Startup Diagnostics

echo ============================================================
echo  Diablo Edit - Startup Diagnostics
echo  This launches the program, then prints the exit code and
echo  the startup error log (if one was created).
echo ============================================================
echo.

if not exist "DiabloEdit.exe" (
  echo [ERROR] DiabloEdit.exe was not found in this folder.
  echo Current folder: %CD%
  echo Please extract the FULL package and keep this .cmd next to DiabloEdit.exe.
  goto :end
)

echo Starting DiabloEdit.exe ...
echo.

DiabloEdit.exe

echo.
echo ------------------------------------------------------------
echo Exit code = %ERRORLEVEL%
echo ------------------------------------------------------------
echo.

if exist "startup-error.log" (
  echo [Found startup-error.log]
  echo.
  type "startup-error.log"
  echo.
) else (
  echo [No startup-error.log was created]
  echo.
  echo If the window did not appear while the exit code was 0:
  echo   1. Antivirus or group policy may have blocked it silently.
  echo   2. Requires 64-bit Windows 10 version 1607 or newer.
  echo   3. Make sure the whole package was extracted to a local folder.
  echo.
)

:end
echo Press any key to exit ...
pause >nul
