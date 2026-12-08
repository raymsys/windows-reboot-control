@echo off
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo csc.exe not found. .NET Framework 4.x is required.
    exit /b 1
)
cd /d "%~dp0src"
if not exist ..\bin mkdir ..\bin
"%CSC%" /nologo /target:winexe /codepage:65001 /win32icon:Guard.ico /win32manifest:app.manifest /out:..\bin\RestartGuard.exe Strings.cs RestartGuard.cs GuardWindow.cs RenewalTask.cs
