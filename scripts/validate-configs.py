#!/usr/bin/env python3

"""
Config Validation Script using jsonschema
Usage: python validate-configs.py [--strict]

中文说明：
- 此脚本使用 jsonschema 校验游戏配置（位于 Assets/Resources）是否符合对应的 schema（位于 02-技术实现文档/schemas）。
- 支持严格模式 (--strict) 以输出更详细的校验错误信息。
- 可以通过 --report 生成一个详细的校验报告文件 ConfigValidationReport.txt。

合并说明（原本作为侧车 .md 存放，现在直接写在此处，便于维护且避免生成额外文件）：

1) AssaultConfig.json
- rallySafeRadius (number): 集结点的安全半径，影响单位站位与触发行为。
- assaultThreatThreshold (number): 触发突袭的威胁阈值。
- assaultCooldownRange ([number, number]): 冷却时间范围，表示下一次突袭的随机或区间策略。

2) DifficultyConfig.json
- 包含 Easy/Normal/Hard/Hell 四个键，每个键为对象，常见字段：
  - initialGold (int)
  - initialTechPoints (int)
  - assaultThreatThreshold (number)
  - assaultCooldownRange ([number, number])
  - radarTowerCount (int)

3) HeroStarBonuses.json
- 英雄升星后的属性/技能加成，字段示例：heroId, starLevel, bonuses

4) HeroBondTable.json
- 英雄羁绊定义：bondId, members, effect

5) DefaultCombatSystemConfig.json
- 战斗系统全局配置示例：combatTimeoutSec, damageScale, collisionRules

6) UI 与 埋点
- ui_tokens.json: 存放 UI 设计 tokens（颜色、间距、字体尺寸等）
- ui_config_schema.json: UI 配置的 JSON Schema，用于校验 UI 配置
- 埋点事件表.csv: 描述上报事件与参数（event_name, category, params, description, owner）

使用建议：
- 修改配置或 schema 前请与对应的系统/设计/数据负责人对齐，避免破坏运行时兼容性。

"""

import json
import sys
from pathlib import Path
from jsonschema import validate, ValidationError

# Configuration
SCHEMA_DIR = Path("02-技术实现文档/schemas")
CONFIG_DIR = Path("Assets/Resources")

# 映射配置文件相对路径到 schema 文件名，用于逐一校验
CONFIG_SCHEMA_MAP = {
    "Configs/HeroBondTable.json": "hero_bond_table.schema.json",
    "Configs/HeroStarBonuses.json": "hero_star_bonuses.schema.json", 
    "Configs/AssaultConfig.json": "assault_config.schema.json",
    "Configs/DifficultyConfig.json": "difficulty_config.schema.json",
    "DefaultCombatSystemConfig.json": "default_combat_system_config.schema.json"
}


def load_json_file(file_path):
    """Load and parse JSON file with error handling.

    返回解析后的 Python 对象，失败时返回 None 并打印错误信息。
    """
    try:
        with open(file_path, 'r', encoding='utf-8') as f:
            return json.load(f)
    except FileNotFoundError:
        print(f"✗ File not found: {file_path}")
        return None
    except json.JSONDecodeError as e:
        # 捕获并打印 JSON 语法错误以便定位问题
        print(f"✗ Invalid JSON in {file_path}: {e}")
        return None
    except Exception as e:
        print(f"✗ Error reading {file_path}: {e}")
        return None


def validate_config(config_path, schema_path, strict=False):
    """Validate config against schema.

    返回 True 表示校验通过，False 表示失败或加载出错。
    当 strict=True 时，校验失败会打印更详细的错误路径和信息。
    """
    config_data = load_json_file(config_path)
    schema_data = load_json_file(schema_path)
    
    if config_data is None or schema_data is None:
        # 加载失败视为校验失败
        return False
    
    try:
        validate(instance=config_data, schema=schema_data)
        print(f"✓ {Path(config_path).name} - Valid")
        return True
    except ValidationError as e:
        print(f"✗ {Path(config_path).name} - Invalid")
        if strict:
            # strict 模式下输出具体错误和出现位置（JSON Path）
            print(f"  Error: {e.message}")
            print(f"  Path: {' -> '.join(str(p) for p in e.absolute_path)}")
        return False
    except Exception as e:
        print(f"✗ {Path(config_path).name} - Validation error: {e}")
        return False


