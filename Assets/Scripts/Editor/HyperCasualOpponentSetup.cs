using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Builds the AI opponent prefab from Hyper-Casual-Character@Running.fbx.
/// It runs automatically only while the generated prefab is missing, and can
/// also be run manually from Platform Runner > Rebuild Hyper Casual Opponent.
/// </summary>
[InitializeOnLoad]
public static class HyperCasualOpponentSetup
{
    private const string ModelPath =
        "Assets/Prefabs/AllCharacter/Hyper-Casual-Character@Running.fbx";
    private const string ControllerPath =
        "Assets/Prefabs/AllCharacter/HyperCasualOpponentRun.controller";
    private const string PrefabPath =
        "Assets/Prefabs/AllCharacter/Opponent_HyperCasual.prefab";
    private const string RespawnEffectPath =
        "Assets/Prefabs/Effects/jumpeffect.prefab";

    private const float TargetVisualScale = 0.53f;

    static HyperCasualOpponentSetup()
    {
        EditorApplication.delayCall += TryAutomaticSetup;
    }

    private static void TryAutomaticSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        if (prefab == null)
            prefab = BuildPrefab();

        if (prefab != null)
            EnsureSpawnerUses(prefab);
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.delayCall += TryAutomaticSetup;
    }

    [MenuItem("Platform Runner/Rebuild Hyper Casual Opponent")]
    public static void RebuildFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning(
                "[HyperCasualOpponentSetup] Stop Play Mode before rebuilding the opponent.");
            return;
        }

        GameObject prefab = BuildPrefab();
        if (prefab != null)
            EnsureSpawnerUses(prefab);
    }

    private static GameObject BuildPrefab()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (modelAsset == null)
        {
            Debug.LogError(
                "[HyperCasualOpponentSetup] Model not found at " + ModelPath);
            return null;
        }

        AnimationClip runningClip = ConfigureAndGetRunningClip();
        if (runningClip == null)
        {
            Debug.LogError(
                "[HyperCasualOpponentSetup] No animation clip was found inside the model.");
            return null;
        }

        AnimatorController controller = CreateOrUpdateController(runningClip);
        if (controller == null)
            return null;

        GameObject root = new GameObject("Opponent_HyperCasual");

        try
        {
            root.tag = "opponent";

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.constraints =
                RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationZ;

            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.isTrigger = false;
            capsule.direction = 1;
            capsule.center = new Vector3(0f, 1.37f, 2.17f);
            capsule.radius = 0.5f;
            capsule.height = 2.43f;

            AIController ai = root.AddComponent<AIController>();
            ConfigureAI(ai);

            GameObject visual =
                (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            visual.name = "Hyper-Casual-Character@Running";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0f, 2.17f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Animator animator = visual.GetComponent<Animator>();
            if (animator == null)
                animator = visual.AddComponent<Animator>();

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            FitVisualToCapsule(root.transform, visual.transform, capsule);

            GameObject saved =
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

            if (saved == null)
            {
                Debug.LogError(
                    "[HyperCasualOpponentSetup] The opponent prefab could not be saved.");
                return null;
            }

            AssetDatabase.SaveAssets();
            Debug.Log(
                "[HyperCasualOpponentSetup] Integrated " +
                "Hyper-Casual-Character@Running into the AI opponent prefab.");
            return saved;
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static AnimationClip ConfigureAndGetRunningClip()
    {
        ModelImporter importer =
            AssetImporter.GetAtPath(ModelPath) as ModelImporter;

        if (importer == null)
            return null;

        bool requiresImport = false;

        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            requiresImport = true;
        }

        if (!importer.importAnimation)
        {
            importer.importAnimation = true;
            requiresImport = true;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;

        if (clips != null && clips.Length > 0)
        {
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = "Running";
                clip.loopTime = true;
                clip.keepOriginalPositionY = true;
            }

            importer.clipAnimations = clips;
            requiresImport = true;
        }

        if (requiresImport)
            importer.SaveAndReimport();

        return AssetDatabase
            .LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(
                clip => !clip.name.StartsWith("__preview__"));
    }

    private static AnimatorController CreateOrUpdateController(
        AnimationClip runningClip)
    {
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);

        if (controller == null)
        {
            controller =
                AnimatorController.CreateAnimatorControllerAtPathWithClip(
                    ControllerPath,
                    runningClip);
        }
        else
        {
            AnimatorStateMachine stateMachine =
                controller.layers[0].stateMachine;
            AnimatorState state = stateMachine.defaultState;

            if (state == null)
                state = stateMachine.AddState("Running");

            state.name = "Running";
            state.motion = runningClip;
            stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
        }

        return controller;
    }

    private static void FitVisualToCapsule(
        Transform physicsRoot,
        Transform visual,
        CapsuleCollider capsule)
    {
        Renderer[] renderers =
            visual.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        visual.localScale = Vector3.one * TargetVisualScale;

        Physics.SyncTransforms();

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float capsuleBottom =
            capsule.center.y - capsule.height * 0.5f;
        float boundsMinInRoot =
            physicsRoot.InverseTransformPoint(bounds.min).y;

        Vector3 localPosition = visual.localPosition;
        localPosition.y += capsuleBottom - boundsMinInRoot;
        visual.localPosition = localPosition;
    }

    private static void ConfigureAI(AIController ai)
    {
        SerializedObject serializedAI = new SerializedObject(ai);

        SetFloat(serializedAI, "forwardSpeed", 5f);
        SetFloat(serializedAI, "horizontalSpeed", 8f);
        SetFloat(serializedAI, "rotationSpeed", 2f);
        SetFloat(serializedAI, "minimumX", -7.5f);
        SetFloat(serializedAI, "maximumX", 7.5f);
        SetFloat(serializedAI, "respawnDelay", 1f);
        SetFloat(serializedAI, "respawnEffectDelay", 0.5f);
        SetFloat(serializedAI, "respawnEffectYOffset", -0.05f);
        SetFloat(serializedAI, "facingYawOffset", 0f);

        SerializedProperty respawnEffect =
            serializedAI.FindProperty("respawnEffectPrefab");
        if (respawnEffect != null)
        {
            respawnEffect.objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(RespawnEffectPath);
        }

        SetStringArray(
            serializedAI,
            "restartPrefixes",
            new[] { "Obstacle" });
        SetStringArray(
            serializedAI,
            "pushPrefixes",
            new[] { "Obstacle101" });

        serializedAI.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureSpawnerUses(GameObject prefab)
    {
        OpponentSpawner spawner =
            Object.FindFirstObjectByType<OpponentSpawner>();

        if (spawner == null)
        {
            Debug.LogWarning(
                "[HyperCasualOpponentSetup] OpponentSpawner was not found in the open scene.");
            return;
        }

        SerializedObject serializedSpawner =
            new SerializedObject(spawner);
        SerializedProperty prefabProperty =
            serializedSpawner.FindProperty("opponentPrefab");
        SerializedProperty yOffsetProperty =
            serializedSpawner.FindProperty("spawnYOffset");
        SerializedProperty zOffsetProperty =
            serializedSpawner.FindProperty("spawnZOffset");

        bool changed = false;

        if (prefabProperty != null &&
            prefabProperty.objectReferenceValue != prefab)
        {
            prefabProperty.objectReferenceValue = prefab;
            changed = true;
        }

        if (yOffsetProperty != null &&
            !Mathf.Approximately(yOffsetProperty.floatValue, 0f))
        {
            yOffsetProperty.floatValue = 0f;
            changed = true;
        }

        if (zOffsetProperty != null &&
            !Mathf.Approximately(zOffsetProperty.floatValue, -2.17f))
        {
            zOffsetProperty.floatValue = -2.17f;
            changed = true;
        }

        if (!changed)
            return;

        serializedSpawner.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(
            EditorSceneManager.GetActiveScene());

        Debug.Log(
            "[HyperCasualOpponentSetup] OpponentSpawner now uses the new character.");
    }

    private static void SetFloat(
        SerializedObject serializedObject,
        string propertyName,
        float value)
    {
        SerializedProperty property =
            serializedObject.FindProperty(propertyName);
        if (property != null)
            property.floatValue = value;
    }

    private static void SetStringArray(
        SerializedObject serializedObject,
        string propertyName,
        string[] values)
    {
        SerializedProperty property =
            serializedObject.FindProperty(propertyName);
        if (property == null)
            return;

        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).stringValue = values[i];
    }
}
