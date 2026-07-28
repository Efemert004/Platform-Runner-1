using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates the flat directional-push platform and places one in the open course.
/// Re-running is safe: an existing platform or old rotating-platform instance is reused.
/// </summary>
[InitializeOnLoad]
public static class DirectionalPushPlatformSetup
{
    private const string PrefabPath =
        "Assets/Prefabs/Obstacles/DirectionalPushPlatform.prefab";
    private const string MaterialPath =
        "Assets/Material/Obstacle/mavi.mat";

    static DirectionalPushPlatformSetup()
    {
        EditorApplication.delayCall += TrySetup;
    }

    [MenuItem("Platform Runner/Setup Directional Push Platform")]
    public static void SetupFromMenu()
    {
        Setup();
    }

    private static void TrySetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            return;
        }

        Setup();
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.delayCall += TrySetup;
    }

    private static void Setup()
    {
        GameObject prefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        if (prefab == null)
            prefab = CreatePrefab();

        if (prefab != null)
            EnsureCourseInstance(prefab);
    }

    private static GameObject CreatePrefab()
    {
        GameObject platform =
            GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = "DirectionalPushPlatform";
        platform.transform.localScale =
            new Vector3(14f, 0.5f, 12f);

        Rigidbody body = platform.AddComponent<Rigidbody>();
        body.useGravity = false;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode =
            CollisionDetectionMode.ContinuousSpeculative;

        DirectionalPushPlatform pushPlatform =
            platform.AddComponent<DirectionalPushPlatform>();
        pushPlatform.Configure(
            DirectionalPushPlatform.PushDirection.Right,
            3f);

        ObstacleResponseMarker responseMarker =
            platform.AddComponent<ObstacleResponseMarker>();
        responseMarker.Configure(ObstacleResponse.Push);

        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        MeshRenderer renderer = platform.GetComponent<MeshRenderer>();
        if (material != null && renderer != null)
            renderer.sharedMaterial = material;

        GameObject saved =
            PrefabUtility.SaveAsPrefabAsset(platform, PrefabPath);
        Object.DestroyImmediate(platform);

        if (saved == null)
        {
            Debug.LogError(
                "[DirectionalPushPlatformSetup] Could not create the prefab.");
            return null;
        }

        AssetDatabase.SaveAssets();
        Debug.Log(
            "[DirectionalPushPlatformSetup] Created " + PrefabPath);
        return saved;
    }

    private static void EnsureCourseInstance(GameObject prefab)
    {
        DirectionalPushPlatform existing =
            Object.FindFirstObjectByType<DirectionalPushPlatform>();

        if (existing != null)
            return;

        Vector3 placement = new Vector3(0f, 0.35f, 150f);
        Transform placementParent = null;

        // Preserve the position if the earlier rotating version already reached the scene.
        GameObject oldPlatform = GameObject.Find("RotatingPlatform");
        if (oldPlatform != null)
        {
            placement = oldPlatform.transform.position;
            placementParent = oldPlatform.transform.parent;
            Undo.DestroyObjectImmediate(oldPlatform);
        }

        GameObject instance =
            (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = "DirectionalPushPlatform";

        if (placementParent == null)
        {
            GameObject obstacleParent = GameObject.Find("Obstacle");
            if (obstacleParent != null)
                placementParent = obstacleParent.transform;
        }

        if (placementParent != null)
            instance.transform.SetParent(placementParent, true);

        // Free section between the obstacle around Z=123 and the finish approach.
        instance.transform.position = placement;
        instance.transform.rotation = Quaternion.identity;

        Undo.RegisterCreatedObjectUndo(
            instance,
            "Create Directional Push Platform");
        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(
            EditorSceneManager.GetActiveScene());

        Debug.Log(
            "[DirectionalPushPlatformSetup] The stationary push platform is ready.");
    }
}
