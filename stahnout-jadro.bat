@echo off
rem Stahne jadro prehravace (libmpv-2.dll) z buildu shinchiro/mpv-winbuild-cmake na GitHubu.
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\stahnout-jadro.ps1"
pause
