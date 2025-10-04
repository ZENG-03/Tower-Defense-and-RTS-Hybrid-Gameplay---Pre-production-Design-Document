CI: 运行 Unity EditMode Tests 示例

下面是一个在 CI 中运行 Unity EditMode 测试（例如运行 `Assets/Editor/Tests/AddressablesHelperTests.cs`）的示例步骤，基于 Unity 命令行接口。

注意：请把 `<UNITY_PATH>` 和 `<PROJECT_PATH>` 替换为你 CI 环境中实际的 Unity 可执行路径与项目路径。

示例（Windows cmd.exe）

```bat
"<UNITY_PATH>" -batchmode -projectPath "<PROJECT_PATH>" -runTests -testPlatform editmode -testResults "%CD%\editmode-test-results.xml" -logFile "%CD%\unity-editmode-log.txt" -quit
```

说明：
- -batchmode：无交互模式运行 Unity
- -runTests：执行 Test Runner 的测试
- -testPlatform editmode：运行 EditMode 测试（在编辑器环境下）
- -testResults：将测试结果写为 JUnit 风格 XML 文件，供 CI 解析
- -logFile：指定 Unity 日志输出文件

运行说明与建议：
- 在运行前确保 CI 机器已安装所需 Unity 版本与所有必要的包（Addressables / TextMeshPro 如果测试或脚本依赖）。
- 如果需要运行 PlayMode 测试，请把 -testPlatform 参数改为 PlayMode 并确保 CI 能启动 Unity 的 PlayMode runner 配置（有时需要显式配置显卡/模拟器）。
- 推荐在运行测试前执行一次 `-quit` 前的 `-buildTarget` 或 `-returnlicense` 等命令以确保许可证和 build target 正确。

如果你需要，我可以把这个命令写成一个 CI 作业示例（GitHub Actions / Azure DevOps / GitLab CI），并为你的项目生成一个可拷贝的工作流文件。
