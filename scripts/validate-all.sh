#!/bin/bash

# Config Validation Script - All Methods
# Usage: ./validate-all.sh [--strict] [--report]

set -e

STRICT=""
REPORT=""

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        --strict)
            STRICT="--strict"
            shift
            ;;
        --report)
            REPORT="--report"
            shift
            ;;
        *)
            echo "Unknown option: $1"
            echo "Usage: $0 [--strict] [--report]"
            exit 1
            ;;
    esac
done

echo "🔍 Config Validation - All Methods"
echo "=================================="
echo "Strict mode: ${STRICT:+Yes}"
echo "Generate report: ${REPORT:+Yes}"
echo

# Check if we're in the right directory
if [ ! -d "02-技术实现文档/schemas" ]; then
    echo "❌ Error: Run this script from the project root directory"
    exit 1
fi

# Method 1: Node.js with ajv-cli
echo "📦 Method 1: Node.js (ajv-cli)"
echo "------------------------------"
if command -v node &> /dev/null && command -v npm &> /dev/null; then
    if [ ! -d "node_modules" ]; then
        echo "Installing dependencies..."
        npm install
    fi
    
    if [ -n "$STRICT" ]; then
        npm run validate:strict
    else
        npm run validate
    fi
    echo "✅ Node.js validation completed"
else
    echo "⚠️  Node.js/npm not found, skipping..."
fi
echo

# Method 2: Python with jsonschema
echo "🐍 Method 2: Python (jsonschema)"
echo "--------------------------------"
if command -v python3 &> /dev/null; then
    # Install requirements if needed
    if [ ! -f "venv/bin/activate" ]; then
        echo "Creating Python virtual environment..."
        python3 -m venv venv
    fi
    
    source venv/bin/activate
    
    if ! pip show jsonschema &> /dev/null; then
        echo "Installing Python dependencies..."
        pip install -r requirements.txt
    fi
    
    if [ -n "$REPORT" ]; then
        python3 validate-configs.py $STRICT --report
    else
        python3 validate-configs.py $STRICT
    fi
    echo "✅ Python validation completed"
else
    echo "⚠️  Python3 not found, skipping..."
fi
echo

# Method 3: Unity Editor (if available)
echo "🎮 Method 3: Unity Editor"
echo "-------------------------"
if command -v Unity &> /dev/null; then
    echo "Unity found. Run the following in Unity Editor:"
    echo "  Tools > Validate Configs (Strict Schema)"
    echo "  Tools > Generate Schema Validation Report"
else
    echo "⚠️  Unity not found in PATH"
fi
echo

echo "🏁 All validation methods completed!"
echo "Check the output above for any errors."
