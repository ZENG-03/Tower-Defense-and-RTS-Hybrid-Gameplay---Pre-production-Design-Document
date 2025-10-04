Addressables 远程部署与 CI 集成流程（详细步骤）

目标
- 在 CI 中自动构建 Addressables 资源包并将远程资源上传到 CDN/对象存储，客户端在启动时能拉取远程 catalog 实现热更新与资源下发。
- 支持版本化、回滚、校验与断点续传。

前提
- Unity 项目已集成 Addressables（Package Manager 安装并配置基础组）。
- 有一个远程存储位置（示例：AWS S3 + CloudFront、Azure Blob Storage + CDN、Google Cloud Storage + CDN 或自托管 HTTP）。
- CI 平台（推荐 GitHub Actions / Azure Pipelines / GitLab CI）有权限上传文件到远程存储（使用访问密钥或服务主体）。

流程概述（基于GameFramework优化）
1. **本地/CI构建**：构建Addressables内容生成catalog与bundles，采用GF的零冗余分析工具。
2. **关卡分包策略**：按关卡独立分包，支持按需下载，减少首包体积。
3. **版本管理**：版本命名（含版本号与时间戳），生成manifest与校验文件（checksums）。
4. **远程部署**：上传到远程存储，设置正确的缓存控制（Cache-Control）支持快速分发。
5. **依赖管理**：通过Manifest文件管理Bundle依赖关系，避免循环引用。
6. **客户端更新**：启动时请求远程manifest → 比对差异 → 下载所需bundles → 验证checksum → 加载。

Addressables 构建细节（Unity）
- 在 Editor 中：使用 AddressableAssetSettings.BuildPlayerContent() 进行构建。
- 为 CI/自动化：在 Editor 脚本中封装一个静默运行的构建函数（无交互），并通过 Unity 的命令行调用：
  unity -batchmode -nographics -quit -projectPath <path> -executeMethod BuildTool.BuildAddressables -logFile build_addressables.log
- 输出目录默认在 Library/compressed 或 AddressablesPlayerDataPath，建议在构建脚本中读取 AddressableAssetSettings.defaultProfile 和设置 Addressables.BuildPath/LoadPath 为 CI 的临时目录。

输出与版本策略（GF风格）
- **版本目录结构**：/addressables/<version>/...，version来自CI环境变量（BUILD_VERSION或GITHUB_RUN_NUMBER）。
- **关卡分包目录**：/addressables/<version>/levels/level_<id>/...，支持按关卡独立更新。
- **latest.json管理**：维护latest.json包含最新catalog URL与版本信息，支持版本回滚。
- **版本保留策略**：保留最近5个版本，超过阈值自动清理，配合GF的资源分析工具。
- **依赖关系图**：生成依赖关系图，确保更新时正确处理依赖关系。

上传与缓存控制
- 上传后为资源设置合理 Cache-Control：静态资源可长缓存（max-age=31536000, immutable），catalog 文件采用短缓存（如 max-age=60）或 no-cache 并配合版本化 URL。
- 若用 CDN（CloudFront/Akamai）：在上传后使 CDN 预热或通过 invalidation 策略管理缓存。

校验与签名
- 在构建时生成校验文件 checksums.json，保存每个 bundle 的 checksum (MD5/SHA256) 与大小。
- 客户端在下载后做 checksum 验证，失败时重试或回滚。

断点续传与重试策略
- 使用 HTTP Range 或分块上传工具（对大文件）支持断点续传；客户端下载时采用分块校验与重试逻辑。
- 对常规小 bundle，采用 N 次重试与指数退避策略。

安全与权限
- 上传凭证只在 CI 中使用，不应写入仓库。使用 CI secret 管理（GitHub Secrets / Azure Key Vault）。
- 公开资源可设置为 public-read；如果需要授权访问，采用带签名的短期 URL（presigned URL）。

CI 集成示例（GitHub Actions 流程概要）
- 触发器：push 到 main 或 tag，或手动 workflow_dispatch。
- 步骤：
  1) Checkout
  2) Setup Unity（使用社区 action 或自托管 runner，安装对应 Unity LTS 版本）
  3) Restore packages（如果需要）
  4) Run Unity headless 构建 Addressables（调用封装好的 Editor 脚本）
  5) 收集构建产物（catalog.json、bundles）
  6) 生成版本号与 checksums.json
  7) 上传到 S3/Blob（使用 AWS CLI / AZ CLI / gsutil），设置合适 headers
  8) 如果需要，执行 CDN invalidation 或更新 latest.json
  9) 可选：触发玩家客户端的远程 manifest 更新通知（如推送或在控制台更新状态）

GitHub Actions 上传示例（伪步骤，实际 YAML 放 CI 文件中）
- 使用 AWS：aws s3 sync <local_build_dir> s3://bucket/addressables/<version>/ --acl public-read --cache-control "max-age=31536000,immutable"
- 上传 catalog.json 到 s3://bucket/addressables/<version>/catalog.json 并设置短缓存或 no-cache
- 若使用 CloudFront：aws cloudfront create-invalidation --distribution-id <id> --paths /addressables/latest/*

客户端配置注意（GF集成版）
- **RemoteLoadPath配置**：在Profile中设置为https://cdn.example.com/addressables/{BuildVersion}
- **启动流程优化**：采用GF流程系统，在CheckUpdate阶段请求远程latest.json，决定是否下载更新。
- **关卡按需加载**：进入关卡前检查关卡资源是否已下载，未下载则触发关卡资源下载流程。
- **回滚策略**：若新版本下载失败或加载异常，客户端可继续使用本地内置catalog（fallback）并上报错误日志。
- **对象池集成**：配合GF对象池系统，优化资源加载和卸载性能。

测试流程
- 本地模拟远端：在开发机器启动一个简单的 HTTP server（如 python -m http.server）并把 Addressables 输出目录作为根，测试客户端远程加载逻辑。
- 在 CI 中做集成测试：构建 Addressables -> 上传到测试 bucket -> 运行自动化 PlayMode Tests 或集成测试的 Headless 客户端去拉取并加载资源。

自动清理与保留策略
- 在上传阶段，保留最近 5 个版本，过期版本交由流水线删除或归档到冷存储。
- 上传后生成版本清单（versions.json）以供客户端/运维查询历史版本。

常见问题与排查要点
- 客户端未能加载远程 catalog：检查 URL 是否可达、CORS 是否允许（若跨域）、catalog 文件是否完整。
- checksum 不匹配：确认上传过程未被二次压缩或损坏，使用二进制安全上传命令。
- CDN 缓存旧资源：使用版本化 URL 或强制 invalidation。
- 权限问题：确保 CI 使用的密钥有上传权限且目标 bucket 权限配置正确。

交付物（本文为流程手册）
- CI 配置样例（GitHub Actions YAML）
- Unity Editor 构建脚本（已生成 BuildTool.cs，可扩展以支持 Addressables path 参数化）
- 上传脚本（bash/PowerShell 示例，使用 AWS CLI/AZ CLI/gsutil）
- 版本与回滚管理说明

建议的下一步（实施）
1) 在本地实现并测试 Headless Addressables 构建脚本（BuildTool.BuildAddressables 已提供入口）。
2) 准备一个测试 bucket 并在本地用 python http server 模拟远端，验证客户端加载与回滚逻辑。
3) 在 GitHub Actions 中搭建最简化流程：构建 Addressables -> 上传到测试 bucket -> 触发自动化测试拉取资源。
4) 根据内测反馈调整缓存策略与版本保留策略。

—— 结束 ——
