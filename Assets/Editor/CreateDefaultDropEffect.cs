#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class CreateDefaultDropEffect
{
    [MenuItem("Tools/Create Default Drop Effect Prefab")]
    public static void CreateDropEffect()
    {
        string prefabDir = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(prefabDir))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        // Create gameobject root
        GameObject go = new GameObject("DefaultDropEffect");

        // Particle system
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 1f;
        main.startLifetime = 0.8f;
        main.startSpeed = 1.6f;
        main.startSize = 0.65f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.15f));
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = 0;
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 36), new ParticleSystem.Burst(0.15f, 12) });

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 30f;
        sh.radius = 0.24f;

        // velocity over lifetime for a nice outward push
        var vol = ps.velocityOverLifetime;
        vol.enabled = true;
        vol.space = ParticleSystemSimulationSpace.Local;
        vol.radial = 0.6f;

        // color over lifetime gradient subtle fade
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.9f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = new ParticleSystem.MinMaxGradient(g);

        // renderer tweaks
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 1.2f;

        // Add an AudioSource with a placeholder clip (short silent clip). This gives a field to replace with final SFX.
        string audioDir = "Assets/Audio";
        if (!AssetDatabase.IsValidFolder(audioDir))
            AssetDatabase.CreateFolder("Assets", "Audio");

        string clipPath = audioDir + "/DefaultDropEffect_SFX.asset";
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        if (clip == null)
        {
            // create a short empty clip (silence) as a placeholder
            int freq = 44100;
            float lengthSec = 0.5f;
            int samples = Mathf.CeilToInt(freq * lengthSec);
            AudioClip placeholder = AudioClip.Create("DefaultDropEffect_SFX", samples, 1, freq, false);
            // fill with silence (default zeros)
            AssetDatabase.CreateAsset(placeholder, clipPath);
            AssetDatabase.SaveAssets();
            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        }

        var audio = go.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.clip = clip;
        audio.spatialBlend = 0.0f; // 2D by default (change to 3D if you want world SFX)

        // Save prefab
        string prefabPath = prefabDir + "/DefaultDropEffect.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        AssetDatabase.Refresh();

        if (prefab != null)
        {
            Debug.Log("Created DefaultDropEffect prefab at " + prefabPath);
            // try to assign to first FleetTransportSystem in scene
            var fts = GameObject.FindObjectOfType<FleetTransportSystem>();
            if (fts != null)
            {
                var effect = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                // try to assign dropEffectPrefab if the field exists
                var ftsType = fts.GetType();
                var field = ftsType.GetField("dropEffectPrefab");
                if (field != null)
                {
                    field.SetValue(fts, effect);
                    EditorUtility.SetDirty(fts);
                    Debug.Log("Assigned DefaultDropEffect to FleetTransportSystem.dropEffectPrefab in scene (first found).");
                }
                else
                {
                    Debug.Log("FleetTransportSystem found but does not expose a dropEffectPrefab field. Skipping assignment.");
                }
            }
        }
        else
        {
            Debug.LogWarning("Failed to create DefaultDropEffect prefab.");
        }
    }
}
#endif
