@echo off
setlocal
cd /d "%~dp0.."
set "PATH=%CD%\local\ffmpeg-9.1-essentials_build\bin;%CD%\local\Release;%PATH%"
dotnet run --project App --configuration Release --no-restore
if errorlevel 1 pause
