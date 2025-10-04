# 配置验证脚本

本目录包含用于 JSON 配置文件的 JSON Schema 验证的验证脚本。

## 先决条件

### Node.js 方法
- Node.js 14+ 和 npm
- 安装依赖： `npm install`

### Python 方法  
- Python 3.6+
- 安装依赖： `pip install -r requirements.txt`

### Unity 方法
- 带有 Newtonsoft.Json.Schema 包的 Unity 编辑器
- 使用菜单： 工具 > 验证配置（严格模式）

## 使用方法

### 快速开始
```bash
# 运行所有验证方法
./validate-all.sh                    # Linux/Mac
.\validate-all.ps1                   # Windows PowerShell

# 严格模式（在任何错误上失败）
./validate-all.sh --strict
.\validate-all.ps1 -Strict

# 生成详细报告
./validate-all.sh --report
.\validate-all.ps1 -Report
```

### 单独方法

#### Node.js (ajv-cli)
```bash
# 基本验证
npm run validate

# 严格验证（在错误上失败）
npm run validate:strict

# 直接命令
node validate-configs.js [--strict]
```

#### Python (jsonschema)
```bash
# 基本验证
python validate-configs.py

# 严格验证
python validate-configs.py --strict

# 生成报告
python validate-configs.py --report
```

#### Unity 编辑器
1. 打开 Unity 编辑器
2. 转到工具菜单
3. 选择 "验证配置（严格模式）"
4. 或 "生成模式验证报告"

## 配置

这些脚本根据其模式验证这些配置文件：

| 配置文件 | 模式文件 |
|-------------|-------------|
| `Assets/Resources/Configs/HeroBondTable.json` | `hero_bond_table.schema.json` |
| `Assets/Resources/Configs/HeroStarBonuses.json` | `hero_star_bonuses.schema.json` |
| `Assets/Resources/Configs/AssaultConfig.json` | `assault_config.schema.json` |
| `Assets/Resources/Configs/DifficultyConfig.json` | `difficulty_config.schema.json` |
| `Assets/Resources/DefaultCombatSystemConfig.json` | `default_combat_system_config.schema.json` |

## CI 集成

### GitHub Actions 示例
```yaml
- name: 验证配置
  run: |
    cd scripts
    npm install
    npm run validate:strict
```

### Jenkins 示例
```groovy
stage('验证配置') {
    steps {
        dir('scripts') {
            sh 'npm install'
            sh 'npm run validate:strict'
        }
    }
}
```

## 输出

### 成功
```
✓ HeroBondTable.json - 有效
✓ HeroStarBonuses.json - 有效
✅ 所有配置均有效！
```

### 错误
```
✗ DifficultyConfig.json - 无效
  错误： 'assaultThreatThreshold' 必须 <= 1
❌ 验证失败，错误数：1
```

## 故障排除

### 常见问题

1. **未找到模式**：确保模式文件存在于 `02-技术实现文档/schemas/`
2. **未找到配置**：确保配置文件存在于 `Assets/Resources/`
3. **JSON 解析错误**：检查 JSON 文件中的语法错误
4. **模式验证错误**：检查字段类型、范围和必填字段

### 调试模式
添加 `--strict` 标志以查看详细错误消息和验证路径。

## 文件结构
```
scripts/
├── validate-configs.js      # Node.js 验证脚本
├── validate-configs.py      # Python 验证脚本
├── validate-all.sh          # Linux/Mac 运行脚本
├── validate-all.ps1         # Windows PowerShell 运行脚本
├── package.json             # Node.js 依赖
├── requirements.txt         # Python 依赖
└── README.md               # 本文件
```
