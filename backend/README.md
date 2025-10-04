
# 后端探险服务（Backend Expeditions Service）总结
1. **技术栈**：基于Flask框架开发，使用SQLite数据库
2. **本地运行步骤**：在命令行执行以下命令
   ```cmd
   cd backend
   python expeditions_service.py
   ```
3. **冒烟测试方法**：在命令行执行以下命令运行提供的冒烟脚本
   ```cmd
   python backend\test_smoke.py
   ```
4. **接口（Endpoints）**：
   - POST /expeditions：请求体需包含{ userId, nodeId, durationSeconds }参数
   - GET /expeditions：获取所有探险记录
   - GET /expeditions/<id>：通过ID获取单个探险记录