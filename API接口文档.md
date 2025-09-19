# 《守护阵地》API接口文档

## 一、API概述

### 1.1 基础信息
- **API版本**: v1.0
- **基础URL**: `https://api.guardtower.com/v1`
- **协议**: HTTPS
- **数据格式**: JSON
- **字符编码**: UTF-8

### 1.2 认证方式
```http
Authorization: Bearer <access_token>
```

### 1.3 通用响应格式
```json
{
  "success": true,
  "code": 200,
  "message": "操作成功",
  "data": {},
  "timestamp": "2024-01-01T00:00:00Z",
  "requestId": "uuid-string"
}
```

### 1.4 错误码说明
| 错误码 | HTTP状态码 | 说明 |
|--------|------------|------|
| 200 | 200 | 成功 |
| 400 | 400 | 请求参数错误 |
| 401 | 401 | 未授权 |
| 403 | 403 | 禁止访问 |
| 404 | 404 | 资源不存在 |
| 429 | 429 | 请求过于频繁 |
| 500 | 500 | 服务器内部错误 |

## 二、用户认证API

### 2.1 用户注册
```http
POST /auth/register
```

**请求参数**:
```json
{
  "username": "string",
  "password": "string",
  "email": "string",
  "deviceId": "string"
}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "message": "注册成功",
  "data": {
    "userId": "uuid-string",
    "accessToken": "jwt-token",
    "refreshToken": "refresh-token",
    "expiresIn": 3600
  }
}
```

### 2.2 用户登录
```http
POST /auth/login
```

**请求参数**:
```json
{
  "username": "string",
  "password": "string",
  "deviceId": "string"
}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "message": "登录成功",
  "data": {
    "userId": "uuid-string",
    "username": "string",
    "accessToken": "jwt-token",
    "refreshToken": "refresh-token",
    "expiresIn": 3600,
    "userProfile": {
      "level": 1,
      "experience": 0,
      "avatar": "string"
    }
  }
}
```

### 2.3 刷新Token
```http
POST /auth/refresh
```

**请求参数**:
```json
{
  "refreshToken": "string"
}
```

### 2.4 用户登出
```http
POST /auth/logout
```

**请求头**:
```http
Authorization: Bearer <access_token>
```

## 三、用户管理API

### 3.1 获取用户信息
```http
GET /users/profile
```

**请求头**:
```http
Authorization: Bearer <access_token>
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "userId": "uuid-string",
    "username": "string",
    "email": "string",
    "level": 1,
    "experience": 0,
    "avatar": "string",
    "createdAt": "2024-01-01T00:00:00Z",
    "lastLoginAt": "2024-01-01T00:00:00Z",
    "settings": {
      "language": "zh-CN",
      "soundEnabled": true,
      "musicEnabled": true,
      "quality": "high"
    }
  }
}
```

### 3.2 更新用户信息
```http
PUT /users/profile
```

**请求参数**:
```json
{
  "username": "string",
  "avatar": "string",
  "settings": {
    "language": "zh-CN",
    "soundEnabled": true,
    "musicEnabled": true,
    "quality": "high"
  }
}
```

### 3.3 获取用户统计数据
```http
GET /users/stats
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "battleStats": {
      "totalBattles": 100,
      "wins": 65,
      "losses": 35,
      "winRate": 0.65,
      "averageScore": 8500
    },
    "achievements": {
      "total": 50,
      "unlocked": 25,
      "progress": 0.5
    },
    "playTime": {
      "total": 3600,
      "today": 120,
      "thisWeek": 800
    }
  }
}
```

## 四、游戏核心API

### 4.1 获取游戏配置
```http
GET /game/config
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "version": "1.0.0",
    "economy": {
      "goldPerMinute": 10,
      "techPointPerKill": 5,
      "towerCosts": {
        "basic": 100,
        "advanced": 250,
        "elite": 500
      }
    },
    "battle": {
      "maxBattleTime": 600,
      "aiDifficultyLevels": [1, 2, 3, 4, 5],
      "allowedModes": ["defense", "offense"]
    },
    "ai": {
      "maxAgents": 50,
      "updateInterval": 0.1,
      "pheromoneDecayRate": 0.95
    }
  }
}
```

### 4.2 开始战斗
```http
POST /game/battle/start
```

**请求参数**:
```json
{
  "mode": "defense|offense",
  "levelId": 1,
  "difficulty": 2,
  "selectedSkills": ["skill1", "skill2"],
  "selectedHero": "hero1"
}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "battleId": "uuid-string",
    "battleState": {
      "mode": "defense",
      "levelId": 1,
      "difficulty": 2,
      "startTime": "2024-01-01T00:00:00Z",
      "maxDuration": 600,
      "playerState": {
        "health": 100,
        "gold": 500,
        "techPoints": 100
      },
      "enemyState": {
        "totalEnemies": 50,
        "killedEnemies": 0,
        "escapedEnemies": 0
      }
    }
  }
}
```

