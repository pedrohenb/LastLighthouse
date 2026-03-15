using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;

public static class KeeperAnimControllerBuilder
{
    const string ControllerPath = "Assets/Art/Models/Characters/Controllers/Keeper_Ctrl.controller";
    const string MaskPath = "Assets/Art/Models/Characters/Controllers/Keeper_UpperBody.mask";
    const string AnimFolder = "Assets/Art/Models/Characters/Animations";
    const string ModelPath = "Assets/Art/Models/Characters/Rigs/keeper__rig.fbx";

    [MenuItem("Tools/Last Lighthouse/Build Keeper Animator Controller")]
    public static void Build()
    {
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        // --- Parameters ---
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsNight", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("HasWeapon", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsWorking", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsCleaning", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("MeleeSwing", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("MeleeCombo", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Recoil", AnimatorControllerParameterType.Trigger);

        // ===================== BASE LAYER (locomotion) =====================
        var rootLayer = ctrl.layers[0];
        var sm = rootLayer.stateMachine;

        var idleDay    = AddState(sm, "Idle_Day",    FindClip("keeper_idle_day"), true);
        var idleNight  = AddState(sm, "Idle_Night",  FindClip("keeper_idle_night"));
        var walk       = AddState(sm, "Walk",        FindClip("keeper_walk"));
        var runEmpty   = AddState(sm, "Run_Empty",   FindClip("keeper_run_empty"));
        var runWeapon  = AddState(sm, "Run_Weapon",  FindClip("keeper_run_weapon"));
        var working    = AddState(sm, "Working",     FindClip("keeper_working"));
        var cleaning   = AddState(sm, "Cleaning",    FindClip("keeper_cleaning"));

        AnimatorStateTransition t;

        // IDLE DAY
        t = idleDay.AddTransition(idleNight);
        t.AddCondition(AnimatorConditionMode.If, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.25f;

        t = idleDay.AddTransition(walk);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
        t.hasExitTime = false; t.duration = 0.15f;

        t = idleDay.AddTransition(runEmpty);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.15f;

        t = idleDay.AddTransition(runWeapon);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        t.AddCondition(AnimatorConditionMode.If, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.15f;

        // IDLE NIGHT
        t = idleNight.AddTransition(idleDay);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.25f;

        t = idleNight.AddTransition(runEmpty);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.15f;

        t = idleNight.AddTransition(runWeapon);
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.15f;

        // WALK
        t = walk.AddTransition(idleDay);
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.15f;

        t = walk.AddTransition(idleNight);
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.15f;

        t = walk.AddTransition(runEmpty);
        t.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.15f;

        t = walk.AddTransition(runWeapon);
        t.AddCondition(AnimatorConditionMode.If, 0, "IsRunning");
        t.AddCondition(AnimatorConditionMode.If, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.15f;

        // RUN EMPTY
        t = runEmpty.AddTransition(idleDay);
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.15f;

        t = runEmpty.AddTransition(idleNight);
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.15f;

        t = runEmpty.AddTransition(walk);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.hasExitTime = false; t.duration = 0.15f;

        t = runEmpty.AddTransition(runWeapon);
        t.AddCondition(AnimatorConditionMode.If, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.1f;

        // RUN WEAPON
        t = runWeapon.AddTransition(idleDay);
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.15f;

        t = runWeapon.AddTransition(idleNight);
        t.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "IsNight");
        t.hasExitTime = false; t.duration = 0.15f;

        t = runWeapon.AddTransition(walk);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRunning");
        t.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        t.hasExitTime = false; t.duration = 0.15f;

        t = runWeapon.AddTransition(runEmpty);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "HasWeapon");
        t.hasExitTime = false; t.duration = 0.1f;

        // ANY STATE → ACTION
        t = sm.AddAnyStateTransition(working);
        t.AddCondition(AnimatorConditionMode.If, 0, "IsWorking");
        t.hasExitTime = false; t.duration = 0.15f;
        t.canTransitionToSelf = false;

        t = sm.AddAnyStateTransition(cleaning);
        t.AddCondition(AnimatorConditionMode.If, 0, "IsCleaning");
        t.hasExitTime = false; t.duration = 0.15f;
        t.canTransitionToSelf = false;

        t = working.AddTransition(idleDay);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsWorking");
        t.hasExitTime = false; t.duration = 0.2f;

        t = cleaning.AddTransition(idleDay);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCleaning");
        t.hasExitTime = false; t.duration = 0.2f;

        // ===================== UPPER BODY LAYER (combat) =====================
        var mask = BuildUpperBodyMask();

        ctrl.AddLayer("UpperBody_Combat");
        var layers = ctrl.layers;
        var combatLayer = layers[1];
        combatLayer.defaultWeight = 1f;
        combatLayer.avatarMask = mask;
        combatLayer.blendingMode = AnimatorLayerBlendingMode.Override;
        ctrl.layers = layers;

        var combatSM = combatLayer.stateMachine;

        var empty = combatSM.AddState("Empty");
        combatSM.defaultState = empty;

        var swing1 = AddState(combatSM, "Swing1", FindClip("keeper_melee_swing_01"));
        var swing2 = AddState(combatSM, "Swing2", FindClip("keeper_melee_swing_02"));
        var recoil = AddState(combatSM, "Recoil", FindClip("keeper_recoil"));

        // Empty → Swing1 (on trigger)
        t = empty.AddTransition(swing1);
        t.AddCondition(AnimatorConditionMode.If, 0, "MeleeSwing");
        t.hasExitTime = false;
        t.duration = 0.05f;

        // Swing1 → Swing2 (combo trigger, near end of clip)
        t = swing1.AddTransition(swing2);
        t.AddCondition(AnimatorConditionMode.If, 0, "MeleeCombo");
        t.hasExitTime = false;
        t.duration = 0.08f;

        // Swing1 → Empty (no combo, exit time)
        t = swing1.AddTransition(empty);
        t.hasExitTime = true;
        t.exitTime = 0.9f;
        t.hasFixedDuration = true;
        t.duration = 0.15f;

        // Swing2 → Empty (exit time)
        t = swing2.AddTransition(empty);
        t.hasExitTime = true;
        t.exitTime = 0.9f;
        t.hasFixedDuration = true;
        t.duration = 0.15f;

        // Any → Recoil
        t = combatSM.AddAnyStateTransition(recoil);
        t.AddCondition(AnimatorConditionMode.If, 0, "Recoil");
        t.hasExitTime = false;
        t.duration = 0.05f;
        t.canTransitionToSelf = false;

        // Recoil → Empty (exit time)
        t = recoil.AddTransition(empty);
        t.hasExitTime = true;
        t.exitTime = 0.85f;
        t.hasFixedDuration = true;
        t.duration = 0.15f;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log($"[KeeperAnimControllerBuilder] Built controller with {ctrl.layers.Length} layers at {ControllerPath}");
    }

    static AvatarMask BuildUpperBodyMask()
    {
        var mask = new AvatarMask();

        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);

        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogWarning($"[KeeperAnimControllerBuilder] Model not found at {ModelPath}, creating mask without transforms");
            AssetDatabase.CreateAsset(mask, MaskPath);
            return mask;
        }

