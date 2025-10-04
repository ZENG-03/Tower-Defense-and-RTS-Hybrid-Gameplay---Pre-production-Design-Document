@echo off
chcp 65001 >nul
echo ================================
echo Running Blue Domain app launcher (inline)
echo ================================
echo.

REM Check for Node.js
where node >nul 2>&1
if %ERRORLEVEL% NEQ 0 echo Node.js not found in PATH. & echo. & echo Please install Node.js (LTS) and then re-open cmd & pause & exit /b 1

REM Check for npm
where npm >nul 2>&1
if %ERRORLEVEL% NEQ 0 echo npm command not found. Ensure npm is on PATH or reinstall Node.js. & pause & exit /b 1

REM Proceed with install & start
cd /d "%~dp0app_374587417602" || (echo Failed to change directory to app_374587417602 & pause & exit /b 1)
echo Installing dependencies (this runs npm install in the app folder)...
npm install || (echo npm install failed. Please check your Node/npm installation and try again. & pause & exit /b 1)
echo Starting Expo (this will block until you close the Metro server)...
npx expo start || (echo Failed to start Expo CLI. Ensure expo is available via npx. & pause & exit /b 1)
echo.
echo Launcher finished. Press any key to close this window.
pause
