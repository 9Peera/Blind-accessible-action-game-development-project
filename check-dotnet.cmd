@echo off
rem Silent City: checks that .NET is installed in a way that can build and run the game.
rem Run it from the game folder:  check-dotnet.cmd
setlocal EnableExtensions
echo Silent City: checking .NET
echo.

set "FIRST="
for /f "delims=" %%i in ('where dotnet 2^>nul') do if not defined FIRST set "FIRST=%%i"
if not defined FIRST goto nodotnet
echo The dotnet command that runs is: "%FIRST%"

set "X64SDK="
dir /b /ad "%ProgramW6432%\dotnet\sdk\*" >nul 2>&1 && set "X64SDK=1"

echo "%FIRST%" | find /i "(x86)" >nul
if not errorlevel 1 goto x86first
if /i not "%FIRST%"=="%ProgramW6432%\dotnet\dotnet.exe" if defined X64SDK goto otherfirst

set "SDK="
for /f "tokens=1" %%v in ('dotnet --list-sdks 2^>nul') do set "SDK=%%v"
if not defined SDK goto nosdk

echo OK: .NET SDK %SDK% is installed and the dotnet command finds it.
echo You can run:  dotnet run --project src\SilentCity.Game -c Release
goto end

:nodotnet
echo PROBLEM: Windows cannot find the dotnet command.
echo If you have just installed the .NET SDK, close this window, open a new cmd and run this check again.
echo Otherwise install the .NET SDK x64 from https://dotnet.microsoft.com/download/dotnet/8.0
goto end

:x86first
echo PROBLEM: the 32-bit dotnet in "Program Files (x86)" runs first, and it cannot see the 64-bit SDK.
if defined X64SDK echo The 64-bit SDK IS installed in "%ProgramW6432%\dotnet".
if not defined X64SDK echo The 64-bit SDK is not installed: install the .NET SDK x64 from https://dotnet.microsoft.com/download/dotnet/8.0
echo Fix for good: Start, type "environment variables", open "Edit the system environment variables",
echo   Environment Variables, under System variables select Path, Edit,
echo   then move "C:\Program Files\dotnet\" above "C:\Program Files (x86)\dotnet\" (or delete the x86 line),
echo   OK three times, and open a new cmd.
echo Fix for this window only, type:
echo   set "PATH=%ProgramW6432%\dotnet;%%PATH%%"
goto end

:otherfirst
echo PROBLEM: another copy of dotnet runs first, and it has no SDK.
echo The 64-bit SDK IS installed in "%ProgramW6432%\dotnet", but Windows finds this one first:
where dotnet
echo Fix for good: Start, type "environment variables", open "Edit the system environment variables",
echo   Environment Variables. In both lists (User and System), select Path, Edit, and move
echo   "C:\Program Files\dotnet\" to the top, or delete the other dotnet line. OK, then open a new cmd.
echo Fix for this window only, type:
echo   set "PATH=%ProgramW6432%\dotnet;%%PATH%%"
goto end

:nosdk
if exist "%ProgramFiles(x86)%\dotnet\sdk\" echo PROBLEM: the SDK you installed is the 32-bit x86 one. The game needs the x64 SDK.
if exist "%ProgramFiles(x86)%\dotnet\sdk\" echo Fix: install the .NET SDK x64 from https://dotnet.microsoft.com/download/dotnet/8.0 then open a new cmd.
if exist "%ProgramFiles(x86)%\dotnet\sdk\" goto end
echo PROBLEM: dotnet is installed, but only the .NET Runtime, not the SDK.
echo The Runtime can run programs but cannot build them. Installed runtimes:
dotnet --list-runtimes
echo.
echo Fix: install the .NET SDK x64 (the SDK column, not Runtime) from https://dotnet.microsoft.com/download/dotnet/8.0
echo then close this window, open a new cmd and run this check again.
goto end

:end
echo.
endlocal
