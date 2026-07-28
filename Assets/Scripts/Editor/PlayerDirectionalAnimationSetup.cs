using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Adds the Mixamo Run Forward Arc Right clip to PlayerAnim as a directional
/// 1D Blend Tree. The same clip is mirrored for left steering, while the
/// original player run remains at the centre.
/// </summary>
[InitializeOnLoad]
public static class PlayerDirectionalAnimationSetup
{
    private const string ControllerPath =
        "Assets/Animation/Player_Animation/PlayerAnim.controller";
    private const string StraightRunPath =
        "Assets/Animation/Player_Animation/Characters@Running.fbx";
    private const string ArcRunPath =
        "Assets/Animation/Player_Animation/Hyper-Casual-Character@Run Forward Arc Right.fbx";
    private const string ParameterName = "Horizontal";
    private const string BlendTreeName = "Player Directional Run";

    static PlayerDirectionalAnimationSetup()
    {
        EditorApplication.delayCall += TrySetup;
    }

    [MenuItem("Platform Runner/Setup Player Directional Animation")]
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
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimationClip straightRun = FindClip(StraightRunPath, "Running");
        AnimationClip arcRun =
            FindClip(ArcRunPath, "Run Forward Arc Right");

        if (controller == null || straightRun == null || arcRun == null)
        {
            Debug.LogWarning(
                "[PlayerDirectionalAnimationSetup] Controller or animation clip is missing.");
            return;
        }

        EnsureFloatParameter(controller);

        AnimatorStateMachine stateMachine =
            controller.layers[0].stateMachine;
        AnimatorState runningState = stateMachine.defaultState;

        if (runningState == null)
        {
            runningState = stateMachine.AddState("Directional Running");
            stateMachine.defaultState = runningState;
        }

        BlendTree blendTree =
            runningState.motion as BlendTree;

        if (blendTree == null || blendTree.name != BlendTreeName)
        {
            blendTree = new BlendTree
            {
                name = BlendTreeName,
                blendType = BlendTreeType.Simple1D,
                blendParameter = ParameterName,
                useAutomaticThresholds = false
            };

            AssetDatabase.AddObjectToAsset(blendTree, controller);
        }

        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = ParameterName;
        blendTree.useAutomaticThresholds = false;
        blendTree.children = new[]
        {
            CreateChild(arcRun, -1f, true),
            CreateChild(straightRun, 0f, false),
            CreateChild(arcRun, 1f, false)
        };

        runningState.name = "Directional Running";
        runningState.motion = blendTree;

        EditorUtility.SetDirty(blendTree);
        EditorUtility.SetDirty(runningState);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        Debug.Log(
            "[PlayerDirectionalAnimationSetup] Player directional Blend Tree is ready.");
    }

    private static AnimationClip FindClip(
        string assetPath,
        string preferredName)
    {
        AnimationClip[] clips = AssetDatabase
            .LoadAllAssetsAtPath(assetPath)
            .OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__preview__"))
            .ToArray();

        return clips.FirstOrDefault(clip => clip.name == preferredName)
               ?? clips.FirstOrDefault();
    }

    private static void EnsureFloatParameter(
        AnimatorController controller)
    {
        bool exists = controller.parameters.Any(
            parameter =>
                parameter.name == ParameterName &&
                parameter.type == AnimatorControllerParameterType.Float);

        if (!exists)
            controller.AddParameter(
                ParameterName,
                AnimatorControllerParameterType.Float);
    }

    private static ChildMotion CreateChild(
        Motion motion,
        float threshold,
        bool mirror)
    {
        return new ChildMotion
        {
            motion = motion,
            threshold = threshold,
            timeScale = 1f,
            cycleOffset = 0f,
            directBlendParameter = ParameterName,
            mirror = mirror
        };
    }
}
