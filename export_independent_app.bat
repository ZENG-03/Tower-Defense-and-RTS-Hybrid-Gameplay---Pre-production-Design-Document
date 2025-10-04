@echo off
REM Usage: export_independent_app.bat C:\path\to\dest\Folder
REM This will copy the app_374587417602 folder contents to the destination and remove workspace-specific files.

n
if "%~1"=="" (
  echo Please provide a destination path as the first argument.
  echo Example: export_independent_app.bat C:\Users\You\Desktop\BlueDomainApp
  exit /b 1
)
set SOURCE=%~dp0app_374587417602
set DEST=%~1
n
necho Exporting independent app from "%SOURCE%" to "%DEST%"...

nREM Create destination if not exists
if not exist "%DEST%" mkdir "%DEST%"

nREM Use robocopy to mirror files, exclude node_modules and certain folders
robocopy "%SOURCE%" "%DEST%" /MIR /XD "node_modules" ".git" ".vscode" ".expo" "Temp" "Logs" "Assets" "ProjectSettings" /XF "npm-debug.log" "yarn.lock" "package-lock.json" ".DS_Store"
set RC=%ERRORLEVEL%
if %RC% GEQ 8 (
  echo Robocopy reported error code %RC%. The copy may have failed.
  exit /b %RC%
)
echo Cleaning up unneeded files in destination...
if exist "%DEST%\\.git" rmdir /s /q "%DEST%\\.git"
if exist "%DEST%\\.vscode" rmdir /s /q "%DEST%\\.vscode"
if exist "%DEST%\\Temp" rmdir /s /q "%DEST%\\Temp"
if exist "%DEST%\\Logs" rmdir /s /q "%DEST%\\Logs"

necho Export complete. You can now open the folder "%DEST%" and run "npm install" then "npm start" to run the app.
pause

