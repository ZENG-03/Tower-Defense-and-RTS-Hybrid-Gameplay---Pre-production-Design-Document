#!/usr/bin/env python3

"""
Config Validation Script using jsonschema
Usage: python validate-configs.py [--strict]
"""

import json
import sys
import os
from pathlib import Path
from jsonschema import validate, ValidationError, Draft7Validator

# Configuration
SCHEMA_DIR = Path("02-技术实现文档/schemas")
CONFIG_DIR = Path("Assets/Resources")

CONFIG_SCHEMA_MAP = {
    "Configs/HeroBondTable.json": "hero_bond_table.schema.json",
    "Configs/HeroStarBonuses.json": "hero_star_bonuses.schema.json", 
    "Configs/AssaultConfig.json": "assault_config.schema.json",
    "Configs/DifficultyConfig.json": "difficulty_config.schema.json",
    "DefaultCombatSystemConfig.json": "default_combat_system_config.schema.json"
}

def load_json_file(file_path):
    """Load and parse JSON file with error handling."""
    try:
        with open(file_path, 'r', encoding='utf-8') as f:
            return json.load(f)
    except FileNotFoundError:
        print(f"✗ File not found: {file_path}")
        return None
    except json.JSONDecodeError as e:
        print(f"✗ Invalid JSON in {file_path}: {e}")
        return None
    except Exception as e:
        print(f"✗ Error reading {file_path}: {e}")
        return None

def validate_config(config_path, schema_path, strict=False):
    """Validate config against schema."""
    config_data = load_json_file(config_path)
    schema_data = load_json_file(schema_path)
    
    if config_data is None or schema_data is None:
        return False
    
    try:
        validate(instance=config_data, schema=schema_data)
        print(f"✓ {Path(config_path).name} - Valid")
        return True
    except ValidationError as e:
        print(f"✗ {Path(config_path).name} - Invalid")
        if strict:
            print(f"  Error: {e.message}")
            print(f"  Path: {' -> '.join(str(p) for p in e.absolute_path)}")
        return False
    except Exception as e:
        print(f"✗ {Path(config_path).name} - Validation error: {e}")
        return False

def check_schema_version(config_data, config_name):
    """Check if config has _schemaVersion field."""
    if "_schemaVersion" not in config_data:
        print(f"⚠ {config_name} - Missing _schemaVersion")
        return False
    return True

def generate_validation_report():
    """Generate detailed validation report."""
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
    """Main validation function."""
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
