# Config Validation Script - All Methods (PowerShell)
# Usage: .\validate-all.ps1 [-Strict] [-Report]

param(
    [switch]$Strict,
    [switch]$Report
)

Write-Host "🔍 Config Validation - All Methods" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host "Strict mode: $($Strict.IsPresent)" -ForegroundColor Yellow
Write-Host "Generate report: $($Report.IsPresent)" -ForegroundColor Yellow
Write-Host ""

# Check if we're in the right directory
if (-not (Test-Path "02-技术实现文档\schemas")) {
    Write-Host "❌ Error: Run this script from the project root directory" -ForegroundColor Red
    exit 1
}

# Method 1: Node.js with ajv-cli
Write-Host "📦 Method 1: Node.js (ajv-cli)" -ForegroundColor Green
Write-Host "------------------------------" -ForegroundColor Green

if (Get-Command node -ErrorAction SilentlyContinue) {
    if (-not (Test-Path "node_modules")) {
        Write-Host "Installing dependencies..." -ForegroundColor Yellow
        npm install
    }
    
    if ($Strict) {
        npm run validate:strict
    } else {
        npm run validate
    }
    Write-Host "✅ Node.js validation completed" -ForegroundColor Green
} else {
    Write-Host "⚠️  Node.js not found, skipping..." -ForegroundColor Yellow
}
Write-Host ""

# Method 2: Python with jsonschema
Write-Host "🐍 Method 2: Python (jsonschema)" -ForegroundColor Green
Write-Host "--------------------------------" -ForegroundColor Green

if (Get-Command python -ErrorAction SilentlyContinue) {
    # Check if virtual environment exists
    if (-not (Test-Path "venv\Scripts\Activate.ps1")) {
        Write-Host "Creating Python virtual environment..." -ForegroundColor Yellow
        python -m venv venv
    }
    
    # Activate virtual environment
    & "venv\Scripts\Activate.ps1"
    
    # Install requirements if needed
    $jsonschemaInstalled = python -c "import jsonschema" 2>$null
    if (-not $jsonschemaInstalled) {
        Write-Host "Installing Python dependencies..." -ForegroundColor Yellow
        pip install -r requirements.txt
    }
    
    # Run validation
    $args = @()
    if ($Strict) { $args += "--strict" }
    if ($Report) { $args += "--report" }
    
    python validate-configs.py @args
    Write-Host "✅ Python validation completed" -ForegroundColor Green
} else {
    Write-Host "⚠️  Python not found, skipping..." -ForegroundColor Yellow
}
Write-Host ""

# Method 3: Unity Editor (if available)
Write-Host "🎮 Method 3: Unity Editor" -ForegroundColor Green
Write-Host "-------------------------" -ForegroundColor Green

$unityPath = Get-Command Unity -ErrorAction SilentlyContinue
if ($unityPath) {
    Write-Host "Unity found. Run the following in Unity Editor:" -ForegroundColor Yellow
    Write-Host "  Tools > Validate Configs (Strict Schema)" -ForegroundColor White
    Write-Host "  Tools > Generate Schema Validation Report" -ForegroundColor White
} else {
    Write-Host "⚠️  Unity not found in PATH" -ForegroundColor Yellow
}
Write-Host ""

Write-Host "🏁 All validation methods completed!" -ForegroundColor Cyan
Write-Host "Check the output above for any errors." -ForegroundColor Yellow
