using System;
using UnityEngine;

[CreateAssetMenu(fileName = "LevelConfig", menuName = "Game/LevelConfig", order = 100)]
public class LevelConfig : ScriptableObject
{
    [TextArea(6, 20)]
    public string rawJson;

    public LevelData data;
}

[Serializable]
public class LevelData
{
    public string id;
    public string name;
    public string description;
    public string author;
    public string version;
    public string creation_date;
    public int recommended_time;
    public int max_player_count;
    public string map_id;
    public string environment_theme;

    public CombatSystem combat_system;
    public ResourceSystem resource_system;
    public BuildingSystem building_system;

    public EnemyData[] enemies;
    public WaveData[] waves;
}

[Serializable]
public class CombatSystem
{
    public string damage_calculation_mode;
    public bool collision_avoidance_enabled;
    public bool friendly_fire_enabled;
    public float projectile_lifetime;
    public float projectile_speed;
    public float target_acquisition_range_multiplier;
    public int max_simultaneous_enemies;
    public int performance_budget;
    public bool debug_visualization_enabled;
}

[Serializable]
public class ResourceSystem
{
    public Currency gold;
    public Currency tech;
    public float building_cost_multiplier;
    public float upgrade_cost_multiplier;
    public float repair_cost_multiplier;
    public float sell_refund_percentage;
}

[Serializable]
public class Currency
{
    public int starting_amount;
    public float income_per_second;
    public float tax_rate;
    public float interest_rate;
    public int max_storage;
}

[Serializable]
public class BuildingSystem
{
    public InitialBuilding[] initial_buildings;
    public BuildingLimit[] building_limitations;
    public float construction_speed_multiplier;
    public float repair_speed_multiplier;
    public bool destruction_fx_enabled;
}

[Serializable]
public class InitialBuilding
{
    public string type_id;
    public Position position;
    public int team_id;
}

[Serializable]
public class Position
{
    public float x;
    public float y;
}

[Serializable]
public class BuildingLimit
{
    public string type_id;
    public int max_count;
}

[Serializable]
public class EnemyData
{
    public string enemy_id;
    public string name;
    public int base_hp;
    public float base_speed;
    public float size;
    public float collision_radius;
    public int damage;
    public float attack_interval;
    public string armor_type;
    public int armor_value;
    public int gold_reward;
    public int tech_reward;
    public string[] tags;
    public string prefab_path;

    public StealthParams stealth_params;
    public SuicideParams suicide_params;
}

[Serializable]
public class StealthParams
{
    public bool stealth_enabled;
    public string stealth_type;
    public float stealth_reveal_range;
    public string[] stealth_detectable_by;
    public float stealth_initial_delay;
    public bool stealth_breaks_on_damage;
}

[Serializable]
public class SuicideParams
{
    public bool suicide_enabled;
    public string suicide_trigger;
    public float suicide_delay;
    public float explosion_radius;
    public int explosion_damage;
    public string explosion_damage_type;
    public bool suicide_friendly_fire;
}

[Serializable]
public class WaveData
{
    public int wave_id;
    public string wave_name;
    public float pre_wave_delay;
    public float inter_wave_time;
    public float warning_time;
    public string[] spawn_points;
    public float min_spacing;
    public int target_difficulty;
    public int difficulty_tolerance;
    public float gold_reward_multiplier;
    public float tech_reward_multiplier;
    public int completion_bonus_gold;
    public int completion_bonus_tech;
    public EnemyGroup[] enemy_groups;
    public bool is_boss_wave;
}

[Serializable]
public class EnemyGroup
{
    public string enemy_id;
    public int count;
    public float spawn_interval;
    public float group_delay;
    public string spawn_pattern;
    public int[] spawn_point_priority;
    public bool is_priority;
}
