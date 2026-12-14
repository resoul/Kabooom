using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class KayKitHeroBuilder
{
    const string CharactersFolder = "Assets/KayKit/Characters";
    const string AssetsFolder = "Assets/KayKit/Assets";
    const string AnimationsFolder = "Assets/KayKit/Animations";
    const string PrefabsFolder = "Assets/_Project/Prefabs/Heroes";
    const string PortraitsFolder = "Assets/_Project/UI/Portraits";
    const string AnimOutputFolder = "Assets/_Project/Animations";
    const string HeroesConfigFolder = "Assets/_Project/Configs/Heroes";
    const float ModelScale = 0.55f;

    [MenuItem("Tools/Boomer/Build KayKit Heroes")]
    public static void BuildAll()
    {
        HeroEditorTools.CreateDefaultHeroes();

        Directory.CreateDirectory(PrefabsFolder);
        Directory.CreateDirectory(PortraitsFolder);
        Directory.CreateDirectory(AnimOutputFolder);

        List<AnimationClip> allClips = LoadAllClips();
        Avatar rigAvatar = LoadAvatar(AnimationsFolder + "/Rig_Medium_General.fbx");
        Debug.Log("KayKitHeroBuilder: shared rigAvatar = " + (rigAvatar ? rigAvatar.name : "NONE"));

        AnimatorController controller = BuildAnimatorController(allClips);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(AnimOutputFolder + "/HeroAnimator.controller",
            ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
        controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimOutputFolder + "/HeroAnimator.controller");
        AnimationClip idleClip = GetIdleClip(controller);

        GameObject arrowBow = AssetDatabase.LoadAssetAtPath<GameObject>(AssetsFolder + "/arrow_bow.fbx");
        GameObject arrowCrossbow = AssetDatabase.LoadAssetAtPath<GameObject>(AssetsFolder + "/arrow_crossbow.fbx");
        GameObject smokebomb = AssetDatabase.LoadAssetAtPath<GameObject>(AssetsFolder + "/smokebomb.fbx");

        BuildHero("Knight", "Hero_Knight", "sword_1handed.fbx", "shield_badge_color.fbx", controller, idleClip, rigAvatar, null, false, null);
        BuildHero("Barbarian", "Hero_Barbarian", "axe_2handed.fbx", null, controller, idleClip, rigAvatar, null, false, null);
        BuildHero("Rogue", "Hero_Rogue", "dagger.fbx", null, controller, idleClip, rigAvatar, null, false, null);
        BuildHero("Rogue_Hooded", "Hero_RogueHooded", "crossbow_1handed.fbx", null, controller, idleClip, rigAvatar, arrowCrossbow, false, null);
        BuildHero("Mage", "Hero_Mage", "staff.fbx", null, controller, idleClip, rigAvatar, null, true, smokebomb);
        BuildHero("Ranger", "Hero_Ranger", "bow_withString.fbx", null, controller, idleClip, rigAvatar, arrowBow, true, arrowBow);
        BuildHero("Skeleton_Mage", "Hero_SkeletonMage", "Skeleton_Staff.fbx", null, controller, idleClip, rigAvatar, null, true, smokebomb);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("KayKitHeroBuilder: built 7 KayKit hero prefabs in " + PrefabsFolder + " and linked them to HeroDefinitions.");
    }

    static AnimationClip GetIdleClip(AnimatorController controller)
    {
        if (controller == null) return null;
        foreach (ChildAnimatorState s in controller.layers[0].stateMachine.states)
        {
            if (s.state.name == "Idle" && s.state.motion is AnimationClip clip)
                return clip;
        }
        return null;
    }

    static void BuildHero(string fbxName, string configName, string rightWeaponFbx, string leftWeaponFbx,
        AnimatorController controller, AnimationClip idleClip, Avatar rigAvatar,
        GameObject projectilePrefab, bool isAreaSuper, GameObject superProjectilePrefab)
    {
        string charPath = CharactersFolder + "/" + fbxName + ".fbx";
        EnsureCharacterAvatar(charPath, rigAvatar);

        GameObject charAsset = AssetDatabase.LoadAssetAtPath<GameObject>(charPath);
        if (charAsset == null)
        {
            Debug.LogWarning("KayKitHeroBuilder: character FBX not found: " + fbxName);
            return;
        }

        Avatar avatar = rigAvatar != null ? rigAvatar : LoadAvatar(charPath);

        var root = new GameObject(fbxName);
        GameObject model = Object.Instantiate(charAsset);
        model.name = "Model";
        model.transform.SetParent(root.transform, false);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one * ModelScale;

        foreach (Collider col in model.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
        foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true))
            Object.DestroyImmediate(rb);

        AttachWeapon(model.transform, "handslot.r", rightWeaponFbx);
        AttachWeapon(model.transform, "handslot.l", leftWeaponFbx);

        foreach (Animator childAnim in model.GetComponentsInChildren<Animator>(true))
        {
            if (childAnim.gameObject != model)
                Object.DestroyImmediate(childAnim);
        }

        var anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.avatar = avatar;
        anim.runtimeAnimatorController = controller;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.applyRootMotion = false;
        anim.enabled = true;

        string prefabPath = PrefabsFolder + "/" + fbxName + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        Texture2D portrait = RenderPortrait(prefab, fbxName, idleClip);

        var heroConfig = AssetDatabase.LoadAssetAtPath<HeroDefinition>(HeroesConfigFolder + "/" + configName + ".asset");
        if (heroConfig != null)
        {
            heroConfig.visualPrefab = prefab;
            heroConfig.animatorController = controller;
            heroConfig.portrait = portrait;
            heroConfig.projectilePrefab = projectilePrefab;
            heroConfig.isAreaSuper = isAreaSuper;
            heroConfig.superProjectilePrefab = superProjectilePrefab;
            heroConfig.superCastRange = 7f;
            heroConfig.superAreaRadius = 2.6f;
            heroConfig.superVolleyCount = 14;
            heroConfig.superDuration = 1.2f;
            EditorUtility.SetDirty(heroConfig);
        }
    }

    static Texture2D RenderPortrait(GameObject prefab, string fbxName, AnimationClip idleClip)
    {
        if (prefab == null) return null;

        Vector3 studioPos = new Vector3(0f, -200f, 0f);
        GameObject subject = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        subject.transform.position = studioPos;
        subject.transform.rotation = Quaternion.Euler(0f, 155f, 0f);

        if (idleClip != null)
        {
            Transform model = subject.transform.Find("Model");
            GameObject target = model != null ? model.gameObject : subject;
            idleClip.SampleAnimation(target, 0.25f);
        }

        var camGo = new GameObject("PortraitCam");
        camGo.transform.position = studioPos + new Vector3(0f, 0.78f, -2.9f);
        camGo.transform.LookAt(studioPos + new Vector3(0f, 0.68f, 0f));

        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.fieldOfView = 32f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 6f;

        var lightGo = new GameObject("PortraitLight");
        lightGo.transform.rotation = Quaternion.Euler(35f, 30f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.4f;

        var rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
        rt.Create();
        RenderTexture prev = RenderTexture.active;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0f, 0f, 256f, 256f), 0, 0);
        tex.Apply();

        RenderTexture.active = prev;
        cam.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(subject);
        Object.DestroyImmediate(camGo);
        Object.DestroyImmediate(lightGo);

        string pngPath = PortraitsFolder + "/" + fbxName + ".png";
        File.WriteAllBytes(pngPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(pngPath) as TextureImporter;
        if (importer != null)
        {
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath);
    }

    static void EnsureCharacterAvatar(string assetPath, Avatar rigAvatar)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            changed = true;
        }

        ModelImporterAvatarSetup targetSetup = rigAvatar != null
            ? ModelImporterAvatarSetup.CopyFromOther
            : ModelImporterAvatarSetup.CreateFromThisModel;

        if (importer.avatarSetup != targetSetup)
        {
            importer.avatarSetup = targetSetup;
            changed = true;
        }

        if (rigAvatar != null && importer.sourceAvatar != rigAvatar)
        {
            importer.sourceAvatar = rigAvatar;
            changed = true;
        }

        if (changed)
            importer.SaveAndReimport();
    }

    static Avatar LoadAvatar(string assetPath)
    {
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(assetPath))
        {
            if (obj is Avatar av) return av;
        }
        return null;
    }

    static void AttachWeapon(Transform modelRoot, string slotName, string weaponFbx)
    {
        if (string.IsNullOrEmpty(weaponFbx)) return;

        Transform slot = FindChildRecursive(modelRoot, slotName);
        if (slot == null)
        {
            Debug.LogWarning("KayKitHeroBuilder: hand slot '" + slotName + "' not found on " + modelRoot.name);
            return;
        }

        GameObject weaponAsset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetsFolder + "/" + weaponFbx);
        if (weaponAsset == null)
        {
            Debug.LogWarning("KayKitHeroBuilder: weapon FBX not found: " + weaponFbx);
            return;
        }

        GameObject weapon = Object.Instantiate(weaponAsset);
        weapon.name = Path.GetFileNameWithoutExtension(weaponFbx);
        weapon.transform.SetParent(slot, false);
        weapon.transform.localPosition = Vector3.zero;
        weapon.transform.localRotation = Quaternion.identity;
        weapon.transform.localScale = Vector3.one;

        foreach (Collider col in weapon.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
    }

    static Transform FindChildRecursive(Transform parent, string targetName)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == targetName) return child;
            Transform found = FindChildRecursive(child, targetName);
            if (found != null) return found;
        }
        return null;
    }

    static AnimatorController BuildAnimatorController(List<AnimationClip> clips)
    {
        string controllerPath = AnimOutputFolder + "/HeroAnimator.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (existing != null) AssetDatabase.DeleteAsset(controllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("HeroStyle", AnimatorControllerParameterType.Int);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("SuperAttack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("PickUp", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("IsAimingSuper", AnimatorControllerParameterType.Bool);
        controller.AddParameter("isDead", AnimatorControllerParameterType.Bool);
        controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);

        AnimationClip idleClip = FindClip(clips, "Idle_A", "Idle");
        AnimationClip walkClip = FindClip(clips, "Walking_A", "Walking_B", "Walk");
        AnimationClip meleeAtk = FindClip(clips, "1H_Melee_Attack_Chop", "Melee_1H_Attack_Chop", "Attack");
        AnimationClip meleeSup = FindClip(clips, "1H_Melee_Attack_Spin", "2H_Melee_Attack_Spin", "Jump_Chop") ?? meleeAtk;
        AnimationClip bowAtk = FindClip(clips, "Ranged_Bow_Release", "Ranged_Bow_Draw") ?? meleeAtk;
        AnimationClip bowSup = FindClip(clips, "Ranged_Bow_Release_Up", "Ranged_Bow_Draw_Up") ?? bowAtk;
        AnimationClip bowAim = FindClip(clips, "Ranged_Bow_Draw_Up", "Ranged_Bow_Draw") ?? idleClip;
        AnimationClip mageAtk = FindClip(clips, "Ranged_Magic_Raise", "Spellcast_Raise") ?? meleeAtk;
        AnimationClip mageSup = FindClip(clips, "Ranged_Magic_Summon", "Spellcast_Summon") ?? mageAtk;
        AnimationClip mageAim = mageAtk;
        AnimationClip deathClip = FindClip(clips, "Death_A", "Death");
        AnimationClip pickupClip = FindClip(clips, "PickUp", "Interact");

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        idle.motion = idleClip;
        sm.defaultState = idle;

        AnimatorState walk = sm.AddState("Walk");
        walk.motion = walkClip != null ? walkClip : idleClip;

        AnimatorState death = sm.AddState("Death");
        death.motion = deathClip != null ? deathClip : idleClip;

        AnimatorStateTransition toWalk = idle.AddTransition(walk);
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        toWalk.hasExitTime = false;
        toWalk.duration = 0.12f;

        AnimatorStateTransition toIdle = walk.AddTransition(idle);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.12f;

        AddStyleAttack(sm, idle, "Attack_Melee", meleeAtk, "Attack", 0);
        AddStyleAttack(sm, idle, "Attack_Bow", bowAtk, "Attack", 1);
        AddStyleAttack(sm, idle, "Attack_Mage", mageAtk, "Attack", 2);

        AddStyleAttack(sm, idle, "Super_Melee", meleeSup, "SuperAttack", 0);
        AddStyleAttack(sm, idle, "Super_Bow", bowSup, "SuperAttack", 1);
        AddStyleAttack(sm, idle, "Super_Mage", mageSup, "SuperAttack", 2);

        AddAimState(sm, idle, walk, "Aim_Bow", bowAim, 1);
        AddAimState(sm, idle, walk, "Aim_Mage", mageAim, 2);

        if (pickupClip != null)
        {
            AnimatorState pickupState = sm.AddState("PickUp");
            pickupState.motion = pickupClip;

            AnimatorStateTransition toPickup = sm.AddAnyStateTransition(pickupState);
            toPickup.AddCondition(AnimatorConditionMode.If, 0f, "PickUp");
            toPickup.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");
            toPickup.hasExitTime = false;
            toPickup.duration = 0.05f;

            AnimatorStateTransition pickupToIdle = pickupState.AddTransition(idle);
            pickupToIdle.hasExitTime = true;
            pickupToIdle.exitTime = 0.85f;
            pickupToIdle.duration = 0.1f;
        }

        AnimatorStateTransition anyToDeath = sm.AddAnyStateTransition(death);
        anyToDeath.AddCondition(AnimatorConditionMode.If, 0f, "isDead");
        anyToDeath.hasExitTime = false;
        anyToDeath.canTransitionToSelf = false;
        anyToDeath.duration = 0.1f;

        AnimatorStateTransition deathToIdle = death.AddTransition(idle);
        deathToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");
        deathToIdle.hasExitTime = false;
        deathToIdle.duration = 0.15f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static void AddStyleAttack(AnimatorStateMachine sm, AnimatorState idle, string stateName,
        AnimationClip clip, string triggerName, int styleValue)
    {
        AnimatorState state = sm.AddState(stateName);
        state.motion = clip != null ? clip : idle.motion;

        AnimatorStateTransition enter = sm.AddAnyStateTransition(state);
        enter.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
        enter.AddCondition(AnimatorConditionMode.Equals, styleValue, "HeroStyle");
        enter.AddCondition(AnimatorConditionMode.IfNot, 0f, "isDead");
        enter.hasExitTime = false;
        enter.duration = 0.05f;

        AnimatorStateTransition exit = state.AddTransition(idle);
        exit.hasExitTime = true;
        exit.exitTime = 0.85f;
        exit.duration = 0.1f;
    }

    static void AddAimState(AnimatorStateMachine sm, AnimatorState idle, AnimatorState walk,
        string stateName, AnimationClip clip, int styleValue)
    {
        AnimatorState state = sm.AddState(stateName);
        state.motion = clip != null ? clip : idle.motion;

        AnimatorStateTransition fromIdle = idle.AddTransition(state);
        fromIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsAimingSuper");
        fromIdle.AddCondition(AnimatorConditionMode.Equals, styleValue, "HeroStyle");
        fromIdle.hasExitTime = false;
        fromIdle.duration = 0.08f;

        AnimatorStateTransition fromWalk = walk.AddTransition(state);
        fromWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsAimingSuper");
        fromWalk.AddCondition(AnimatorConditionMode.Equals, styleValue, "HeroStyle");
        fromWalk.hasExitTime = false;
        fromWalk.duration = 0.08f;

        AnimatorStateTransition exit = state.AddTransition(idle);
        exit.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAimingSuper");
        exit.hasExitTime = false;
        exit.duration = 0.1f;
    }

    static List<AnimationClip> LoadAllClips()
    {
        var result = new List<AnimationClip>();
        if (!AssetDatabase.IsValidFolder(AnimationsFolder)) return result;

        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { AnimationsFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            EnsureLoopingClips(path);
            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    result.Add(clip);
            }
        }
        return result;
    }

    static void EnsureLoopingClips(string assetPath)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
        if (importer == null) return;

        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Generic)
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            changed = true;
        }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            changed = true;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;
        if (clips != null && clips.Length > 0)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                string n = clips[i].name;
                bool shouldLoop = n.StartsWith("Idle", System.StringComparison.OrdinalIgnoreCase)
                    || n.StartsWith("Walking", System.StringComparison.OrdinalIgnoreCase)
                    || n.StartsWith("Running", System.StringComparison.OrdinalIgnoreCase);

                if (shouldLoop && !clips[i].loopTime)
                {
                    clips[i].loopTime = true;
                    changed = true;
                }
            }

            if (changed)
                importer.clipAnimations = clips;
        }

        if (changed)
            importer.SaveAndReimport();
    }

    static AnimationClip FindClip(List<AnimationClip> clips, params string[] candidates)
    {
        foreach (string candidate in candidates)
        {
            foreach (AnimationClip clip in clips)
            {
                if (clip.name.Equals(candidate, System.StringComparison.OrdinalIgnoreCase))
                    return clip;
            }
        }

        foreach (string candidate in candidates)
        {
            foreach (AnimationClip clip in clips)
            {
                if (clip.name.IndexOf(candidate, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return clip;
            }
        }
        return null;
    }
}
