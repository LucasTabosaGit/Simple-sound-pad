@echo off
setlocal enabledelayedexpansion
title Simple Soundpad
cd /d "%~dp0"

echo ==================================================
echo    SIMPLE SOUNDPAD
echo    Preparando tudo para voce... aguarde.
echo ==================================================
echo.

REM ---- 1) Verifica se o .NET 8 SDK esta instalado ----
where dotnet >nul 2>nul
if errorlevel 1 goto INSTALAR_DOTNET

dotnet --list-sdks 2>nul | findstr /b "8." >nul
if errorlevel 1 goto INSTALAR_DOTNET
goto RODAR


:INSTALAR_DOTNET
echo O componente necessario (.NET 8) nao foi encontrado.
echo Vou tentar instalar automaticamente. Isso acontece so uma vez.
echo.
where winget >nul 2>nul
if errorlevel 1 goto FALHA_DOTNET

winget install --id Microsoft.DotNet.SDK.8 -e --accept-source-agreements --accept-package-agreements
if errorlevel 1 goto FALHA_DOTNET

echo.
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Instalacao concluida!
  echo Agora FECHE esta janela e clique de novo no Executar-Soundpad.bat
  echo.
  pause
  exit /b
)
goto RODAR


:FALHA_DOTNET
echo.
echo Nao consegui instalar automaticamente.
echo Baixe e instale o ".NET 8 SDK" (botao Windows x64) aqui:
echo    https://dotnet.microsoft.com/download/dotnet/8.0
echo Depois clique neste arquivo de novo.
echo.
start "" "https://dotnet.microsoft.com/download/dotnet/8.0"
pause
exit /b


:RODAR
echo Abrindo o Simple Soundpad...
echo (Na primeira vez demora um pouco porque ele monta o programa. Aguarde.)
echo.
dotnet run -c Release
if errorlevel 1 (
  echo.
  echo Ocorreu um erro ao abrir. Tire um print desta janela para pedir ajuda.
  echo.
  pause
)
exit /b
