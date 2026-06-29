@echo off
setlocal

echo ========================================
echo NixTestTrace - Build and Setup Script
echo ========================================

:: Set paths
set PROJECT_DIR=%~dp0
set PROJECT_FILE=NixTestTrace\NixTestTrace.csproj
set ISS_FILE=NixTestTraceSetup.iss
set ISCC_PATH="C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
set PUBLISH_DIR=%PROJECT_DIR%publish

:: 1. Clean and Publish Release
echo [1/2] Publishing project in Release mode...
if exist "%PUBLISH_DIR%" rmdir /s /q "%PUBLISH_DIR%"
dotnet publish "%PROJECT_DIR%%PROJECT_FILE%" -c Release -o "%PUBLISH_DIR%"
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo ERROR: Publish failed. Please check the errors above.
    pause
    exit /b %ERRORLEVEL%
)

:: 2. Compile Installer
echo.
echo [2/2] Compiling Inno Setup installer...
if not exist %ISCC_PATH% (
    echo.
    echo ERROR: Inno Setup Compiler not found at %ISCC_PATH%
    echo Please install Inno Setup 6 or update the path in this script.
    pause
    exit /b 1
)

%ISCC_PATH% "%PROJECT_DIR%%ISS_FILE%"
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo ERROR: Installer compilation failed.
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo ========================================
echo SUCCESS! 
echo Installer created in: %PROJECT_DIR%Output\
echo ========================================
pause
