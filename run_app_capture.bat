@echo off
REM run_app_capture.bat — runs run_app.bat and captures all console output to run_app_capture_log.txt
chcp 65001 >nul
set LOG=%~dp0run_app_capture_log.txt
echo ==== CAPTURE START ==== > "%LOG%"
echo Timestamp: %date% %time% >> "%LOG%"
echo Current dir: %cd% >> "%LOG%"
echo. >> "%LOG%"
echo --- BEGIN run_app.bat OUTPUT --- >> "%LOG%"
call "%~dp0run_app.bat" >> "%LOG%" 2>>&1
echo --- END run_app.bat OUTPUT --- >> "%LOG%"
echo. >> "%LOG%"
echo --- run_app.bat finished with errorlevel %ERRORLEVEL% --- >> "%LOG%"
echo Timestamp end: %date% %time% >> "%LOG%"
echo ==== CAPTURE END ==== >> "%LOG%"
echo Capture complete. Open "%LOG%" to inspect output.
pause

