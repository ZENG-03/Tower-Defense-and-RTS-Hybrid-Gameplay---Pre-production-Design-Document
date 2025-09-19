CI 使用说明与部署指南（简短）

概览
- 本仓库包含两套 GitHub Actions：
  - build_addressables_upload.yml：仅构建 Addressables 并上传到 S3（适合热更资源发布）。
  - build_full_and_upload.yml：构建 Addressables、Android AAB 与 Windows 可执行并上传到 S3（适合正式构建）。

必备 Secrets（在 GitHub 仓库 Settings -> Secrets 中设置）
- AWS_ACCESS_KEY_ID
- AWS_SECRET_ACCESS_KEY
- S3_BUCKET（例如：my-bucket）
- AWS_REGION（例如：us-east-1）
- 可选：CLOUDFRONT_DISTRIBUTION_ID（若使用 CloudFront）
- 可选：UNITY_LICENSE（若在 CI 激活 Unity 许可证）

如何触发
- 手动：在 GitHub Actions 页面使用 workflow_dispatch 手动触发。
- 自动：push 到 main 分支或打 tag（v*）会触发对应 workflow（见各 yaml 文件触发规则）。

本地上传（测试）
- 先在 Unity Editor 中运行 BuildTool.BuildAddressables，确保输出目录（默认 AddressablesData 或脚本指定目录）存在。
- 运行脚本（bash）:
  ./scripts/upload_s3.sh <local_build_dir> <s3_bucket> <s3_prefix> <version> [cloudfront_id]
- 或 PowerShell（Windows）:
  .\scripts\upload_s3.ps1 -LocalDir "AddressablesData" -Bucket "my-bucket" -Prefix "addressables" -Version "20250911" -CloudFrontId "DISTR_ID"

CI 常见问题与解决
- Unity 版本不匹配：在 .github/workflows 中调整 UNITY_VERSION 为项目使用的 LTS 版本。
- License 激活：使用自托管 runner 或在 CI 中按 Unity 指南激活临时许可。
- Addressables 输出目录不一致：确认 BuildTool.BuildAddressables 输出路径与 upload 脚本使用的目录一致（默认 AddressablesData）。
- 上传失败或权限错误：检查 AWS 凭证权限（s3:PutObject, s3:PutObjectAcl, s3:DeleteObject）。

并行与缓存策略（建议）
- CI 可并行执行不同 runner（Linux/Windows）以并行构建。已在 workflow 中启用 matrix，使用 actions/cache 缓存 Library/PackageCache 减少依赖恢复时间。
- 对大型项目，建议在自托管 Windows runner 上构建以避免许可与工具安装问题。

版本与回滚策略
- 构建资源会上传到 s3://<bucket>/<prefix>/<version>/，同时写入 latest.json 指向最新版本。
- 回滚：将客户端指向历史版本或在 S3 上将 latest.json 指向先前版本。

埋点与分析注意
- 要启用 Firebase 或 Unity Analytics，需在 Player Settings 中添加对应的 SDK 并在 Scripting Define Symbols 中加入 FIREBASE_ENABLED 或 UNITY_ANALYTICS_ENABLED。
- 若要使用更稳健的 JSON 序列化，按文件中说明导入 Newtonsoft.Json，并在 Scripting Define Symbols 中加入 NEWTONSOFT_JSON（目前代码已默认使用 Newtonsoft）。

生成 Credits（自动化）
- 填写或收集资源清单 CSV（字段：name,author,license,source,notes），放入 scripts/ 目录。
- 运行：python scripts/generate_credits.py --input scripts/resources_example.csv --template Credits_Template.md --output Credits.md

后续建议
- 在 CI 中添加自动化 PlayMode Tests 或集成测试，验证远程 Addressables 的加载能力（headless 客户端拉取最新 catalog）。
- 把 S3 上传权限最小化为 CI 使用的 IAM 角色，限制对其它资源的访问。

—— 结束 ——

