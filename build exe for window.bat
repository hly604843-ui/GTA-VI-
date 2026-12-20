@echo off
setlocal
cd /d "%~dp0"
if not exist "Assets\first_intro.mp4" goto assets
if not exist "Assets\second_intro.mp4" goto assets
if not exist "Assets\background.png" goto assets
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF"
if not exist "%CSC%" goto missing
if not exist "%WPF%\PresentationFramework.dll" goto missing
if not exist "output" mkdir "output"
"%CSC%" /nologo /target:winexe /out:"output\GTA VI.exe" /reference:"%WPF%\PresentationFramework.dll" /reference:"%WPF%\PresentationCore.dll" /reference:"%WPF%\WindowsBase.dll" /reference:System.Xaml.dll "App.cs"
if errorlevel 1 goto fail
xcopy /E /I /Y "Assets" "output\Assets" >nul
if errorlevel 1 goto fail
echo Build successful.
if /i "%~1"=="/run" start "" "%~dp0output\GTA VI.exe"
exit /b 0
:assets
echo Missing Assets folder or files. Extract the COMPLETE package first.
goto fail
:missing
echo Windows .NET Framework compiler or WPF is missing.
:fail
echo Build failed. See error above.
pause
exit /b 1
