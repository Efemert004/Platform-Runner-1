#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PaintingDanceSetup
{
    private const string PaintingSceneName =
        "PaintingScenes";
    private const string PlayerName =
        "Characters@Running";
    private const string AnimationPath =
        "Assets/Animation/Hyper-Casual-Character@Hip Hop Dancing.fbx";
    private const string BackflipAnimationPath =
        "Assets/Animation/Hyper-Casual-Character@Backflip.fbx";
    private const string PlayerAvatarPath =
        "Assets/Animation/Player_Animation/Characters@Running.fbx";
    private const string ControllerPath =
        "Assets/Animation/Player_Animation/Dancing.controller";
    private const string ConfettiPrefabPath =
        "Assets/_Project/Runtime/Art/VFX/VFX_ConfettiBlastRainbow.prefab";
    private const string DanceStateName =
        "Hip Hop Dancing";
    private const string BackflipStateName =
        "Back Flip";
    private const string BackflipTrigger =
        "DoBackFlip";

    static PaintingDanceSetup()
    {
        EditorApplication.delayCall += TryAutomaticSetup;
    }

    [MenuItem("Platform Runner/Setup Painting Dance")]
    public static void SetupFromMenu()
    {
        Setup(true);
    }

    private static void TryAutomaticSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        if (SceneManager.GetActiveScene().name !=
            PaintingSceneName)
        {
            return;
        }

        Setup(false);
    }

    private static void Setup(bool showMessages)
    {
        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != PaintingSceneName)
        {
            if (showMessages)
            {
                EditorUtility.DisplayDialog(
                    "Painting Dance",
                    "Önce PaintingScenes sahnesini aç.",
                    "Tamam"
                );
            }

            return;
        }

        Avatar playerAvatar = FindPlayerAvatar();

        ConfigureAnimationImporter(
            AnimationPath,
            playerAvatar,
            true,
            true
        );
        ConfigureAnimationImporter(
            BackflipAnimationPath,
            playerAvatar,
            true,
            false
        );

        GameObject player = GameObject.Find(PlayerName);
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<
                AnimatorController>(
                ControllerPath
            );

        if (player == null || controller == null)
        {
            Debug.LogError(
                "[PaintingDanceSetup] Karakter veya " +
                "Dancing controller bulunamadı."
            );
            return;
        }

        Animator animator =
            player.GetComponent<Animator>();

        if (animator == null)
        {
            Debug.LogError(
                "[PaintingDanceSetup] Karakterde Animator yok."
            );
            return;
        }

        if (!ConfigureController(controller))
            return;

        bool changed =
            !animator.enabled ||
            animator.runtimeAnimatorController !=
                controller ||
            animator.applyRootMotion ||
            animator.cullingMode !=
                AnimatorCullingMode.AlwaysAnimate;

        animator.enabled = true;
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode =
            AnimatorCullingMode.AlwaysAnimate;

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            animator
        );
        EditorUtility.SetDirty(animator);

        WallPainter wallPainter =
            Object.FindFirstObjectByType<WallPainter>();

        if (wallPainter == null)
        {
            Debug.LogError(
                "[PaintingDanceSetup] WallPainter bulunamadı."
            );
            return;
        }

        SerializedObject painterObject =
            new SerializedObject(wallPainter);
        SerializedProperty animatorProperty =
            painterObject.FindProperty(
                "celebrationAnimator"
            );
        SerializedProperty triggerProperty =
            painterObject.FindProperty(
                "backFlipTrigger"
            );
        SerializedProperty thresholdProperty =
            painterObject.FindProperty(
                "completionThreshold"
            );
        SerializedProperty confettiProperty =
            painterObject.FindProperty(
                "confettiPrefab"
            );
        SerializedProperty fullThresholdProperty =
            painterObject.FindProperty(
                "fullCompletionThreshold"
            );
        SerializedProperty restartDelayProperty =
            painterObject.FindProperty(
                "restartButtonDelay"
            );
        SerializedProperty firstSceneProperty =
            painterObject.FindProperty(
                "firstSceneBuildIndex"
            );

        GameObject confettiPrefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                ConfettiPrefabPath
            );

        if (confettiPrefab == null)
        {
            Debug.LogError(
                "[PaintingDanceSetup] Confetti prefab bulunamadı."
            );
            return;
        }

        animatorProperty.objectReferenceValue = animator;
        triggerProperty.stringValue = BackflipTrigger;
        thresholdProperty.floatValue = 95f;
        confettiProperty.objectReferenceValue =
            confettiPrefab;
        fullThresholdProperty.floatValue = 99.95f;
        restartDelayProperty.floatValue = 2f;
        firstSceneProperty.intValue = 0;

        bool painterChanged =
            painterObject.ApplyModifiedProperties();

        EditorUtility.SetDirty(wallPainter);

        if (changed || painterChanged)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Selection.activeGameObject = player;

        Debug.Log(
            "[PaintingDanceSetup] Painting karakteri " +
            "dans + %95 backflip için bağlandı."
        );
    }

    private static Avatar FindPlayerAvatar()
    {
        Object[] playerAssets =
            AssetDatabase.LoadAllAssetsAtPath(
                PlayerAvatarPath
            );

        foreach (Object playerAsset in playerAssets)
        {
            if (playerAsset is not Avatar avatar)
                continue;

            return avatar;
        }

        return null;
    }

    private static void ConfigureAnimationImporter(
        string animationPath,
        Avatar playerAvatar,
        bool shouldLoop,
        bool usePlayerAvatar)
    {
        ModelImporter importer =
            AssetImporter.GetAtPath(animationPath)
                as ModelImporter;

        if (importer == null)
            return;

        ModelImporterClipAnimation[] clips =
            importer.clipAnimations;

        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;

        bool changed =
            usePlayerAvatar &&
            playerAvatar != null &&
            (importer.avatarSetup !=
                ModelImporterAvatarSetup.CopyFromOther ||
             importer.sourceAvatar != playerAvatar);

        if (usePlayerAvatar && playerAvatar != null)
        {
            importer.avatarSetup =
                ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = playerAvatar;
        }
        else if (!usePlayerAvatar &&
                 importer.avatarSetup !=
                    ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importer.avatarSetup =
                ModelImporterAvatarSetup.CreateFromThisModel;
            importer.sourceAvatar = null;
            changed = true;
        }

        foreach (ModelImporterClipAnimation clip in clips)
        {
            if (clip.loopTime == shouldLoop)
                continue;

            clip.loopTime = shouldLoop;
            changed = true;
        }

        if (!changed)
            return;

        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static bool ConfigureController(
        AnimatorController controller)
    {
        AnimationClip danceClip =
            FindAnimationClip(AnimationPath);
        AnimationClip backflipClip =
            FindAnimationClip(BackflipAnimationPath);

        if (danceClip == null || backflipClip == null)
        {
            Debug.LogError(
                "[PaintingDanceSetup] Dans veya backflip " +
                "AnimationClip bulunamadı."
            );
            return false;
        }

        bool hasTrigger = false;

        foreach (
            AnimatorControllerParameter parameter
            in controller.parameters)
        {
            if (parameter.name == BackflipTrigger &&
                parameter.type ==
                    AnimatorControllerParameterType.Trigger)
            {
                hasTrigger = true;
                break;
            }
        }

        if (!hasTrigger)
        {
            controller.AddParameter(
                BackflipTrigger,
                AnimatorControllerParameterType.Trigger
            );
        }

        AnimatorStateMachine stateMachine =
            controller.layers[0].stateMachine;

        AnimatorState danceState =
            FindOrCreateState(
                stateMachine,
                DanceStateName,
                new Vector3(360f, 260f, 0f)
            );
        danceState.motion = danceClip;
        danceState.speed = 1f;

        AnimatorState backflipState =
            FindOrCreateState(
                stateMachine,
                BackflipStateName,
                new Vector3(620f, 260f, 0f)
            );
        backflipState.motion = backflipClip;
        backflipState.speed = 1f;

        stateMachine.defaultState = danceState;

        AnimatorStateTransition toBackflip =
            FindAnyStateTransition(
                stateMachine,
                backflipState
            );

        if (toBackflip == null)
        {
            toBackflip =
                stateMachine.AddAnyStateTransition(
                    backflipState
                );
        }

        toBackflip.hasExitTime = false;
        toBackflip.duration = 0.05f;
        toBackflip.canTransitionToSelf = false;

        if (!HasCondition(
                toBackflip,
                BackflipTrigger))
        {
            toBackflip.AddCondition(
                AnimatorConditionMode.If,
                0f,
                BackflipTrigger
            );
        }

        AnimatorStateTransition toDance =
            FindStateTransition(
                backflipState,
                danceState
            );

        if (toDance == null)
        {
            toDance =
                backflipState.AddTransition(danceState);
        }

        toDance.hasExitTime = true;
        toDance.exitTime = 2f;
        toDance.duration = 0.1f;

        EditorUtility.SetDirty(danceState);
        EditorUtility.SetDirty(backflipState);
        EditorUtility.SetDirty(stateMachine);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        return true;
    }

    private static AnimationClip FindAnimationClip(
        string path)
    {
        Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(path);

        foreach (Object asset in assets)
        {
            if (asset is AnimationClip clip &&
                !clip.name.StartsWith("__preview__"))
            {
                return clip;
            }
        }

        return null;
    }

    private static AnimatorState FindOrCreateState(
        AnimatorStateMachine stateMachine,
        string stateName,
        Vector3 position)
    {
        foreach (
            ChildAnimatorState child
            in stateMachine.states)
        {
            if (child.state.name == stateName)
                return child.state;
        }

        return stateMachine.AddState(
            stateName,
            position
        );
    }

    private static AnimatorStateTransition
        FindAnyStateTransition(
            AnimatorStateMachine stateMachine,
            AnimatorState destination)
    {
        foreach (
            AnimatorStateTransition transition
            in stateMachine.anyStateTransitions)
        {
            if (transition.destinationState ==
                destination)
            {
                return transition;
            }
        }

        return null;
    }

    private static AnimatorStateTransition
        FindStateTransition(
            AnimatorState source,
            AnimatorState destination)
    {
        foreach (
            AnimatorStateTransition transition
            in source.transitions)
        {
            if (transition.destinationState ==
                destination)
            {
                return transition;
            }
        }

        return null;
    }

    private static bool HasCondition(
        AnimatorStateTransition transition,
        string parameterName)
    {
        foreach (
            AnimatorCondition condition
            in transition.conditions)
        {
            if (condition.parameter ==
                parameterName)
            {
                return true;
            }
        }

        return false;
    }
}
#endif
