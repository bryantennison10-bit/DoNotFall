#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// ============================================================
// Automatically runs on compile and via Tools > Setup Clean Character Animations
// Generates a lightweight, bug-free Animator Controller for DoNotFall
// that seamlessly loops Idle, Walk/Run, Jump, and Fall animations.
// ============================================================
public class CharacterAnimationSetup : MonoBehaviour
{
    [InitializeOnLoadMethod]
    [MenuItem("Tools/Setup Clean Character Animations")]
    public static void GenerateController()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string controllerPath = "Assets/Resources/DoNotFall_Character.controller";

        // Load animation clips
        AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Minimo/Character/Animations/Anims/MoveIdleLeft.anim");
        AnimationClip runClip  = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Minimo/Character/Animations/Anims/MoveRun.anim");
        AnimationClip jumpClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Minimo/Character/Animations/Anims/JumpLeft.anim");
        AnimationClip fallClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Minimo/Character/Animations/Anims/Fall.anim");

        if (idleClip == null || runClip == null)
        {
            return;
        }

        // Create Animator Controller
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        // Add parameters
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

        // Root state machine
        AnimatorStateMachine rootStateMachine = controller.layers[0].stateMachine;

        // States
        AnimatorState idleState = rootStateMachine.AddState("Idle");
        idleState.motion = idleClip;

        AnimatorState runState = rootStateMachine.AddState("Run");
        runState.motion = runClip;

        AnimatorState jumpState = rootStateMachine.AddState("Jump");
        jumpState.motion = jumpClip;

        AnimatorState fallState = rootStateMachine.AddState("Fall");
        fallState.motion = fallClip;

        rootStateMachine.defaultState = idleState;

        // Transitions: Idle -> Run
        var idleToRun = idleState.AddTransition(runState);
        idleToRun.hasExitTime = false;
        idleToRun.duration = 0.15f;
        idleToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        // Transitions: Run -> Idle
        var runToIdle = runState.AddTransition(idleState);
        runToIdle.hasExitTime = false;
        runToIdle.duration = 0.15f;
        runToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // AnyState -> Jump
        var anyToJump = rootStateMachine.AddAnyStateTransition(jumpState);
        anyToJump.hasExitTime = false;
        anyToJump.duration = 0.1f;
        anyToJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");

        // Jump -> Idle / Run after landing
        var jumpToIdle = jumpState.AddTransition(idleState);
        jumpToIdle.hasExitTime = false;
        jumpToIdle.duration = 0.15f;
        jumpToIdle.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        jumpToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        var jumpToRun = jumpState.AddTransition(runState);
        jumpToRun.hasExitTime = false;
        jumpToRun.duration = 0.15f;
        jumpToRun.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        jumpToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        // AnyState -> Fall (when in air and not jumping)
        var anyToFall = rootStateMachine.AddAnyStateTransition(fallState);
        anyToFall.hasExitTime = false;
        anyToFall.duration = 0.2f;
        anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");

        // Fall -> Idle / Run when grounded
        var fallToIdle = fallState.AddTransition(idleState);
        fallToIdle.hasExitTime = false;
        fallToIdle.duration = 0.15f;
        fallToIdle.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        fallToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        var fallToRun = fallState.AddTransition(runState);
        fallToRun.hasExitTime = false;
        fallToRun.duration = 0.15f;
        fallToRun.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        fallToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AssetDatabase.SaveAssets();

        // Also assign to Character-01 prefab
        string charPrefabPath = "Assets/Minimo/Character/SavedPrefabs/Characters/Default/Character-01.prefab";
        GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(charPrefabPath);
        if (charPrefab != null)
        {
            Animator a = charPrefab.GetComponentInChildren<Animator>();
            if (a != null)
            {
                a.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(charPrefab);
            }
        }

        // Assign to player in active scene
        PlayerMovement player = Object.FindObjectOfType<PlayerMovement>();
        if (player != null)
        {
            Animator anim = player.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.runtimeAnimatorController = controller;
                EditorUtility.SetDirty(anim);
            }
        }

        Debug.Log("[AnimSetup] Successfully auto-generated and assigned DoNotFall_Character.controller!");
    }
}
#endif
