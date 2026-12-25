@echo off
rem Sestavi KamiPlayer.exe prekladacem, ktery je soucasti Windows.
setlocal
cd /d "%~dp0"
set "NET=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%NET%\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:KamiPlayer.exe ^
 /win32icon:src\ikona.ico /win32manifest:src\app.manifest /resource:src\window.xaml,window.xaml ^
 /r:"%NET%\WPF\PresentationFramework.dll" /r:"%NET%\WPF\PresentationCore.dll" /r:"%NET%\WPF\WindowsBase.dll" /r:System.Xaml.dll ^
 src\*.cs
if errorlevel 1 (
  echo Sestaveni se nezdarilo.
  exit /b 1
)
if not exist libmpv-2.dll echo Jeste chybi jadro: spustte stahnout-jadro.bat
echo Hotovo: KamiPlayer.exe
