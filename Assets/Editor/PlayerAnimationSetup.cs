using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class PlayerAnimationSetup
{
    private const float RunTransitionThreshold = 1500f;

    private const string AnimationFolder = "Assets/Outer-Frontier/Asset/AnimationsPlayer/Anima\u00E7\u00F5es/";
    private const string IdleModelPath = AnimationFolder + "sem lanterna - parado.fbx";
    private const string LanternModelPath = "Assets/Outer-Frontier/Asset/Models/Tocha/lanterna_modelo.fbx";
    private const string ControllerPath = "Assets/Outer-Frontier/Asset/AnimationsPlayer/PlayerAnimations_4Scenes.controller";
    private const string BodyMaterialPath = "Assets/Outer-Frontier/Asset/Models/low-poly-psx-style-double-bed/texture/Corpo.mat";
    private const string BackpackMaterialPath = "Assets/Outer-Frontier/Asset/Models/low-poly-psx-style-double-bed/texture/Bag.mat";
    private const string MaskMaterialPath = "Assets/Outer-Frontier/Asset/Models/low-poly-psx-style-double-bed/texture/Mask.mat";

    private static readonly string[] ScenePaths =
    {
        "Assets/Outer-Frontier/Scenes/Forest.unity",
        "Assets/Outer-Frontier/Scenes/Beach.unity",
        "Assets/Outer-Frontier/Scenes/InHouse.unity",
        "Assets/Outer-Frontier/Scenes/SampleScene.unity"
    };

    private const string AutoApplyVersion = "2026-12-08-player-animation-rebuild-hotfix-01";
    private const string AutoApplyPreferenceKey = "OuterFrontier.PlayerAnimationSetup.Version";

    // O código que gera o AnimatorController não altera o .controller automaticamente.
    // Regera o controlador e reaplica a configuração uma vez após a recompilação no Unity.
    static PlayerAnimationSetup()
    {
        EditorApplication.delayCall += AutoApplyIfNeeded;
    }

    private static void AutoApplyIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorPrefs.GetString(AutoApplyPreferenceKey, string.Empty) == AutoApplyVersion) return;

        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoApplyIfNeeded;
            return;
        }

        Debug.LogWarning("[PlayerAnimationSetup] Atualização das animações pendente. O Unity vai regenerar o controlador e aplicar a configuração às cenas jogáveis.");
        ApplyToFourScenes();
    }

    [MenuItem("Tools/Outer Frontier/Apply Player Animations to 4 Scenes")]
    public static void ApplyToFourScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Avatar idleAvatar = ConfigureAnimationImports();
            AnimatorController controller = CreateController();
            Material bodyMaterial = AssetDatabase.LoadAssetAtPath<Material>(BodyMaterialPath);
            Material backpackMaterial = AssetDatabase.LoadAssetAtPath<Material>(BackpackMaterialPath);
            Material maskMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaskMaterialPath);
            if (bodyMaterial == null || backpackMaterial == null || maskMaterial == null)
                throw new InvalidOperationException("Não consegui carregar os materiais Corpo, Bag e Mask.");
            GameObject idleModel = AssetDatabase.LoadAssetAtPath<GameObject>(IdleModelPath);
            GameObject lanternModel = AssetDatabase.LoadAssetAtPath<GameObject>(LanternModelPath);

            if (idleModel == null || lanternModel == null || idleAvatar == null)
                throw new InvalidOperationException("Não consegui carregar o modelo, avatar humanoide ou modelo da lanterna.");

            foreach (string scenePath in ScenePaths)
            {
                Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                ConfigureScene(scene, idleModel, lanternModel, idleAvatar, controller, bodyMaterial, backpackMaterial, maskMaterial);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[PlayerAnimationSetup] Configuradas animações do Player em " + scene.name);
            }

            AssetDatabase.SaveAssets();
            EditorPrefs.SetString(AutoApplyPreferenceKey, AutoApplyVersion);
            Debug.Log("[PlayerAnimationSetup] Controlador atualizado e aplicado às quatro cenas jogáveis: " + ControllerPath);
        }
        finally
        {
            if (previousSetup != null && previousSetup.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        }
    }

    private static Avatar ConfigureAnimationImports()
    {
        // O modelo parado é a fonte única do Avatar humanoide usado por todas as
        // animações. Os outros FBX estavam em CopyFromOther sem sourceAvatar.
        string idlePath = IdleModelPath;
        ConfigureClipImport(idlePath, true, null, true);

        Avatar sourceAvatar = AssetDatabase.LoadAllAssetsAtPath(idlePath)
            .OfType<Avatar>()
            .FirstOrDefault(a => a != null && a.isValid && a.isHuman);

        if (sourceAvatar == null)
            throw new InvalidOperationException("O modelo base não gerou um Avatar Humanoid válido: " + idlePath);

        string[] loopingClips =
        {
            "sem lanterna - corrida lenta.fbx",
            "sem lanterna - corrida rapida.fbx",
            "com lanterna - parado.fbx",
            "com lanterna - corrida lenta.fbx",
            "com lanterna - corrida rapida.fbx"
        };
        string[] oneShotClips =
        {
            "pegando a lanterna.fbx",
            "sem lanterna - morte.fbx"
        };

        foreach (string clip in loopingClips)
            ConfigureClipImport(AnimationFolder + clip, true, sourceAvatar, false);
        foreach (string clip in oneShotClips)
            ConfigureClipImport(AnimationFolder + clip, false, sourceAvatar, false);

        AssetDatabase.SaveAssets();
        return sourceAvatar;
    }

    private static void ConfigureClipImport(string path, bool loop, Avatar sourceAvatar, bool createAvatar)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
            throw new InvalidOperationException("FBX de animação não encontrado: " + path);

        importer.importAnimation = true;
        importer.animationType = ModelImporterAnimationType.Human;
        if (createAvatar)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.sourceAvatar = null;
        }
        else
        {
            if (sourceAvatar == null || !sourceAvatar.isValid || !sourceAvatar.isHuman)
                throw new InvalidOperationException("Avatar de origem inválido ao importar: " + path);
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = sourceAvatar;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importer.defaultClipAnimations;
        if (clips == null || clips.Length == 0)
            throw new InvalidOperationException("Nenhum AnimationClip foi encontrado no FBX: " + path);

        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loop = loop;
            clips[i].loopTime = loop;
            clips[i].wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            clips[i].loopPose = loop;
        }

        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
    }

    private static AnimatorController CreateController()
    {
        if (File.Exists(ControllerPath))
            AssetDatabase.DeleteAsset(ControllerPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("LanternOn", AnimatorControllerParameterType.Bool);
        controller.AddParameter("PickupLantern", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimationClip idleOffClip = LoadClip("sem lanterna - parado.fbx");
        AnimationClip walkOffClip = LoadClip("sem lanterna - corrida lenta.fbx");
        AnimationClip runOffClip = LoadClip("sem lanterna - corrida rapida.fbx");
        AnimationClip idleOnClip = LoadClip("com lanterna - parado.fbx");
        AnimationClip walkOnClip = LoadClip("com lanterna - corrida lenta.fbx");
        AnimationClip runOnClip = LoadClip("com lanterna - corrida rapida.fbx");
        AnimationClip pickupClip = LoadClip("pegando a lanterna.fbx");
        AnimationClip deathClip = LoadClip("sem lanterna - morte.fbx");

        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        BlendTree locomotionOff = CreateLocomotionBlendTree(
            controller, "Locomotion (No Lantern)", idleOffClip, walkOffClip, runOffClip);
        BlendTree locomotionOn = CreateLocomotionBlendTree(
            controller, "Locomotion (Lantern)", idleOnClip, walkOnClip, runOnClip);

        AnimatorState noLantern = AddState(machine, "Locomotion", locomotionOff, new Vector3(100, 100, 0));
        AnimatorState withLantern = AddState(machine, "Locomotion (Lantern)", locomotionOn, new Vector3(420, 100, 0));
        AnimatorState pickup = AddState(machine, "Pick Up Lantern", pickupClip, new Vector3(260, 330, 0));
        AnimatorState death = AddState(machine, "Death", deathClip, new Vector3(600, 330, 0));
        machine.defaultState = noLantern;

        AddLanternState(noLantern, withLantern, true);
        AddLanternState(withLantern, noLantern, false);

        AnimatorStateTransition pickupAny = machine.AddAnyStateTransition(pickup);
        ConfigureTransition(pickupAny, 0.08f, false);
        pickupAny.AddCondition(AnimatorConditionMode.If, 0, "PickupLantern");

        AnimatorStateTransition deathAny = machine.AddAnyStateTransition(death);
        ConfigureTransition(deathAny, 0.08f, false);
        deathAny.AddCondition(AnimatorConditionMode.If, 0, "Die");

        AnimatorStateTransition pickupToNoLantern = pickup.AddTransition(noLantern);
        ConfigureTransition(pickupToNoLantern, 0.12f, true);
        pickupToNoLantern.AddCondition(AnimatorConditionMode.IfNot, 0, "LanternOn");

        AnimatorStateTransition pickupToLantern = pickup.AddTransition(withLantern);
        ConfigureTransition(pickupToLantern, 0.12f, true);
        pickupToLantern.AddCondition(AnimatorConditionMode.If, 0, "LanternOn");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    private static BlendTree CreateLocomotionBlendTree(
        AnimatorController controller, string name, AnimationClip idle, AnimationClip walk, AnimationClip run)
    {
        BlendTree tree = new BlendTree
        {
            name = name,
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed",
            useAutomaticThresholds = false
        };

        // Valores normalizados enviados por PlayerMovement: 0 = idle, 0.5 = walk, 1 = run.
        // Isso mantém o mesmo comportamento nas cenas, mesmo com velocidades físicas diferentes.
        tree.AddChild(idle, 0f);
        tree.AddChild(walk, 0.5f);
        tree.AddChild(run, 1f);
        AssetDatabase.AddObjectToAsset(tree, controller);
        return tree;
    }

    private static AnimationClip LoadClip(string fileName)
    {
        string path = AnimationFolder + fileName;
        AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault();
        if (clip == null)
            throw new InvalidOperationException("O FBX não contém um AnimationClip: " + path);
        if (clip.length <= 0.01f)
            throw new InvalidOperationException("O AnimationClip está vazio ou tem duração inválida: " + path);
        return clip;
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, Motion motion, Vector3 position)
    {
        if (motion == null) throw new InvalidOperationException("Motion ausente para o estado " + name);
        AnimatorState state = machine.AddState(name, position);
        state.motion = motion;
        state.writeDefaultValues = true;
        return state;
    }

    private static void AddLoopGuard(AnimatorState state)
    {
        state.AddStateMachineBehaviour<LoopLocomotionState>();
    }

    private static void ConfigureTransition(AnimatorStateTransition transition, float duration, bool hasExitTime)
    {
        transition.hasExitTime = hasExitTime;
        transition.exitTime = hasExitTime ? 0.9f : 0f;
        transition.hasFixedDuration = true;
        transition.duration = duration;
        transition.offset = 0f;
        transition.canTransitionToSelf = false;
    }

    private static AnimatorStateTransition AddTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        ConfigureTransition(transition, 0f, false);
        return transition;
    }

    private static void AddSpeedLess(AnimatorState from, AnimatorState to, float value, bool hasExitTime)
    {
        // Stop locomotion immediately when movement input is released.
        AnimatorStateTransition transition = AddTransition(from, to);
        ConfigureTransition(transition, 0f, false);
        transition.AddCondition(AnimatorConditionMode.Less, value, "Speed");
    }

    private static void AddSpeedGreater(AnimatorState from, AnimatorState to, float value)
    {
        AddTransition(from, to).AddCondition(AnimatorConditionMode.Greater, value, "Speed");
    }

    private static void AddSpeedRange(AnimatorState from, AnimatorState to, float minimum, float maximum)
    {
        AnimatorStateTransition transition = AddTransition(from, to);
        transition.AddCondition(AnimatorConditionMode.Greater, minimum, "Speed");
        transition.AddCondition(AnimatorConditionMode.Less, maximum, "Speed");
    }

    private static void AddLanternState(AnimatorState from, AnimatorState to, bool lanternOn)
    {
        AnimatorStateTransition transition = AddTransition(from, to);
        ConfigureTransition(transition, 0.18f, false);
        transition.AddCondition(
            lanternOn ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "LanternOn");
    }

    private static void ConfigureScene(Scene scene, GameObject idleModel, GameObject lanternModel, Avatar idleAvatar, AnimatorController controller, Material bodyMaterial, Material backpackMaterial, Material maskMaterial)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            throw new InvalidOperationException("A cena " + scene.name + " não tem um GameObject com Tag Player.");

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement == null)
            throw new InvalidOperationException("O Player da cena " + scene.name + " não tem PlayerMovement.");

        Transform[] originalChildren = player.transform.Cast<Transform>().ToArray();
        Transform oldVisual = originalChildren
            .Where(child => child.name.IndexOf("lanterna", StringComparison.OrdinalIgnoreCase) < 0)
            .Select(child => new { Child = child, HasBounds = TryGetBounds(child.gameObject, out Bounds bounds), Bounds = bounds })
            .Where(entry => entry.HasBounds && entry.Bounds.size.y > 0.05f)
            .OrderByDescending(entry => entry.Bounds.size.y)
            .Select(entry => entry.Child)
            .FirstOrDefault();

        GameObject animatedVisual = originalChildren
            .Select(child => child.gameObject)
            .FirstOrDefault(child => child.name == "PlayerAnimatedVisual");

        Bounds oldBounds = new Bounds(player.transform.position, Vector3.zero);
        bool hasOldBounds = oldVisual != null && TryGetBounds(oldVisual.gameObject, out oldBounds);
        if (animatedVisual == null)
        {
            animatedVisual = PrefabUtility.InstantiatePrefab(idleModel, scene) as GameObject;
            if (animatedVisual == null)
                throw new InvalidOperationException("Não consegui instanciar o FBX parado na cena " + scene.name + ".");

            animatedVisual.name = "PlayerAnimatedVisual";
            animatedVisual.transform.SetParent(player.transform, false);
            if (oldVisual != null)
            {
                animatedVisual.transform.localPosition = oldVisual.localPosition;
                animatedVisual.transform.localRotation = oldVisual.localRotation;
                animatedVisual.transform.localScale = oldVisual.localScale;
            }

            Bounds newBounds;
            if (TryGetBounds(animatedVisual, out newBounds) && newBounds.size.y > 0.001f)
            {
                Collider collider = player.GetComponent<Collider>();
                float targetHeight = hasOldBounds
                    ? oldBounds.size.y
                    : (collider != null ? collider.bounds.size.y * 0.9f : newBounds.size.y);
                float scaleFactor = targetHeight / newBounds.size.y;
                animatedVisual.transform.localScale *= scaleFactor;

                if (TryGetBounds(animatedVisual, out newBounds))
                {
                    Vector3 targetCenter = hasOldBounds ? oldBounds.center : player.transform.position;
                    float targetBottom = hasOldBounds
                        ? oldBounds.min.y
                        : (collider != null ? collider.bounds.min.y : player.transform.position.y);
                    Vector3 delta = new Vector3(targetCenter.x - newBounds.center.x, targetBottom - newBounds.min.y, targetCenter.z - newBounds.center.z);
                    animatedVisual.transform.position += delta;
                }
            }
        }

        Animator animator = animatedVisual.GetComponentInChildren<Animator>(true);
        if (animator == null) animator = animatedVisual.AddComponent<Animator>();
        if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            animator.avatar = idleAvatar;
        animator.avatar = idleAvatar;
        animator.runtimeAnimatorController = controller;
        animator.Rebind();
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.enabled = true;
        // Persiste explicitamente o override do Animator dentro do prefab FBX.
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        movement.animator = animator;
        ApplyPlayerMaterials(animatedVisual, bodyMaterial, backpackMaterial, maskMaterial);

        if (oldVisual != null && oldVisual.gameObject != animatedVisual)
            oldVisual.gameObject.SetActive(false);

        GameObject[] lanternCandidates = originalChildren
            .Select(child => child.gameObject)
            .Where(child => child.name.IndexOf("lanterna", StringComparison.OrdinalIgnoreCase) >= 0
                && child.GetComponentsInChildren<Renderer>(true).Length > 0)
            .ToArray();
        GameObject lantern = lanternCandidates.FirstOrDefault();
        foreach (GameObject duplicate in lanternCandidates)
        {
            if (duplicate != lantern)
                duplicate.SetActive(false);
        }
        if (lantern == null)
        {
            lantern = PrefabUtility.InstantiatePrefab(lanternModel, scene) as GameObject;
            if (lantern == null)
                throw new InvalidOperationException("Não consegui instanciar a malha da lanterna na cena " + scene.name + ".");
            lantern.transform.SetParent(player.transform, false);
        }

        lantern.name = "PlayerLanternVisual";
        lantern.transform.SetParent(player.transform, false);
        lantern.transform.localPosition = Vector3.zero;
        lantern.transform.localRotation = Quaternion.identity;
        lantern.transform.localScale = Vector3.one;

        Bounds lanternBounds;
        Bounds bodyBounds;
        if (TryGetBounds(lantern, out lanternBounds) && TryGetBounds(animatedVisual, out bodyBounds))
        {
            float lanternSize = Mathf.Max(lanternBounds.size.x, lanternBounds.size.y, lanternBounds.size.z);
            if (lanternSize > 0.001f)
                lantern.transform.localScale *= (bodyBounds.size.y * 0.11f) / lanternSize;
        }

        lantern.SetActive(false);
        movement.lanternVisual = lantern;
        movement.lanternForwardOffset = 0.02f;
        movement.lanternRightOffset = 0f;
        movement.lanternVerticalOffset = 0f;
        movement.lanternHandLocalEulerAngles = new Vector3(0f, 90f, 0f);
        EditorUtility.SetDirty(movement);
        EditorUtility.SetDirty(animator);
    }

    private static void ApplyPlayerMaterials(GameObject visual, Material bodyMaterial, Material backpackMaterial, Material maskMaterial)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        int assigned = 0;

        foreach (Renderer renderer in renderers)
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                string materialName = materials[i] != null ? materials[i].name : string.Empty;
                string objectName = renderer.gameObject.name;
                string key = (materialName + " " + objectName).ToLowerInvariant();

                if (key.Contains("mask") || key.Contains("mascara"))
                    materials[i] = maskMaterial;
                else if (key.Contains("bag") || key.Contains("backpack") || key.Contains("mochila"))
                    materials[i] = backpackMaterial;
                else if (key.Contains("body") || key.Contains("corpo") || key.Contains("protagonista"))
                    materials[i] = bodyMaterial;
                else
                    continue;

                assigned++;
            }

            renderer.sharedMaterials = materials;
            EditorUtility.SetDirty(renderer);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }

        if (assigned == 0)
            Debug.LogWarning("[PlayerAnimationSetup] Não encontrei slots/objetos com nomes Corpo, Bag/Mochila ou Mask/Máscara no modelo animado. As texturas não foram atribuídas automaticamente; confira os nomes dos materiais no FBX.");
        else
            Debug.Log("[PlayerAnimationSetup] Materiais do player aplicados (" + assigned + " slots).");
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        bounds = new Bounds(root.transform.position, Vector3.zero);
        foreach (Renderer renderer in renderers)
        {
            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else bounds.Encapsulate(renderer.bounds);
        }
        return found;
    }
}