### 4.3 提交战斗操作
```http
POST /game/battle/{battleId}/action
```

**请求参数**:
```json
{
  "actionType": "build_tower|use_skill|spawn_soldier",
  "position": {
    "x": 10.5,
    "y": 0,
    "z": 15.2
  },
  "parameters": {
    "towerType": "basic",
    "skillId": "skill1",
    "soldierType": "warrior"
  },
  "timestamp": "2024-01-01T00:00:00Z"
}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "actionId": "uuid-string",
    "result": {
      "success": true,
      "cost": {
        "gold": 100,
        "techPoints": 0
      },
      "newState": {
        "playerState": {
          "health": 100,
          "gold": 400,
          "techPoints": 100
        }
      }
    }
  }
}
```

### 4.4 获取战斗状态
```http
GET /game/battle/{battleId}/state
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "battleId": "uuid-string",
    "battleState": {
      "mode": "defense",
      "currentTime": 120,
      "isCompleted": false,
      "playerState": {
        "health": 85,
        "gold": 750,
        "techPoints": 150
      },
      "enemyState": {
        "totalEnemies": 50,
        "killedEnemies": 25,
        "escapedEnemies": 2,
        "currentWave": 3,
        "activeEnemies": [
          {
            "id": "enemy1",
            "type": "basic",
            "position": {"x": 10, "y": 0, "z": 5},
            "health": 80,
            "maxHealth": 100
          }
        ]
      },
      "towers": [
        {
          "id": "tower1",
          "type": "basic",
          "position": {"x": 15, "y": 0, "z": 10},
          "level": 1,
          "target": "enemy1"
        }
      ],
      "soldiers": [
        {
          "id": "soldier1",
          "type": "warrior",
          "position": {"x": 12, "y": 0, "z": 8},
          "health": 90,
          "target": "enemy1"
        }
      ]
    }
  }
}
```

### 4.5 结束战斗
```http
POST /game/battle/{battleId}/end
```

**请求参数**:
```json
{
  "reason": "victory|defeat|timeout|quit",
  "finalScore": 8500,
  "battleLog": [
    {
      "timestamp": "2024-01-01T00:00:00Z",
      "event": "tower_built",
      "data": {}
    }
  ]
}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "battleResult": {
      "battleId": "uuid-string",
      "result": "victory",
      "score": 8500,
      "duration": 300,
      "rewards": {
        "experience": 100,
        "gold": 200,
        "techPoints": 50,
        "items": [
          {
            "id": "item1",
            "type": "skill",
            "quantity": 1
          }
        ]
      },
      "statistics": {
        "towersBuilt": 15,
        "enemiesKilled": 45,
        "skillsUsed": 8,
        "damageDealt": 12500
      }
    }
  }
}
```

## 五、AI系统API

### 5.1 获取AI决策
```http
POST /ai/decide
```

**请求参数**:
```json
{
  "battleId": "uuid-string",
  "aiState": {
    "agents": [
      {
        "id": "agent1",
        "type": "scout|worker|warrior",
        "position": {"x": 10, "y": 0, "z": 5},
        "health": 100,
        "state": "exploring|attacking|defending"
      }
    ],
    "pheromones": [
      {
        "type": "exploration|path|resource|threat",
        "position": {"x": 12, "y": 0, "z": 8},
        "strength": 0.8,
        "createdAt": "2024-01-01T00:00:00Z"
      }
    ],
    "environment": {
      "obstacles": [],
      "resources": [],
      "threats": []
    }
  }
}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "decisions": [
      {
        "agentId": "agent1",
        "action": "move|attack|explore|defend",
        "target": {"x": 15, "y": 0, "z": 10},
        "confidence": 0.85,
        "reasoning": "target identified as high priority"
      }
    ],
    "groupDecisions": {
      "primaryObjective": "attack_base",
      "coordination": {
        "scouts": "explore_north",
        "workers": "gather_resources",
        "warriors": "attack_towers"
      }
    }
  }
}
```

### 5.2 更新信息素
```http
POST /ai/pheromones
```

**请求参数**:
```json
{
  "battleId": "uuid-string",
  "pheromones": [
    {
      "type": "exploration|path|resource|threat|target",
      "position": {"x": 10, "y": 0, "z": 5},
      "strength": 1.0,
      "range": 5.0,
      "createdBy": "agent1"
    }
  ]
}
```

