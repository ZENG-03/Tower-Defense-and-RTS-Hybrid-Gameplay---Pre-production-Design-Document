import json
import os
import sys

BASE = os.path.join(os.path.dirname(__file__), '..')
# CONFIG_DIR: 游戏配置 JSON 文件所在目录（相对仓库根目录的 Assets/Resources/Configs）
CONFIG_DIR = os.path.join(BASE, 'Assets', 'Resources', 'Configs')

errors = []


def load_json(filename):
    """
    从 CONFIG_DIR 中加载指定的 JSON 文件并解析为 Python 对象。
    - 若文件缺失，记录错误并返回 None
    - 若解析失败，记录解析错误并返回 None
    返回：解析后的 Python 对象 或 None
    """
    path = os.path.join(CONFIG_DIR, filename)
    if not os.path.exists(path):
        errors.append(f'MISSING: {filename}')
        return None
    try:
        with open(path, 'r', encoding='utf-8') as f:
            return json.load(f)
    except Exception as e:
        # 捕获 JSON 解析或读取异常并记录，用例中会在脚本末尾统一处理
        errors.append(f'PARSE ERROR {filename}: {e}')
        return None


def check_assault(cfg):
    """
    校验 AssaultConfig.json 的结构和字段类型。
    - 期望根对象为 dict
    - 检查 rallySafeRadius、assaultThreatThreshold 是否为数值
    - 检查 assaultCooldownRange 是否为长度为 2 的数值数组
    错误信息会被追加到全局 errors 列表
    """
    if not isinstance(cfg, dict):
        errors.append('AssaultConfig: root not object')
        return
    if 'rallySafeRadius' not in cfg or not isinstance(cfg['rallySafeRadius'], (int, float)):
        errors.append('AssaultConfig.rallySafeRadius missing or not number')
    if 'assaultThreatThreshold' not in cfg or not isinstance(cfg['assaultThreatThreshold'], (int, float)):
        errors.append('AssaultConfig.assaultThreatThreshold missing or not number')
    acr = cfg.get('assaultCooldownRange')
    if not (isinstance(acr, list) and len(acr) == 2 and all(isinstance(x, (int, float)) for x in acr)):
        errors.append('AssaultConfig.assaultCooldownRange must be array of 2 numbers')


def check_difficulty(cfg):
    """
    校验 DifficultyConfig.json 内容。
    - 期望包含 Easy/Normal/Hard/Hell 四个键，每个键对应一个对象
    - 检查字段 initialGold, initialTechPoints, radarTowerCount 是否为 int
    - 检查 assaultThreatThreshold 与 assaultCooldownRange 的类型和形状
    """
    if not isinstance(cfg, dict):
        errors.append('DifficultyConfig: root not object')
        return
    for k in ['Easy','Normal','Hard','Hell']:
        entry = cfg.get(k)
        if not isinstance(entry, dict):
            errors.append(f'DifficultyConfig.{k} missing or not object')
            continue
        if not isinstance(entry.get('initialGold'), int):
            errors.append(f'DifficultyConfig.{k}.initialGold missing or not int')
        if not isinstance(entry.get('initialTechPoints'), int):
            errors.append(f'DifficultyConfig.{k}.initialTechPoints missing or not int')
        if 'assaultThreatThreshold' not in entry or not isinstance(entry['assaultThreatThreshold'], (int,float)):
            errors.append(f'DifficultyConfig.{k}.assaultThreatThreshold missing or not number')
        acr = entry.get('assaultCooldownRange')
        if not (isinstance(acr, list) and len(acr)==2 and all(isinstance(x,(int,float)) for x in acr)):
            errors.append(f'DifficultyConfig.{k}.assaultCooldownRange must be array of 2 numbers')
        if not isinstance(entry.get('radarTowerCount'), int):
            errors.append(f'DifficultyConfig.{k}.radarTowerCount missing or not int')


if __name__ == '__main__':
    # 脚本主入口：加载并校验配置文件，然后根据 errors 决定退出码
    assault = load_json('AssaultConfig.json')
    difficulty = load_json('DifficultyConfig.json')
    if assault is not None:
        check_assault(assault)
    if difficulty is not None:
        check_difficulty(difficulty)

    if errors:
        # 若存在错误，打印失败并以非 0 退出，便于 CI 捕获失败
        print('CONFIG VALIDATION: FAIL')
        for e in errors:
            print(' -', e)
        sys.exit(2)
    else:
        print('CONFIG VALIDATION: PASS')
        sys.exit(0)
