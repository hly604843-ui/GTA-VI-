@echo off
title Build GTA VI exe
cd /d "%~dp0"
set PY=py
where py >nul 2>nul
if errorlevel 1 set PY=python
where %PY% >nul 2>nul
if errorlevel 1 (
  echo Python is not installed. Get it from https://www.python.org/downloads/ and tick "Add python.exe to PATH".
  pause
  exit /b 1
)
echo [1/2] Installing PyInstaller...
%PY% -m pip install --upgrade pyinstaller
if errorlevel 1 ( echo pip failed. Check your internet. & pause & exit /b 1 )
echo [2/2] Building GTA VI.exe ...
%PY% -m PyInstaller --onefile --noconsole --clean --name "GTA VI" --add-data "index.html;." --add-data "assets;assets" GTA_VI.py
if exist "dist\GTA VI.exe" (
  echo.
  echo SUCCESS!  dist\GTA VI.exe  - a single file, double-click it.
  start "" "dist"
) else (
  echo FAILED - send a screenshot of this window to Claude.
)
pause
