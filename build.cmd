@echo off
rem Builds Handsfree with the compiler that comes with Windows. Nothing to install.
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\FrameworkArm64\v4.0.30319\csc.exe
if not exist "%CSC%" (echo .NET Framework 4.8 was not found. & exit /b 1)
set REFS=/r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Net.Http.dll /r:System.Web.Extensions.dll /r:System.Security.dll
set RES=/res:src\assets\bridge.js,bridge.js /res:src\assets\focus-timer.html,focus-timer.html /res:src\assets\rock-paper-scissors.html,rock-paper-scissors.html
if not exist dist mkdir dist
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu /win32icon:src\assets\app.ico /out:dist\Handsfree.exe %RES% %REFS% src\*.cs || exit /b 1
echo Built dist\Handsfree.exe
if /i not "%~1"=="test" exit /b 0
"%CSC%" /nologo /codepage:65001 /target:exe /define:NOMAIN /out:dist\Tests.exe %RES% %REFS% src\*.cs tests\Tests.cs || exit /b 1
"%CSC%" /nologo /codepage:65001 /target:exe /define:NOMAIN /out:dist\Smoke.exe %RES% %REFS% src\*.cs tests\WindowsSmoke.cs || exit /b 1
"%CSC%" /nologo /codepage:65001 /target:exe /define:NOMAIN /out:dist\Browsers.exe %RES% %REFS% src\*.cs tests\Browsers.cs || exit /b 1
dist\Tests.exe || exit /b 1
