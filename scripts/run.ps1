param(
    [ValidateSet("build","web","desktop","smtp","all")]
    [string]$Action = "build"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

function Start-Web {
    Write-Host "Starting web app on http://127.0.0.1:5032 ..." -ForegroundColor Cyan
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root'; dotnet run --project src/HotelReservation.Web/HotelReservation.Web.csproj --urls http://127.0.0.1:5032"
}

function Start-Smtp {
    New-Item -ItemType Directory -Force -Path (Join-Path $root 'logs\emails') | Out-Null
    Write-Host "Starting local SMTP capture on 127.0.0.1:2525 ..." -ForegroundColor Cyan
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root'; dotnet run --project tools/HotelReservation.SmtpDevServer/HotelReservation.SmtpDevServer.csproj -- logs/emails 2525"
}

function Start-Desktop {
    Write-Host "Starting desktop back-office ..." -ForegroundColor Cyan
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$root'; dotnet run --project src/HotelReservation.Desktop/HotelReservation.Desktop.csproj"
}

switch ($Action) {
    "build"   { dotnet build (Join-Path $root "HotelReservation.slnx") }
    "web"     { Start-Web }
    "desktop" { Start-Desktop }
    "smtp"    { Start-Smtp }
    "all"     { Start-Smtp; Start-Web; Start-Desktop }
}
