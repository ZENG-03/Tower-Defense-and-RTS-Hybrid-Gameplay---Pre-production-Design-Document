@echo off
REM Debug launcher: records invocation details, environment, and then runs the real run_app.bat (keeps window open)
set LOGFILE=%~dp0run_app_debug_log.txt
echo ==== RUN APP DEBUG LOG ==== > "%LOGFILE%"
echo Timestamp: %date% %time% >> "%LOGFILE%"
echo Script path: %~f0 >> "%LOGFILE%"
echo Called with arguments: %* >> "%LOGFILE%"
echo Current directory: %cd% >> "%LOGFILE%"
echo PATH=%PATH% >> "%LOGFILE%"
echo ----- Environment: ----- >> "%LOGFILE%"
set >> "%LOGFILE%"
echo ----- run_app.bat contents: ----- >> "%LOGFILE%"
type "%~dp0run_app.bat" >> "%LOGFILE%" 2>>&1 || echo (failed to read run_app.bat) >> "%LOGFILE%"
echo ----- End of dump ----- >> "%LOGFILE%"
echo Debug log written to "%LOGFILE%".
echo. & echo Now launching run_app.bat in the same window... & echo.
call "%~dp0run_app.bat" %*
echo. & echo run_app.bat returned with errorlevel %ERRORLEVEL% >> "%LOGFILE%"
echo ----- Final environment snapshot ----- >> "%LOGFILE%"
set >> "%LOGFILE%"
echo Debug complete. Press any key to exit.
pause >nul

