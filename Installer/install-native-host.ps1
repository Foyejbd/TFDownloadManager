param(
  [Parameter(Mandatory=$true)][string]$InstallDir,
  [Parameter(Mandatory=$true)][string]$ChromiumExtensionId,
  [string]$FirefoxExtensionId = "tfdm-integration@tfunlocker.com"
)
$ErrorActionPreference = 'Stop'
$exe = Join-Path $InstallDir 'TFDownloadManager.NativeHost.exe'
if (!(Test-Path $exe)) { throw "Native host not found: $exe. Publish NativeHost first." }
$manifest = Join-Path $InstallDir 'com.tfunlocker.tfdownloadmanager.json'
@{
  name = 'com.tfunlocker.tfdownloadmanager'
  description = 'TF Download Manager native messaging bridge'
  path = $exe
  type = 'stdio'
  allowed_origins = $(if ($ChromiumExtensionId) { @("chrome-extension://$ChromiumExtensionId/") } else { @() })
  allowed_extensions = @($FirefoxExtensionId)
} | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 $manifest
$chromeKey = 'HKCU:\Software\Google\Chrome\NativeMessagingHosts\com.tfunlocker.tfdownloadmanager'
$edgeKey = 'HKCU:\Software\Microsoft\Edge\NativeMessagingHosts\com.tfunlocker.tfdownloadmanager'
$braveKey = 'HKCU:\Software\BraveSoftware\Brave-Browser\NativeMessagingHosts\com.tfunlocker.tfdownloadmanager'
$operaKey = 'HKCU:\Software\Opera Software\NativeMessagingHosts\com.tfunlocker.tfdownloadmanager'
foreach ($key in @($chromeKey,$edgeKey,$braveKey,$operaKey)) { New-Item -Path $key -Force | Out-Null; Set-Item -Path $key -Value $manifest }
$firefoxKey = 'HKCU:\Software\Mozilla\NativeMessagingHosts\com.tfunlocker.tfdownloadmanager'
New-Item -Path $firefoxKey -Force | Out-Null; Set-Item -Path $firefoxKey -Value $manifest
Write-Host 'Native host registry entries installed. Install the matching browser extension and restart the browser.' -ForegroundColor Cyan