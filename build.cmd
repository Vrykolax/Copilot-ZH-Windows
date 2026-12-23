@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" exit /b 2
if not exist bin mkdir bin
set "FLAGS=/nologo /codepage:65001 /platform:x64 /optimize+ /resource:labels.txt,labels.txt /resource:community.txt,community.txt"
"%FX%\csc.exe" %FLAGS% /target:exe /out:bin\Tests.exe Translator.cs Tests.cs
if errorlevel 1 exit /b 1
bin\Tests.exe
if errorlevel 1 exit /b 1
"%FX%\csc.exe" %FLAGS% /target:winexe /out:bin\CopilotZH.exe "/r:%FX%\WPF\UIAutomationClient.dll" "/r:%FX%\WPF\UIAutomationTypes.dll" "/r:%FX%\WPF\WindowsBase.dll" Helper.cs Translator.cs
if errorlevel 1 exit /b 1
echo Built bin\CopilotZH.exe
endlocal