### 5.3 获取群体决策
```http
POST /ai/group-decide
```

**请求参数**:
```json
{
  "battleId": "uuid-string",
  "agents": [
    {
      "id": "agent1",
      "type": "scout",
      "vote": {
        "objective": "explore_north",
        "confidence": 0.8,
        "weight": 1.0
      }
    }
  ],
  "context": {
    "currentObjective": "attack_base",
    "timeRemaining": 300,
    "resourceStatus": "low"
  }
}
```

## 六、经济系统API

### 6.1 获取经济状态
```http
GET /economy/state
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "gold": 1000,
    "techPoints": 250,
    "resources": {
      "wood": 50,
      "stone": 30,
      "metal": 20
    },
    "income": {
      "goldPerMinute": 10,
      "techPointPerKill": 5
    },
    "transactions": [
      {
        "id": "tx1",
        "type": "tower_build",
        "amount": -100,
        "resource": "gold",
        "timestamp": "2024-01-01T00:00:00Z"
      }
    ]
  }
}
```

### 6.2 处理交易
```http
POST /economy/transaction
```

**请求参数**:
```json
{
  "type": "purchase|sale|reward|penalty",
  "itemId": "tower_basic",
  "quantity": 1,
  "cost": {
    "gold": 100,
    "techPoints": 0
  }
}
```

### 6.3 获取商店物品
```http
GET /economy/shop
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "towers": [
      {
        "id": "tower_basic",
        "name": "基础防御塔",
        "description": "基础防御塔，攻击力中等",
        "cost": {
          "gold": 100,
          "techPoints": 0
        },
        "stats": {
          "damage": 50,
          "range": 5,
          "attackSpeed": 1.0
        }
      }
    ],
    "skills": [
      {
        "id": "skill_fireball",
        "name": "火球术",
        "description": "对目标区域造成范围伤害",
        "cost": {
          "gold": 0,
          "techPoints": 50
        },
        "cooldown": 30,
        "damage": 200
      }
    ],
    "soldiers": [
      {
        "id": "soldier_warrior",
        "name": "战士",
        "description": "近战单位，血量高",
        "cost": {
          "gold": 80,
          "techPoints": 0
        },
        "stats": {
          "health": 150,
          "damage": 40,
          "speed": 2.0
        }
      }
    ]
  }
}
```

## 七、关卡系统API

### 7.1 获取关卡列表
```http
GET /levels
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "levels": [
      {
        "id": 1,
        "name": "新手训练",
        "description": "学习基础操作",
        "difficulty": 1,
        "requiredLevel": 1,
        "maxStars": 3,
        "rewards": {
          "experience": 100,
          "gold": 200
        },
        "isUnlocked": true,
        "isCompleted": false,
        "bestScore": 0,
        "bestStars": 0
      }
    ]
  }
}
```

### 7.2 获取关卡详情
```http
GET /levels/{levelId}
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "level": {
      "id": 1,
      "name": "新手训练",
      "description": "学习基础操作",
      "difficulty": 1,
      "map": {
        "size": {"width": 20, "height": 15},
        "paths": [
          {
            "points": [
              {"x": 0, "y": 0, "z": 7},
              {"x": 10, "y": 0, "z": 7},
              {"x": 20, "y": 0, "z": 7}
            ]
          }
        ],
        "towerSpots": [
          {"x": 5, "y": 0, "z": 5},
          {"x": 15, "y": 0, "z": 9}
        ]
      },
      "waves": [
        {
          "waveNumber": 1,
          "enemies": [
            {
              "type": "basic",
              "count": 10,
              "spawnInterval": 2.0,
              "health": 100,
              "speed": 2.0
            }
          ]
        }
      ],
      "objectives": [
        {
          "type": "survive",
          "description": "存活到最后",
          "target": 300
        },
        {
          "type": "kill_enemies",
          "description": "消灭所有敌人",
          "target": 30
        }
      ]
    }
  }
}
```

## 八、成就系统API

### 8.1 获取成就列表
```http
GET /achievements
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "achievements": [
      {
        "id": "first_victory",
        "name": "首胜",
        "description": "赢得第一场战斗",
        "category": "battle",
        "rarity": "common",
        "progress": {
          "current": 1,
          "target": 1,
          "percentage": 100
        },
        "isUnlocked": true,
        "unlockedAt": "2024-01-01T00:00:00Z",
        "rewards": {
          "experience": 50,
          "gold": 100
        }
      }
    ],
    "categories": {
      "battle": 25,
      "economy": 15,
      "exploration": 10,
      "social": 5,
      "special": 5
    }
  }
}
```

