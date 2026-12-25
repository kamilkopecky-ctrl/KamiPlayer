# Stahne nejnovejsi libmpv-2.dll pro Windows x64 a ulozi ji vedle KamiPlayer.exe.
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$root = Split-Path $PSScriptRoot -Parent
$rel = Invoke-RestMethod 'https://api.github.com/repos/shinchiro/mpv-winbuild-cmake/releases/latest' -Headers @{ 'User-Agent' = 'KamiPlayer' }
$asset = $rel.assets | Where-Object { $_.name -match '^mpv-dev-x86_64-\d+-git-.*\.7z$' } | Select-Object -First 1
if (-not $asset) { throw 'Ve vydani nebyl nalezen balik mpv-dev-x86_64.' }
$tmp = Join-Path $env:TEMP ('kamiplayer-jadro-' + [guid]::NewGuid())
New-Item -ItemType Directory $tmp | Out-Null
try {
  Write-Host "Stahuji $($asset.name) ($([math]::Round($asset.size / 1MB)) MB)..."
  $arch = Join-Path $tmp 'mpv.7z'
  Invoke-WebRequest $asset.browser_download_url -OutFile $arch -UseBasicParsing
  & "$env:WINDIR\System32\tar.exe" -xf $arch -C $tmp libmpv-2.dll
  if ($LASTEXITCODE -ne 0) { throw 'Archiv se nepodarilo rozbalit.' }
  Copy-Item (Join-Path $tmp 'libmpv-2.dll') (Join-Path $root 'libmpv-2.dll') -Force
  Write-Host "Hotovo: libmpv-2.dll (vydani $($rel.tag_name))"
} finally { Remove-Item $tmp -Recurse -Force }
