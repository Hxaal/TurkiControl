@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" exit /b 1
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:dist\TurkiControl.exe /resource:vendor\Nefarius.ViGEm.Client.dll,Client /resource:vendor\ViGEmBus_1.22.0.exe,Driver /resource:NOTICE.txt,Notices Bridge.cs Bundle.cs
if errorlevel 1 exit /b 1
start "" /wait "dist\TurkiControl.exe" test
if errorlevel 1 exit /b 1
echo Build and embedded resource checks passed.
