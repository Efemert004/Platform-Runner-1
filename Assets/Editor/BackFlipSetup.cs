using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// One-click: wire a "back flip x2" celebration into Dancing.controller.
/// Ensures a DoBackFlip trigger, two Back Flip states (so the clip plays twice), and the
/// chain: Any State → Back Flip → Back Flip 2 → back to the dance. Re-runnable: it rebuilds
/// the flip transitions each time, so an earlier one-flip setup is corrected.
/// WallPainter fires the DoBackFlip trigger when the wall is (almost) fully painted.
/// Menu: Platform Runner ▸ Setup Back Flip (x2).
/// </summary>
public static class BackFlipSetup
{
    private const string ControllerPath = "Assets/Animation/Player_Animation/Dancing.controller";
    private const string BackflipFbxPath = "Assets/Animation/Hyper-Casual-Character@Backflip.fbx";
    private const string Trigger = "DoBackFlip";
    private const string Flip1Name = "Back Flip";
    private const string Flip2Name = "Back Flip 2";

    [MenuItem("Platform Runner/Setup Back Flip (x2)")]
    public static void Setup()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError("[BackFlipSetup] Dancing.controller not found at " + ControllerPath);
            return;
        }

        AnimationClip flip = FindClip(BackflipFbxPath);
        if (flip == null)
        {
            Debug.LogError("[BackFlipSetup] No AnimationClip found in " + BackflipFbxPath);
            return;
        }

        EnsureTrigger(controller, Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState dance = FindState(sm, "Dancing")
                              ?? FindState(sm, "Hip Hop Dancing")
                              ?? sm.defaultState;

        // Both flip states use the SAME clip → the flip plays twice in a row.
        AnimatorState flip1 = FindState(sm, Flip1Name) ?? sm.AddState(Flip1Name, new Vector3(320f, -40f, 0f));
        flip1.motion = flip;
        AnimatorState flip2 = FindState(sm, Flip2Name) ?? sm.AddState(Flip2Name, new Vector3(580f, -40f, 0f));
        flip2.motion = flip;

        // Rebuild the chain cleanly (remove any stale outgoing/incoming transitions first).
        ClearOutgoing(flip1);
        ClearOutgoing(flip2);
        RemoveTransitionsTo(sm, flip1);
        RemoveTransitionsTo(sm, flip2);

        // Enter on the trigger, from anywhere, immediately.
        AnimatorStateTransition enter = sm.AddAnyStateTransition(flip1);
        enter.AddCondition(AnimatorConditionMode.If, 0f, Trigger);
        enter.hasExitTime = false;
        enter.duration = 0.08f;
        enter.canTransitionToSelf = false;

        // First flip → second flip at the end of the clip.
        AnimatorStateTransition chain = flip1.AddTransition(flip2);
        chain.hasExitTime = true;
        chain.exitTime = 0.98f;
        chain.duration = 0.02f;

        // After the second flip, return to the dance (or default state).
        if (dance != null && dance != flip1 && dance != flip2)
        {
            AnimatorStateTransition back = flip2.AddTransition(dance);
            back.hasExitTime = true;
            back.exitTime = 0.98f;
            back.duration = 0.1f;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("[BackFlipSetup] Done: Back Flip + Back Flip 2 chained (plays twice) with DoBackFlip trigger. " +
                  "Ensure WallPainter ▸ Celebration Animator points at the player's Animator.");
    }

    private static AnimationClip FindClip(string fbxPath)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            if (o is AnimationClip c && !c.name.StartsWith("__preview"))
                return c;
        return null;
    }

    private static void EnsureTrigger(AnimatorController controller, string name)
    {
        foreach (AnimatorControllerParameter p in controller.parameters)
            if (p.name == name)
                return;
        controller.AddParameter(name, AnimatorControllerParameterType.Trigger);
    }

    private static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        foreach (ChildAnimatorState s in sm.states)
            if (s.state.name == name)
                return s.state;
        return null;
    }

    private static void ClearOutgoing(AnimatorState state)
    {
        foreach (AnimatorStateTransition t in state.transitions)
            state.RemoveTransition(t);
    }

    // Remove any state→state or AnyState→state transitions whose destination is 'target'.
    private static void RemoveTransitionsTo(AnimatorStateMachine sm, AnimatorState target)
    {
        foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            if (t.destinationState == target)
                sm.RemoveAnyStateTransition(t);

        foreach (ChildAnimatorState cs in sm.states)
        {
            var toRemove = new List<AnimatorStateTransition>();
            foreach (AnimatorStateTransition t in cs.state.transitions)
                if (t.destinationState == target)
                    toRemove.Add(t);
            foreach (AnimatorStateTransition t in toRemove)
                cs.state.RemoveTransition(t);
        }
    }
}
