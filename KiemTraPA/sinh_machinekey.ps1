<#
.SYNOPSIS
  Sinh machineKey ngau nhien (HMACSHA256 + AES-256) va ghi vao Web.config cua KiemTraPA.

.DESCRIPTION
  C1 (ra soat 2026-12-23): Web.config trong ma nguon KHONG con khoa co dinh. Moi may chu
  production phai co khoa rieng, sinh tai cho bang script nay:
    - validationKey: 64 byte ngau nhien (RNG mat ma) -> 128 ky tu hex, validation="HMACSHA256"
    - decryptionKey: 32 byte ngau nhien -> 64 ky tu hex, decryption="AES"
  Script KHONG in khoa ra man hinh, KHONG ghi log. Truoc khi sua, sao luu Web.config sang
  <ten>.bak_yyyyMMdd_HHmmss (ban sao luu cung KHONG chua khoa moi).

  Chay tren BAN DA DEPLOY (vd C:\inetpub\KiemTraPA\Web.config), khong phai ban trong repo git.
  Neu chay vao ban trong repo: dung commit Web.config sau do (script canh bao).

  DEV: khong can chay - de nguyen <machineKey validation="HMACSHA256" decryption="AES" />
  thi ASP.NET tu sinh khoa rieng cua may (AutoGenerate,IsolateApps).

.PARAMETER WebConfig
  Duong dan Web.config can ghi khoa. Mac dinh: src\KiemTraPA.Web\Web.config canh script.

.PARAMETER Force
  Ghi de ca khi Web.config da co validationKey/decryptionKey cu (doi khoa -> moi nguoi
  dung dang dang nhap phai dang nhap lai).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\sinh_machinekey.ps1 -WebConfig "C:\inetpub\KiemTraPA\Web.config"
#>
[CmdletBinding()]
param(
    [string]$WebConfig = (Join-Path $PSScriptRoot "src\KiemTraPA.Web\Web.config"),
    [switch]$Force
)

$ErrorActionPreference = "Stop"

function New-HexKey([int]$soByte) {
    $bytes = New-Object byte[] $soByte
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return (($bytes | ForEach-Object { $_.ToString("X2") }) -join "")
}

if (-not (Test-Path -LiteralPath $WebConfig)) {
    Write-Error "Khong tim thay Web.config: $WebConfig"
    exit 1
}
$WebConfig = (Resolve-Path -LiteralPath $WebConfig).Path

[xml]$xml = Get-Content -LiteralPath $WebConfig -Raw -Encoding UTF8
$systemWeb = $xml.configuration.'system.web'
if ($null -eq $systemWeb) {
    Write-Error "Web.config khong co <system.web>."
    exit 1
}

$mk = $systemWeb.SelectSingleNode("machineKey")
if ($null -eq $mk) {
    $mk = $xml.CreateElement("machineKey")
    [void]$systemWeb.AppendChild($mk)
}

$daCoKhoa = $mk.HasAttribute("validationKey") -and -not ($mk.GetAttribute("validationKey") -like "AutoGenerate*")
if ($daCoKhoa -and -not $Force) {
    Write-Warning "Web.config da co validationKey rieng. Dung -Force neu muon doi khoa (nguoi dung se phai dang nhap lai)."
    exit 2
}

$saoLuu = "$WebConfig.bak_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
Copy-Item -LiteralPath $WebConfig -Destination $saoLuu

$mk.SetAttribute("validationKey", (New-HexKey 64))
$mk.SetAttribute("decryptionKey", (New-HexKey 32))
$mk.SetAttribute("validation", "HMACSHA256")
$mk.SetAttribute("decryption", "AES")

$settings = New-Object System.Xml.XmlWriterSettings
$settings.Indent = $true
$settings.Encoding = New-Object System.Text.UTF8Encoding($true)
$writer = [System.Xml.XmlWriter]::Create($WebConfig, $settings)
try { $xml.Save($writer) } finally { $writer.Dispose() }

Write-Host "Da ghi machineKey moi (HMACSHA256 / AES-256) vao: $WebConfig" -ForegroundColor Green
Write-Host "Ban sao luu truoc khi sua: $saoLuu" -ForegroundColor Gray
Write-Host "Khoa KHONG duoc in ra man hinh. Khong commit/gui file nay ra ngoai may chu." -ForegroundColor Yellow

# Canh bao neu Web.config nam trong repo git (de khong vo tinh commit khoa).
try {
    $thuMuc = Split-Path -Parent $WebConfig
    $gitTop = & git -C $thuMuc rev-parse --show-toplevel 2>$null
    if ($LASTEXITCODE -eq 0 -and $gitTop) {
        Write-Warning "Web.config nay nam trong repo git ($gitTop). KHONG commit thay doi nay; nen chay script tren ban da deploy."
    }
} catch { }
