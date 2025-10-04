用于本地API开发的模拟服务器

运行（需要Python 3.x）：

```bash
python mock_server/server.py
```

可用的端点：
- POST /auth/login { username, password }
- POST /auth/refresh
- GET /user/profile (需要授权：Bearer <token>)
- POST /save/state (需要授权)
- GET /achievement/list (需要授权)
- POST /achievement/claim (需要授权)
- GET /leaderboard?mode=...
- POST /matchmaking/start (需要授权)
- GET /matchmaking/status?matchId=...

该服务器不具有持久性，并返回确定性的模拟响应，方便前端集成和测试。

附录：持久化探险服务
- 对于长期测试，可以使用位于 `backend/expeditions_service.py` 的小型基于Flask的探险服务。
- 运行： `python backend\expeditions_service.py` （监听端口5001）
- 示例：POST /expeditions 创建一个持久化的探险
