#!/usr/bin/env node

/**
 * Config Validation Script using ajv-cli
 * Usage: node validate-configs.js [--strict]
 *
 * 中文说明：
 * - 使用 ajv-cli 校验位于 `Assets/Resources` 的配置文件是否符合 `02-技术实现文档/schemas` 中的 schema。
 * - 支持 --strict 模式以打印更详细的错误输出。
 * - 本脚本适合在本地或 CI 中作为快速校验一步使用（Node 环境和 npx/ajv-cli 需可用）。
 *
 * 合并说明（已整合，避免生成侧车 .md 文件）：
 * 1) AssaultConfig.json
 *    - rallySafeRadius (number): 集结点的安全半径
 *    - assaultThreatThreshold (number): 触发突袭的阈值
 *    - assaultCooldownRange ([number, number]): 突袭冷却区间
 * 2) DifficultyConfig.json
 *    - 包含 Easy/Normal/Hard/Hell，每项包含 initialGold, initialTechPoints, assaultThreatThreshold, assaultCooldownRange, radarTowerCount
 * 3) HeroStarBonuses.json / HeroBondTable.json / DefaultCombatSystemConfig.json
 *    - 分别为英雄升星、英雄羁绊与战斗系统的结构化配置，请参考项目中的 schema 与校验脚本获得字段详情
 * 4) UI 与 埋点
 *    - ui_tokens.json: UI tokens（颜色/间距/字号等）
 *    - ui_config_schema.json: UI 配置的 schema
 *    - 埋点事件表.csv: 描述上报事件（event_name, category, params, description, owner）
 */

const { execSync } = require('child_process');
const fs = require('fs');
const path = require('path');

const SCHEMA_DIR = '02-技术实现文档/schemas';
const CONFIG_DIR = 'Assets/Resources';

const CONFIG_SCHEMA_MAP = {
    'Configs/HeroBondTable.json': 'hero_bond_table.schema.json',
    'Configs/HeroStarBonuses.json': 'hero_star_bonuses.schema.json',
    'Configs/AssaultConfig.json': 'assault_config.schema.json',
    'Configs/DifficultyConfig.json': 'difficulty_config.schema.json',
    'DefaultCombatSystemConfig.json': 'default_combat_system_config.schema.json'
};

function validateConfig(configPath, schemaPath, strict = false) {
    // 使用 npx ajv-cli 对单个配置文件进行校验。
    // 返回 true 表示校验通过，false 表示失败。
    try {
        const command = `npx ajv-cli validate -s "${schemaPath}" -d "${configPath}"`;
        execSync(command, { stdio: 'pipe' });
        console.log(`✓ ${path.basename(configPath)} - Valid`);
        return true;
    } catch (error) {
        console.error(`✗ ${path.basename(configPath)} - Invalid`);
        if (strict) {
            // strict 模式下打印更详细的错误信息（从命令输出或异常信息中获取）
            console.error(`Error: ${error.stdout?.toString() || error.message}`);
        }
        return false;
    }
}

function checkFileExists(filePath) {
    if (!fs.existsSync(filePath)) {
        console.error(`✗ File not found: ${filePath}`);
        return false;
    }
    return true;
}

function main() {
    const args = process.argv.slice(2);
    const strict = args.includes('--strict');
    
    console.log('🔍 Config Validation Report');
    console.log('='.repeat(50));
    console.log(`Mode: ${strict ? 'Strict' : 'Basic'}`);
    console.log();

    let totalConfigs = 0;
    let validConfigs = 0;
    let errors = [];

    for (const [configRelPath, schemaFile] of Object.entries(CONFIG_SCHEMA_MAP)) {
        const configPath = path.join(CONFIG_DIR, configRelPath);
        const schemaPath = path.join(SCHEMA_DIR, schemaFile);
        
        totalConfigs++;
        
        // 检查文件是否存在
        if (!checkFileExists(configPath) || !checkFileExists(schemaPath)) {
            errors.push(`${configRelPath}: Missing files`);
            continue;
        }

        // 使用 ajv-cli 校验配置
        if (validateConfig(configPath, schemaPath, strict)) {
            validConfigs++;
        } else {
            errors.push(`${configRelPath}: Schema validation failed`);
        }
    }

    console.log();
    console.log('📊 Summary');
    console.log(`Total configs: ${totalConfigs}`);
    console.log(`Valid configs: ${validConfigs}`);
    console.log(`Errors: ${errors.length}`);

    if (errors.length > 0) {
        console.log();
        console.log('❌ Errors:');
        errors.forEach(error => console.log(`  - ${error}`));
        
        if (strict) {
            process.exit(1);
        }
    } else {
        console.log();
        console.log('✅ All configs are valid!');
    }
}

if (require.main === module) {
    main();
}

module.exports = { validateConfig, CONFIG_SCHEMA_MAP };
