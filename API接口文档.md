# API 接口文档（概要）

> 本文档为概要型接口文档，建议配套 OpenAPI / Swagger 详细描述并纳入仓库。

## 约定
- 协议：HTTPS + JSON
- 认证：Bearer Token（OAuth2/JWT）
- 时间格式：ISO 8601

## 常用接口列表
1. /auth/login [POST]
   - 输入：{\"username\": string, \"password\": string}
   - 输出：{\"token\": string, \"userId\": string, \"profile\": {...}}
2. /auth/refresh [POST]
   - 刷新 token
3. /user/profile [GET]
   - 获取用户基本信息
4. /save/state [POST]
   - 上报游戏存档
5. /achievement/list [GET]
   - 获取成就列表与进度
6. /achievement/claim [POST]
   - 领取成就奖励
7. /leaderboard [GET]
   - 查询排行榜
8. /matchmaking/start [POST]
   - 发起 PVP 匹配
9. /matchmaking/status [GET]
   - 查询匹配状态

## 错误约定
- HTTP 状态码：200(成功), 400(请求错误), 401(未认证), 403(无权限), 500(服务错误)
- 错误体格式：{ code: string, message: string, detail?: object }

## 版本与兼容
- 所有接口在路径或 Header 中包含版本号（如：/v1/..., 或 Accept-Version）
- 不兼容变更需增加 MAJOR 版本

## 示例：成就领取
- POST /v1/achievement/claim
  - body: { achievementId: "achv_001" }
  - response: { success: true, rewards: [{ type: "gold", amount: 100 }] }

---

文档版本：V1.0
最后更新：2025-09
负责人：后端团队

