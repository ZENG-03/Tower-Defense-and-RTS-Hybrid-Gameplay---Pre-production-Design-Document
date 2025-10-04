蓝域纪元 (blue-domain) Mock Server - 快速开始

该 Mock Server 提供轻量级端点，以测试前端原型使用的世界/远征 POI 流程。

前提条件（在您的机器上）:
- 安装 Node.js (>=14) 和 npm

安装并运行（Windows cmd.exe）:

```cmd
cd "C:\Users\12632\塔防与RTS融合玩法前期设计文档（未开发）\app_374587417602\mock_server"
npm install
npm start
```

服务器默认监听 http://localhost:4000 。

快速 API 检查（Windows cmd）:

```cmd
curl http://localhost:4000/worlds/demo/regions
curl http://localhost:4000/regions/r1/nodes/n1
curl -X POST -H "Content-Type: application/json" -d "{\"nodeId\":\"n1\",\"durationSeconds\":30}" http://localhost:4000/expeditions
```

注意事项:
- Mock Server 从 `../data/world_example_descriptor.json` 读取世界数据。
- 远征数据存储在内存中；重启服务器会清除这些数据。
- 可将此服务器用于前端集成测试。生产环境中，您需要用实现了 `openapi.yaml` 中 OpenAPI 合同的真实后端替换此服务器。
