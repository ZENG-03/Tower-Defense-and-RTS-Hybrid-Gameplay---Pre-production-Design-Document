开发者设置和常用命令（Windows cmd.exe）

本文件记录了运行本地 mock服务器、启动本地 DB/Redis 堆栈、渲染 ER 图以及将 UI 令牌导入 Unity 的快速命令。

1）启动 Python mock 服务器（无需 Docker）

在 repo 根目录打开 cmd.exe 并运行：

```cmd
python mock_server\server.py
```

- 服务器监听 http://0.0.0.0:8000
- 使用 `mock_server\test_smoke.py` 运行简单的烟雾测试：

```cmd
python mock_server\test_smoke.py
```

2）通过 Docker Compose 启动 Postgres + Redis

前提：已安装并运行 Docker Desktop。

从 repo 根目录运行：

```cmd
docker-compose -f docker\docker-compose.mock.yml up -d
```

- Postgres 可通过 5432 端口访问（用户=gameuser，密码=gamepass，数据库=gamedb）
- Redis 可通过 6379 端口访问
- 该 compose 文件现在包括一个 `mockserver` 服务（从 `docker/mockserver/Dockerfile` 构建的镜像），因此您也可以在 Docker 内部运行 mock 服务器。

要构建和运行 mockserver 容器（可选）：

```cmd
cd docker\mockserver
docker build -t guard-earth-mockserver:latest .
cd ..\..
docker-compose -f docker\docker-compose.mock.yml up -d
```

如果您更喜欢在 Docker 外部运行 mock 服务器，只需使用第 1 步中的 Python 命令。

3）将 Mermaid ER 图（`database_er.mmd`）渲染为 PNG

两种方法：

A）Docker（如果安装了 Docker，建议使用）：

```cmd
docker run --rm -v %cd%:/data minlag/mermaid-cli -i /data/database_er.mmd -o /data/database_er.png
```

B）Node/npm（如果安装了 Node）：

```cmd
npm install
npx mmdc -i database_er.mmd -o database_er.png
```

注意：我尝试在您的环境中使用 Docker 渲染，但那里没有可用的 `docker`（找不到命令）。根据您本地安装的内容使用上述两种方法之一。

4）将 `ui_tokens.json` 导入 Unity 作为 `UIStylesSO` 可脚本化对象

- 提供的 Unity 脚本： `Assets/Editor/ImportUITokens.cs` （菜单：工具 -> 导入 UI 令牌）
- Unity 编辑器中的步骤：
  1. 将 `ui_tokens.json` 放在项目根目录（已存在）
  2. 打开 Unity 编辑器并确保 `Assets/Scripts/UI/UIStylesSO.cs` 已编译
  3. 在菜单中：工具 -> 导入 UI 令牌 -> 运行导入程序
  4. 导入程序使用令牌值创建/更新 `Assets/Resources/UIStylesSO.asset`

5）渲染和验证流程（推荐的快速检查清单）
- 启动 mock 服务器： `python mock_server\server.py`
- 在另一个窗口中运行烟雾测试： `python mock_server\test_smoke.py`
- 启动 DB/Redis （如有需要）： `docker-compose -f docker\docker-compose.mock.yml up -d`
- 渲染 ER：使用上述 Docker 或 npm 命令
- 在 Unity 中：工具 -> 导入 UI 令牌；验证 `UIStylesSO` 资产值并在 UI 预制件中使用它

如果您愿意，我可以：
- 如果您启用 Docker / 允许我运行 Docker 命令（或确认 Node 可用），则在此处将 `database_er.mmd` 渲染为 `database_er.png` ，或
- 添加一个微小的 CI 作业（GitHub Actions）以在推送时自动渲染 Mermaid 图。
