using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

/// <summary>
/// Creates walk/idle humanoid animations and an AnimatorController for NPC pedestrians.
/// Menu: PickpoketVR > Build NPC Animations
/// </summary>
public static class NPCAnimationBuilder
{
    [MenuItem("PickpoketVR/Build NPC Animations")]
    public static void Build()
    {
        // Ensure folder exists
        if (!AssetDatabase.IsValidFolder("Assets/Animations"))
            AssetDatabase.CreateFolder("Assets", "Animations");

        var walkClip = CreateWalkClip();
        var idleClip = CreateIdleClip();
        var controller = CreateController(idleClip, walkClip);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[NPCAnimationBuilder] Animations and controller created.");
    }

    static AnimationClip CreateWalkClip()
    {
        var clip = new AnimationClip();
        clip.name = "NPC_Walk";
        clip.legacy = false;

        // Settings for humanoid
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.loopBlend = true;

        float dur = 0.8f; // walk cycle duration

        // ── Hips bob (Root body Y) ──
        AddMuscle(clip, "RootT.y", dur, new Keyframe[] {
            new Keyframe(0f, 0f),
            new Keyframe(dur * 0.25f, 0.01f),
            new Keyframe(dur * 0.5f, 0f),
            new Keyframe(dur * 0.75f, 0.01f),
            new Keyframe(dur, 0f),
        });

        // ── Left leg ──
        // Upper leg front-back (Left Upper Leg Front-Back)
        AddMuscle(clip, "Left Upper Leg Front-Back", dur, new Keyframe[] {
            new Keyframe(0f, 0.4f),
            new Keyframe(dur * 0.5f, -0.4f),
            new Keyframe(dur, 0.4f),
        });
        // Left lower leg
        AddMuscle(clip, "Left Lower Leg Stretch", dur, new Keyframe[] {
            new Keyframe(0f, 0.1f),
            new Keyframe(dur * 0.25f, 0.5f),
            new Keyframe(dur * 0.5f, 0.1f),
            new Keyframe(dur * 0.75f, 0.0f),
            new Keyframe(dur, 0.1f),
        });

        // ── Right leg (opposite phase) ──
        AddMuscle(clip, "Right Upper Leg Front-Back", dur, new Keyframe[] {
            new Keyframe(0f, -0.4f),
            new Keyframe(dur * 0.5f, 0.4f),
            new Keyframe(dur, -0.4f),
        });
        AddMuscle(clip, "Right Lower Leg Stretch", dur, new Keyframe[] {
            new Keyframe(0f, 0.1f),
            new Keyframe(dur * 0.25f, 0.0f),
            new Keyframe(dur * 0.5f, 0.1f),
            new Keyframe(dur * 0.75f, 0.5f),
            new Keyframe(dur, 0.1f),
        });

        // ── Arms swing (opposite to legs) ──
        AddMuscle(clip, "Left Arm Down-Up", dur, new Keyframe[] {
            new Keyframe(0f, -0.6f),
            new Keyframe(dur, -0.6f),
        });
        AddMuscle(clip, "Right Arm Down-Up", dur, new Keyframe[] {
            new Keyframe(0f, -0.6f),
            new Keyframe(dur, -0.6f),
        });
        AddMuscle(clip, "Left Arm Front-Back", dur, new Keyframe[] {
            new Keyframe(0f, -0.25f),
            new Keyframe(dur * 0.5f, 0.25f),
            new Keyframe(dur, -0.25f),
        });
        AddMuscle(clip, "Right Arm Front-Back", dur, new Keyframe[] {
            new Keyframe(0f, 0.25f),
            new Keyframe(dur * 0.5f, -0.25f),
            new Keyframe(dur, 0.25f),
        });

        // ── Forearm bend ──
        AddMuscle(clip, "Left Forearm Stretch", dur, new Keyframe[] {
            new Keyframe(0f, 0.3f),
            new Keyframe(dur, 0.3f),
        });
        AddMuscle(clip, "Right Forearm Stretch", dur, new Keyframe[] {
            new Keyframe(0f, 0.3f),
            new Keyframe(dur, 0.3f),
        });

        // ── Slight spine twist ──
        AddMuscle(clip, "Spine Front-Back", dur, new Keyframe[] {
            new Keyframe(0f, 0.05f),
            new Keyframe(dur, 0.05f),
        });
        AddMuscle(clip, "Spine Left-Right", dur, new Keyframe[] {
            new Keyframe(0f, -0.03f),
            new Keyframe(dur * 0.5f, 0.03f),
            new Keyframe(dur, -0.03f),
        });

        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, "Assets/Animations/NPC_Walk.anim");
        return clip;
    }

    static AnimationClip CreateIdleClip()
    {
        var clip = new AnimationClip();
        clip.name = "NPC_Idle";
        clip.legacy = false;

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.loopBlend = true;

        float dur = 2f; // slow breathing cycle

        // Arms down at sides
        AddMuscle(clip, "Left Arm Down-Up", dur, new Keyframe[] {
            new Keyframe(0f, -0.7f),
            new Keyframe(dur, -0.7f),
        });
        AddMuscle(clip, "Right Arm Down-Up", dur, new Keyframe[] {
            new Keyframe(0f, -0.7f),
            new Keyframe(dur, -0.7f),
        });
        AddMuscle(clip, "Left Forearm Stretch", dur, new Keyframe[] {
            new Keyframe(0f, 0.2f),
            new Keyframe(dur, 0.2f),
        });
        AddMuscle(clip, "Right Forearm Stretch", dur, new Keyframe[] {
            new Keyframe(0f, 0.2f),
            new Keyframe(dur, 0.2f),
        });

        // Slight breathing - spine
        AddMuscle(clip, "Spine Front-Back", dur, new Keyframe[] {
            new Keyframe(0f, 0.02f),
            new Keyframe(dur * 0.5f, 0.04f),
            new Keyframe(dur, 0.02f),
        });

        // Subtle hip sway
        AddMuscle(clip, "RootT.y", dur, new Keyframe[] {
            new Keyframe(0f, 0f),
            new Keyframe(dur * 0.5f, 0.005f),
            new Keyframe(dur, 0f),
        });

        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, "Assets/Animations/NPC_Idle.anim");
        return clip;
    }

    static AnimatorController CreateController(AnimationClip idle, AnimationClip walk)
    {
        var controller = AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/NPC_Controller.controller");

        // Add speed parameter
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        var rootStateMachine = controller.layers[0].stateMachine;

        // Idle state (default)
        var idleState = rootStateMachine.AddState("Idle");
        idleState.motion = idle;

        // Walk state
        var walkState = rootStateMachine.AddState("Walk");
        walkState.motion = walk;
        walkState.speedParameterActive = true;
        walkState.speedParameter = "Speed";

        // Transitions
        var toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        toWalk.duration = 0.2f;
        toWalk.hasExitTime = false;

        var toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        toIdle.duration = 0.2f;
        toIdle.hasExitTime = false;

        return controller;
    }

    static void AddMuscle(AnimationClip clip, string muscleName, float duration, Keyframe[] keys)
    {
        var curve = new AnimationCurve(keys);
        // Smooth all keyframe tangents
        for (int i = 0; i < curve.keys.Length; i++)
            curve.SmoothTangents(i, 0f);

        var binding = new EditorCurveBinding();
        binding.path = "";
        binding.type = typeof(Animator);
        binding.propertyName = muscleName;

        AnimationUtility.SetEditorCurve(clip, binding, curve);
    }
}
