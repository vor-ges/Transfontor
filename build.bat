@echo off
setlocal
cd /d %~dp0

rem Transfontor installer build: test -> publish -> Inno Setup compile.
rem Double-click to run. Options are passed through to Installer\build.ps1:
rem   build.bat -FrameworkDependent   (runtime not bundled)
rem   build.bat -SkipTests            (skip dotnet test)
rem   build.bat -IsccPath <path>      (ISCC.exe location)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Installer\build.ps1" %*
set RESULT=%ERRORLEVEL%

if not %RESULT%==0 (
  echo.
  echo [ERROR] Build failed. See the message above.
) else (
  echo.
  echo Build succeeded.
)

pause
exit /b %RESULT%
