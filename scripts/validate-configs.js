#!/usr/bin/env node

/**
 * Config Validation Script using ajv-cli
 * Usage: node validate-configs.js [--strict]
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
    try {
        const command = `npx ajv-cli validate -s "${schemaPath}" -d "${configPath}"`;
        execSync(command, { stdio: 'pipe' });
        console.log(`✓ ${path.basename(configPath)} - Valid`);
        return true;
    } catch (error) {
        console.error(`✗ ${path.basename(configPath)} - Invalid`);
        if (strict) {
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
    console.log('=' * 50);
    console.log(`Mode: ${strict ? 'Strict' : 'Basic'}`);
    console.log();

    let totalConfigs = 0;
    let validConfigs = 0;
    let errors = [];

    for (const [configRelPath, schemaFile] of Object.entries(CONFIG_SCHEMA_MAP)) {
        const configPath = path.join(CONFIG_DIR, configRelPath);
        const schemaPath = path.join(SCHEMA_DIR, schemaFile);
        
        totalConfigs++;
        
        // Check if files exist
        if (!checkFileExists(configPath) || !checkFileExists(schemaPath)) {
            errors.push(`${configRelPath}: Missing files`);
            continue;
        }

        // Validate config against schema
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
