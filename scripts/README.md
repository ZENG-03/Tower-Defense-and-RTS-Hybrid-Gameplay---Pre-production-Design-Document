# Config Validation Scripts

This directory contains validation scripts for JSON configuration files using JSON Schema validation.

## Prerequisites

### Node.js Method
- Node.js 14+ and npm
- Install dependencies: `npm install`

### Python Method  
- Python 3.6+
- Install dependencies: `pip install -r requirements.txt`

### Unity Method
- Unity Editor with Newtonsoft.Json.Schema package
- Use menu: Tools > Validate Configs (Strict Schema)

## Usage

### Quick Start
```bash
# Run all validation methods
./validate-all.sh                    # Linux/Mac
.\validate-all.ps1                   # Windows PowerShell

# Strict mode (fail on any error)
./validate-all.sh --strict
.\validate-all.ps1 -Strict

# Generate detailed report
./validate-all.sh --report
.\validate-all.ps1 -Report
```

### Individual Methods

#### Node.js (ajv-cli)
```bash
# Basic validation
npm run validate

# Strict validation (fail on errors)
npm run validate:strict

# Direct command
node validate-configs.js [--strict]
```

#### Python (jsonschema)
```bash
# Basic validation
python validate-configs.py

# Strict validation
python validate-configs.py --strict

# Generate report
python validate-configs.py --report
```

#### Unity Editor
1. Open Unity Editor
2. Go to Tools menu
3. Select "Validate Configs (Strict Schema)"
4. Or "Generate Schema Validation Report"

## Configuration

The scripts validate these config files against their schemas:

| Config File | Schema File |
|-------------|-------------|
| `Assets/Resources/Configs/HeroBondTable.json` | `hero_bond_table.schema.json` |
| `Assets/Resources/Configs/HeroStarBonuses.json` | `hero_star_bonuses.schema.json` |
| `Assets/Resources/Configs/AssaultConfig.json` | `assault_config.schema.json` |
| `Assets/Resources/Configs/DifficultyConfig.json` | `difficulty_config.schema.json` |
| `Assets/Resources/DefaultCombatSystemConfig.json` | `default_combat_system_config.schema.json` |

## CI Integration

### GitHub Actions Example
```yaml
- name: Validate Configs
  run: |
    cd scripts
    npm install
    npm run validate:strict
```

### Jenkins Example
```groovy
stage('Validate Configs') {
    steps {
        dir('scripts') {
            sh 'npm install'
            sh 'npm run validate:strict'
        }
    }
}
```

## Output

### Success
```
✓ HeroBondTable.json - Valid
✓ HeroStarBonuses.json - Valid
✅ All configs are valid!
```

### Errors
```
✗ DifficultyConfig.json - Invalid
  Error: 'assaultThreatThreshold' must be <= 1
❌ Validation failed with 1 error(s)
```

## Troubleshooting

### Common Issues

1. **Schema not found**: Ensure schema files exist in `02-技术实现文档/schemas/`
2. **Config not found**: Ensure config files exist in `Assets/Resources/`
3. **JSON parse error**: Check for syntax errors in JSON files
4. **Schema validation error**: Check field types, ranges, and required fields

### Debug Mode
Add `--strict` flag to see detailed error messages and validation paths.

## File Structure
```
scripts/
├── validate-configs.js      # Node.js validation script
├── validate-configs.py      # Python validation script
├── validate-all.sh          # Linux/Mac runner script
├── validate-all.ps1         # Windows PowerShell runner
├── package.json             # Node.js dependencies
├── requirements.txt         # Python dependencies
└── README.md               # This file
```
