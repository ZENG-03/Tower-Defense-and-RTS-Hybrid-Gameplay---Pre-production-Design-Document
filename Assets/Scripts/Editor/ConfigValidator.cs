using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Schema;
using UnityEditor;
using UnityEngine;

public static class ConfigValidator
{
    private static readonly Dictionary<string, string> ConfigToSchemaMap = new Dictionary<string, string>
    {
        { "HeroBondTable.json", "hero_bond_table.schema.json" },
        { "HeroStarBonuses.json", "hero_star_bonuses.schema.json" },
        { "AssaultConfig.json", "assault_config.schema.json" },
        { "DifficultyConfig.json", "difficulty_config.schema.json" },
        { "DefaultCombatSystemConfig.json", "default_combat_system_config.schema.json" }
    };

    [MenuItem("Tools/Validate Configs (Basic)")]
    public static void ValidateBasic()
    {
        ValidateConfigs(false);
    }

    [MenuItem("Tools/Validate Configs (Strict Schema)")]
    public static void ValidateStrict()
    {
        ValidateConfigs(true);
    }

    private static void ValidateConfigs(bool useStrictSchema)
    {
        string root = Application.dataPath + "/Resources";
        string schemaRoot = Application.dataPath + "/../02-技术实现文档/schemas";
        
        string[] configFiles = new[]
        {
            Path.Combine(root, "Configs", "HeroBondTable.json"),
            Path.Combine(root, "Configs", "HeroStarBonuses.json"),
            Path.Combine(root, "Configs", "AssaultConfig.json"),
            Path.Combine(root, "Configs", "DifficultyConfig.json"),
            Path.Combine(root, "DefaultCombatSystemConfig.json")
        };

        int errors = 0;
        int warnings = 0;

        foreach (var configFile in configFiles)
        {
            string fileName = Path.GetFileName(configFile);
            Debug.Log($"Validating {fileName}...");

            // Basic file checks
            if (!File.Exists(configFile))
            {
                Debug.LogError($"Config missing: {configFile}");
                errors++;
                continue;
            }

            string configText = File.ReadAllText(configFile);
            if (string.IsNullOrWhiteSpace(configText) || configText.Trim().Length < 2)
            {
                Debug.LogError($"Config empty: {configFile}");
                errors++;
                continue;
            }

            // Parse JSON
            JObject configJson;
            try
            {
                configJson = JObject.Parse(configText);
            }
            catch (JsonException ex)
            {
                Debug.LogError($"Invalid JSON in {fileName}: {ex.Message}");
                errors++;
                continue;
            }

            // Check for schema version
            if (!configJson.ContainsKey("_schemaVersion"))
            {
                Debug.LogWarning($"Config missing _schemaVersion: {fileName}");
                warnings++;
            }

            // Strict schema validation
            if (useStrictSchema && ConfigToSchemaMap.ContainsKey(fileName))
            {
                string schemaFile = Path.Combine(schemaRoot, ConfigToSchemaMap[fileName]);
                if (File.Exists(schemaFile))
                {
                    try
                    {
                        string schemaText = File.ReadAllText(schemaFile);
                        JSchema schema = JSchema.Parse(schemaText);
                        
                        IList<string> validationErrors;
                        bool isValid = configJson.IsValid(schema, out validationErrors);
                        
                        if (!isValid)
                        {
                            Debug.LogError($"Schema validation failed for {fileName}:");
                            foreach (var error in validationErrors)
                            {
                                Debug.LogError($"  - {error}");
                            }
                            errors++;
                        }
                        else
                        {
                            Debug.Log($"✓ Schema validation passed for {fileName}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Schema validation error for {fileName}: {ex.Message}");
                        errors++;
                    }
                }
                else
                {
                    Debug.LogWarning($"Schema file not found: {schemaFile}");
                    warnings++;
                }
            }
        }

        // Summary
        if (errors == 0 && warnings == 0)
        {
            Debug.Log($"✓ All configs validated successfully! (Mode: {(useStrictSchema ? "Strict Schema" : "Basic")})");
        }
        else
        {
            Debug.LogError($"Validation finished with {errors} error(s) and {warnings} warning(s).");
        }
    }

    [MenuItem("Tools/Generate Schema Validation Report")]
    public static void GenerateValidationReport()
    {
        string reportPath = Path.Combine(Application.dataPath, "../ConfigValidationReport.txt");
        using (var writer = new StreamWriter(reportPath))
        {
            writer.WriteLine($"Config Validation Report - {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine(new string('=', 50));
            writer.WriteLine();

            string root = Application.dataPath + "/Resources";
            string schemaRoot = Application.dataPath + "/../02-技术实现文档/schemas";

            foreach (var kvp in ConfigToSchemaMap)
            {
                string configFile = Path.Combine(root, "Configs", kvp.Key);
                if (kvp.Key == "DefaultCombatSystemConfig.json")
                {
                    configFile = Path.Combine(root, kvp.Key);
                }

                string schemaFile = Path.Combine(schemaRoot, kvp.Value);

                writer.WriteLine($"File: {kvp.Key}");
                writer.WriteLine($"Schema: {kvp.Value}");
                writer.WriteLine($"Config exists: {File.Exists(configFile)}");
                writer.WriteLine($"Schema exists: {File.Exists(schemaFile)}");

                if (File.Exists(configFile) && File.Exists(schemaFile))
                {
                    try
                    {
                        string configText = File.ReadAllText(configFile);
                        string schemaText = File.ReadAllText(schemaFile);
                        
                        JObject configJson = JObject.Parse(configText);
                        JSchema schema = JSchema.Parse(schemaText);
                        
                        IList<string> validationErrors;
                        bool isValid = configJson.IsValid(schema, out validationErrors);
                        
                        writer.WriteLine($"Valid: {isValid}");
                        if (!isValid)
                        {
                            writer.WriteLine("Errors:");
                            foreach (var error in validationErrors)
                            {
                                writer.WriteLine($"  - {error}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        writer.WriteLine($"Error: {ex.Message}");
                    }
                }
                writer.WriteLine();
            }
        }

        Debug.Log($"Validation report generated: {reportPath}");
        EditorUtility.RevealInFinder(reportPath);
    }
}


