using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click setup for the 10 AI opponents. Menu: Platform Runner > Setup Opponents.
/// It:
///   1) ensures a RaceManager exists in the open scene,
///   2) creates (once) an "Opponent@Running" prefab VARIANT of the player prefab with the
///      player Characters component swapped for AIController, tagged "opponent", and the
///      rotator-stick restart exemption (pushPrefixes = Obstacle101) baked in,
///   3) ensures an OpponentSpawner exists in the scene and points at that variant.
/// Re-running is safe (idempotent).
/// </summary>
public static class OpponentSetup
{
    private const string PlayerPrefabPath = "Assets/Prefabs/AllCharacter/Characters@Running.prefab";
    private const string VariantPath = "Assets/Prefabs/AllCharacter/Opponent@Running.prefab";
    private const string OpponentTag = "opponent";

    [MenuItem("Platform Runner/Setup Opponents")]
    public static void SetupOpponents()
    {
        GameObject variant = EnsureOpponentVariant();
        if (variant == null)
            return;

        EnsureRaceManager();
        EnsureSpawner(variant);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[OpponentSetup] Done. Press Play — 10 opponents should spawn from " + VariantPath + ".");
    }

    private static GameObject EnsureOpponentVariant()
    {
        // Already built? Reuse it.
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(VariantPath);
        if (existing != null)
        {
            Debug.Log("[OpponentSetup] Reusing existing opponent variant: " + VariantPath);
            return existing;
        }

        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (basePrefab == null)
        {
            Debug.LogError("[OpponentSetup] Player prefab not found at " + PlayerPrefabPath +
                           ". Fix the path constant and re-run.");
            return null;
        }

        // Instantiate a connected instance so SaveAsPrefabAsset produces a VARIANT.
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);

        // Swap the player controller for the AI brain.
        Characters playerComp = instance.GetComponent<Characters>();
        if (playerComp != null)
            Object.DestroyImmediate(playerComp, true);

        AIController ai = instance.GetComponent<AIController>();
        if (ai == null)
            ai = instance.AddComponent<AIController>();

        // Tag as opponent (tag already exists in the project).
        instance.tag = OpponentTag;

        // Bake the obstacle rules onto the inherited RunnerMotor fields:
        // restart on every "Obstacle*" EXCEPT the rotator stick "Obstacle101" (push only).
        var so = new SerializedObject(ai);
        SetStringArray(so, "restartPrefixes", new[] { "Obstacle" });
        SetStringArray(so, "pushPrefixes", new[] { "Obstacle101" });
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject variant = PrefabUtility.SaveAsPrefabAsset(instance, VariantPath);
        Object.DestroyImmediate(instance);

        if (variant == null)
            Debug.LogError("[OpponentSetup] Failed to save the opponent variant.");
        else
            Debug.Log("[OpponentSetup] Created opponent variant: " + VariantPath);

        return variant;
    }

    private static void EnsureRaceManager()
    {
        if (Object.FindFirstObjectByType<RaceManager>() != null)
            return;

        var go = new GameObject("RaceManager");
        go.AddComponent<RaceManager>();
        Undo.RegisterCreatedObjectUndo(go, "Create RaceManager");
        Debug.Log("[OpponentSetup] Added RaceManager to the scene.");
    }

    private static void EnsureSpawner(GameObject variant)
    {
        OpponentSpawner spawner = Object.FindFirstObjectByType<OpponentSpawner>();
        if (spawner == null)
        {
            var go = new GameObject("OpponentSpawner");
            spawner = go.AddComponent<OpponentSpawner>();
            Undo.RegisterCreatedObjectUndo(go, "Create OpponentSpawner");
            Debug.Log("[OpponentSetup] Added OpponentSpawner to the scene.");
        }

        // Wire the prefab reference (private [SerializeField] GameObject opponentPrefab).
        var so = new SerializedObject(spawner);
        SerializedProperty prefabProp = so.FindProperty("opponentPrefab");
        if (prefabProp != null)
        {
            prefabProp.objectReferenceValue = variant;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[OpponentSetup] Assigned opponentPrefab on the spawner.");
        }
        else
        {
            Debug.LogError("[OpponentSetup] Could not find 'opponentPrefab' field on OpponentSpawner.");
        }
    }

    private static void SetStringArray(SerializedObject so, string field, string[] values)
    {
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogWarning("[OpponentSetup] Serialized field not found: " + field);
            return;
        }

        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).stringValue = values[i];
    }
}
