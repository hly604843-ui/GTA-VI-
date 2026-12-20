@echo off
cd /d "%~dp0"
rem Quick test: the download takes only 20 seconds
py GTA_VI.py --fast
if errorlevel 1 python GTA_VI.py --fast