def check_schema_version(config_data, config_name):
    """Check if config has _schemaVersion field.

    用于提醒配置文件是否包含版本字段，便于后续 schema 迁移管理。
    """
    if "_schemaVersion" not in config_data:
        print(f"⚠ {config_name} - Missing _schemaVersion")
        return False
    return True


def generate_validation_report():
    """Generate detailed validation report.

    将把每个待校验文件的存在性与校验结果写入 ConfigValidationReport.txt，便于 CI 或人工审阅。
    返回生成的报告路径（Path 对象）。
    """
    report_path = Path("ConfigValidationReport.txt")
    
    with open(report_path, 'w', encoding='utf-8') as f:
        f.write("Config Validation Report\n")
        f.write("=" * 50 + "\n\n")
        
        for config_rel_path, schema_file in CONFIG_SCHEMA_MAP.items():
            config_path = CONFIG_DIR / config_rel_path
            schema_path = SCHEMA_DIR / schema_file
            
            f.write(f"File: {config_rel_path}\n")
            f.write(f"Schema: {schema_file}\n")
            f.write(f"Config exists: {config_path.exists()}\n")
            f.write(f"Schema exists: {schema_path.exists()}\n")
            
            if config_path.exists() and schema_path.exists():
                config_data = load_json_file(config_path)
                schema_data = load_json_file(schema_path)
                
                if config_data and schema_data:
                    try:
                        validate(instance=config_data, schema=schema_data)
                        f.write("Valid: True\n")
                    except ValidationError as e:
                        f.write(f"Valid: False\n")
                        f.write(f"Error: {e.message}\n")
                        f.write(f"Path: {' -> '.join(str(p) for p in e.absolute_path)}\n")
                    except Exception as e:
                        f.write(f"Error: {e}\n")
                else:
                    f.write("Error: Could not load files\n")
            else:
                f.write("Error: Missing files\n")
            
            f.write("\n")
    
    print(f"📄 Validation report generated: {report_path}")
    return report_path


def main():
    """Main validation function.

    - 支持 --strict 打印更详细错误，支持 --report 生成报告。
    """
    strict = "--strict" in sys.argv
    
    print("🔍 Config Validation Report")
    print("=" * 50)
    print(f"Mode: {'Strict' if strict else 'Basic'}")
    print()
    
    total_configs = 0
    valid_configs = 0
    errors = []
    
    for config_rel_path, schema_file in CONFIG_SCHEMA_MAP.items():
        config_path = CONFIG_DIR / config_rel_path
        schema_path = SCHEMA_DIR / schema_file
        
        total_configs += 1
        
        # Check file existence
        if not config_path.exists():
            errors.append(f"{config_rel_path}: Config file not found")
            continue
        if not schema_path.exists():
            errors.append(f"{config_rel_path}: Schema file not found")
            continue
        
        # Load and validate
        config_data = load_json_file(config_path)
        if config_data is None:
            errors.append(f"{config_rel_path}: Could not load config")
            continue
        
        # Check schema version
        check_schema_version(config_data, Path(config_path).name)
        
        # Validate against schema
        if validate_config(config_path, schema_path, strict):
            valid_configs += 1
        else:
            errors.append(f"{config_rel_path}: Schema validation failed")
    
    print()
    print("📊 Summary")
    print(f"Total configs: {total_configs}")
    print(f"Valid configs: {valid_configs}")
    print(f"Errors: {len(errors)}")
    
    if errors:
        print()
        print("❌ Errors:")
        for error in errors:
            print(f"  - {error}")
        
        if strict:
            sys.exit(1)
    else:
        print()
        print("✅ All configs are valid!")
    
    # Generate report if requested
    if "--report" in sys.argv:
        generate_validation_report()

if __name__ == "__main__":
    main()