        var paths = new List<string>();
        CollectTransformPaths(model.transform, "", paths);

        mask.transformCount = paths.Count;
        for (int i = 0; i < paths.Count; i++)
        {
            mask.SetTransformPath(i, paths[i]);
            mask.SetTransformActive(i, IsUpperBody(paths[i]));
        }

        AssetDatabase.CreateAsset(mask, MaskPath);
        return mask;
    }

    static void CollectTransformPaths(Transform t, string parentPath, List<string> paths)
    {
        string path = string.IsNullOrEmpty(parentPath) ? "" : parentPath;
        paths.Add(path);

        for (int i = 0; i < t.childCount; i++)
        {
            var child = t.GetChild(i);
            string childPath = string.IsNullOrEmpty(path) ? child.name : path + "/" + child.name;
            CollectTransformPathsChild(child, childPath, paths);
        }
    }

    static void CollectTransformPathsChild(Transform t, string path, List<string> paths)
    {
        paths.Add(path);
        for (int i = 0; i < t.childCount; i++)
        {
            var child = t.GetChild(i);
            CollectTransformPathsChild(child, path + "/" + child.name, paths);
        }
    }

    static bool IsUpperBody(string path)
    {
        if (string.IsNullOrEmpty(path)) return false;

        string upper = path.ToUpperInvariant();

        if (upper.Contains("SPINE") || upper.Contains("CHEST") ||
            upper.Contains("HEAD") || upper.Contains("ARM") ||
            upper.Contains("HAND") || upper.Contains("SHOULDER") ||
            upper.Contains("NECK") || upper.Contains("CLAVICLE"))
            return true;

        if (upper.Contains("LEG") || upper.Contains("FOOT") ||
            upper.Contains("TOE") || upper.Contains("HIP"))
            return false;

        return false;
    }

    // --- Utilities ---

    static AnimationClip FindClip(string clipName)
    {
        string fbxPath = $"{AnimFolder}/{clipName}.fbx";
        var objs = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        if (objs != null)
        {
            foreach (var obj in objs)
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
        }

        string[] guids = AssetDatabase.FindAssets($"{clipName} t:AnimationClip", new[] { AnimFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
        }

        Debug.LogWarning($"[KeeperAnimControllerBuilder] Clip not found: {clipName}");
        return null;
    }

    static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, bool isDefault = false)
    {
        var state = sm.AddState(name);
        state.motion = clip;
        if (isDefault) sm.defaultState = state;
        return state;
    }
}
