@echo off
REM run_PlayMode_tests.bat
REM 示例：在 Windows CI 环境中运行 Unity PlayMode Tests（替换 UNITY_PATH 与 PROJECT_PATH）

SET UNITY_PATH="C:\Program Files\Unity\Hub\Editor\<VERSION>\Editor\Unity.exe"
SET PROJECT_PATH="C:\Path\To\Your\Project"
SET RESULTS_PATH="%PROJECT_PATH%\TestResults"

REM 创建结果目录
if not exist %RESULTS_PATH% mkdir %RESULTS_PATH%

REM 先调用编辑器方法清理 reservations 文件（无需进入 PlayMode）
%UNITY_PATH% -projectPath %PROJECT_PATH% -executeMethod ClearReservations.Clear -batchmode -nographics -quit -logFile "%RESULTS_PATH%\clear_reservations.log"
IF %ERRORLEVEL% NEQ 0 (
    echo ClearReservations execution returned %ERRORLEVEL% (this may be non-fatal).
)

REM 运行 Unity Test Runner（PlayMode）
%UNITY_PATH% -projectPath %PROJECT_PATH% -runTests -testPlatform PlayMode -testResults "%RESULTS_PATH%\PlayMode-results.xml" -batchmode -nographics -logFile "%RESULTS_PATH%\unity.log" -quit

IF %ERRORLEVEL% NEQ 0 (
    echo Unity tests failed with exit code %ERRORLEVEL%.
    exit /b %ERRORLEVEL%
)

echo PlayMode tests finished. Results: %RESULTS_PATH%\PlayMode-results.xml
pause
