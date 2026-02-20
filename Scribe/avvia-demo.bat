@echo off
title Scribe Demo - Avvio

echo.
echo  ==========================================
echo   SCRIBE AI Agent - Demo Avvio
echo  ==========================================
echo.

:: Verifica .NET 8
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo [ERRORE] .NET 8 SDK non trovato.
    echo Scaricalo da: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

:: Installa browser Playwright (solo la prima volta)
echo [1/3] Verifica browser Playwright...
dotnet tool install --global Microsoft.Playwright.CLI >nul 2>&1
cd Scribe.Server
dotnet build -c Release -o .playwright-build >nul 2>&1
dotnet .playwright-build\Scribe.Server.dll install chromium >nul 2>&1
cd ..
echo       Browser OK.

:: Avvio GestERP Demo in background
echo [2/3] Avvio GestERP Demo su http://localhost:5050 ...
start "GestERP Demo" cmd /k "cd Scribe.DemoErp && dotnet run --urls http://localhost:5050"
timeout /t 3 /nobreak >nul

:: Avvio Scribe Server + Client in background
echo [3/3] Avvio Scribe Control App su http://localhost:5001 ...
start "Scribe Control" cmd /k "cd Scribe.Server && dotnet run"
timeout /t 4 /nobreak >nul

:: Apri browser
echo.
echo  ==========================================
echo   Aprendo il browser...
echo  ==========================================
start http://localhost:5001

echo.
echo  Tutto avviato! Premi un tasto per chiudere questa finestra.
echo  (le finestre GestERP e Scribe restano attive)
echo.
pause