### 8.2 解锁成就
```http
POST /achievements/{achievementId}/unlock
```

## 九、PVP系统API

### 9.1 匹配对手
```http
POST /pvp/match
```

**请求参数**:
```json
{
  "mode": "1v1",
  "difficulty": 2,
  "preferences": {
    "maxWaitTime": 60,
    "skillRange": 100
  }
}
```

### 9.2 获取PVP房间信息
```http
GET /pvp/room/{roomId}
```

### 9.3 提交PVP操作
```http
POST /pvp/room/{roomId}/action
```

## 十、数据统计API

### 10.1 获取游戏统计
```http
GET /stats/game
```

**响应示例**:
```json
{
  "success": true,
  "code": 200,
  "data": {
    "battleStats": {
      "totalBattles": 100,
      "wins": 65,
      "losses": 35,
      "winRate": 0.65,
      "averageScore": 8500,
      "bestScore": 15000,
      "totalPlayTime": 3600
    },
    "economyStats": {
      "totalGoldEarned": 50000,
      "totalGoldSpent": 35000,
      "totalTechPointsEarned": 10000,
      "totalTechPointsSpent": 8000
    },
    "aiStats": {
      "totalAIDecisions": 5000,
      "averageDecisionTime": 0.05,
      "groupDecisions": 250
    }
  }
}
```

### 10.2 记录游戏事件
```http
POST /stats/events
```

**请求参数**:
```json
{
  "events": [
    {
      "eventType": "battle_start",
      "timestamp": "2024-01-01T00:00:00Z",
      "data": {
        "battleId": "uuid-string",
        "mode": "defense",
        "levelId": 1
      }
    }
  ]
}
```

## 十一、文件上传API

### 11.1 上传用户头像
```http
POST /files/avatar
Content-Type: multipart/form-data
```

**请求参数**:
- `file`: 图片文件 (最大2MB)
- `userId`: 用户ID

### 11.2 上传游戏截图
```http
POST /files/screenshot
```

## 十二、WebSocket实时通信

### 12.1 连接WebSocket
```javascript
const ws = new WebSocket('wss://api.guardtower.com/ws?token=access_token');
```

### 12.2 战斗实时更新
```json
{
  "type": "battle_update",
  "battleId": "uuid-string",
  "data": {
    "timestamp": "2024-01-01T00:00:00Z",
    "events": [
      {
        "type": "enemy_spawned",
        "enemyId": "enemy1",
        "position": {"x": 0, "y": 0, "z": 7}
      }
    ]
  }
}
```

### 12.3 PVP实时对战
```json
{
  "type": "pvp_action",
  "roomId": "uuid-string",
  "playerId": "uuid-string",
  "action": {
    "type": "build_tower",
    "position": {"x": 10, "y": 0, "z": 5},
    "towerType": "basic"
  }
}
```

## 十三、API限流与安全

### 13.1 限流规则
| 接口类型 | 限制 | 时间窗口 |
|----------|------|----------|
| 认证接口 | 5次/分钟 | 1分钟 |
| 游戏接口 | 100次/分钟 | 1分钟 |
| 统计接口 | 10次/分钟 | 1分钟 |
| 文件上传 | 10次/小时 | 1小时 |

### 13.2 安全措施
- **HTTPS**: 所有API使用HTTPS加密
- **Token认证**: JWT Token认证机制
- **请求签名**: 关键接口需要请求签名
- **IP白名单**: 管理接口限制IP访问
- **输入验证**: 严格的参数验证和过滤

### 13.3 错误处理
```json
{
  "success": false,
  "code": 400,
  "message": "请求参数错误",
  "errors": [
    {
      "field": "username",
      "message": "用户名不能为空"
    }
  ],
  "timestamp": "2024-01-01T00:00:00Z",
  "requestId": "uuid-string"
}
```

## 十四、SDK与工具

### 14.1 Unity SDK
```csharp
public class GuardTowerAPI
{
    private string baseUrl = "https://api.guardtower.com/v1";
    private string accessToken;
    
    public async Task<ApiResponse<T>> GetAsync<T>(string endpoint)
    {
        // 实现GET请求
    }
    
    public async Task<ApiResponse<T>> PostAsync<T>(string endpoint, object data)
    {
        // 实现POST请求
    }
}
```

### 14.2 测试工具
- **Postman集合**: 完整的API测试集合
- **API文档**: Swagger UI界面
- **Mock服务**: 用于前端开发的模拟服务

---

**文档版本**: V1.0  
**最后更新**: 2024年1月  
**下次审查**: 2024年4月  
**负责人**: 后端开发团队
