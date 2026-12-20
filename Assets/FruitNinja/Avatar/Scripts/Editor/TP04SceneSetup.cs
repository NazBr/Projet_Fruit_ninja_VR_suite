using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

/// <summary>
/// One-click scene wiring for the TP04 avatar, hand IK and recorded-gesture ghost.
/// The gesture itself must still be recorded in Quest Link from the GestureRecorder menu.
/// </summary>
public static class TP04SceneSetup
{
    const string ModelPath = "Assets/FruitNinja/Avatar/Models/Idle.fbx";
    const string ControllerPath = "Assets/FruitNinja/Avatar/Animations/AvatarHands.controller";
    const string GhostMaterialPath = "Assets/FruitNinja/Avatar/Materials/M_Ghost.mat";
    const string LeftGripReferencePath = "Assets/FruitNinja/Avatar/Animations/XRI_Left_SelectValue.asset";
    const string RightGripReferencePath = "Assets/FruitNinja/Avatar/Animations/XRI_Right_SelectValue.asset";

    [MenuItem("Fruit Ninja VR/TP04/Configurer Avatar, IK et Ghost")]
    static void ConfigureScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        Transform playerOrigin = FindDeep(roots, "Player");
        Transform head = FindDeep(roots, "Main Camera");
        Transform leftController = FindDeep(roots, "LeftHand");
        Transform rightController = FindDeep(roots, "RightHand");

        if (scene.name != "PlayScene" || playerOrigin == null || head == null || leftController == null || rightController == null)
        {
            EditorUtility.DisplayDialog("TP04", "PlayScene doit être ouverte et contenir Player, Main Camera, LeftHand et RightHand.", "OK");
            return;
        }

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            EditorUtility.DisplayDialog("TP04", "Le modèle Idle.fbx n’a pas été trouvé dans Assets/FruitNinja/Avatar/Models.", "OK");
            return;
        }

        AnimatorController controller = LoadOrRenameController();
        AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .FirstOrDefault(c => c.name.Equals("Idle", StringComparison.OrdinalIgnoreCase));
        if (controller == null || idle == null)
        {
            EditorUtility.DisplayDialog("TP04", "Impossible de trouver le contrôleur AvatarHands et le clip Idle.", "OK");
            return;
        }

        InputActionManager actionManager = playerOrigin.GetComponent<InputActionManager>();
        InputActionAsset actions = actionManager != null
            ? actionManager.actionAssets.FirstOrDefault(HasGripActions)
            : null;
        if (actions == null)
        {
            actions = AssetDatabase.FindAssets("t:InputActionAsset")
                .Select(guid => AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(HasGripActions);
            if (actions != null && actionManager != null && !actionManager.actionAssets.Contains(actions))
            {
                Undo.RecordObject(actionManager, "Activer les actions XRI de préhension");
                actionManager.actionAssets.Add(actions);
                PrefabUtility.RecordPrefabInstancePropertyModifications(actionManager);
                EditorUtility.SetDirty(actionManager);
            }
        }
        InputAction leftGripAction = actions?.FindAction("XRI Left Interaction/Select Value", false);
        InputAction rightGripAction = actions?.FindAction("XRI Right Interaction/Select Value", false);
        if (leftGripAction == null || rightGripAction == null)
        {
            EditorUtility.DisplayDialog("TP04", "Les actions XRI Left/Right Interaction > Select Value sont absentes de l’Input Action Manager du Player.", "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configurer TP04 Fruit Ninja VR");

        ConfigureController(controller, idle);
        InputActionReference leftGrip = CreateActionReference(leftGripAction, LeftGripReferencePath);
        InputActionReference rightGrip = CreateActionReference(rightGripAction, RightGripReferencePath);

        GameObject playerAvatar = FindRoot(scene, "PlayerAvatar");
        if (playerAvatar == null)
        {
            playerAvatar = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
            Undo.RegisterCreatedObjectUndo(playerAvatar, "Créer PlayerAvatar");
        }
        playerAvatar.name = "PlayerAvatar";
        playerAvatar.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        playerAvatar.transform.localScale = Vector3.one;

        Animator playerAnimator = ConfigureAvatar(playerAvatar, controller, false);
        AvatarAnimatorParameters parameters = playerAvatar.GetComponent<AvatarAnimatorParameters>() ?? Undo.AddComponent<AvatarAnimatorParameters>(playerAvatar);
        SetReference(parameters, "leftGrip", leftGrip);
        SetReference(parameters, "rightGrip", rightGrip);
        SetFloat(parameters, "minClosure", 0f);
        SetFloat(parameters, "dampTime", 0.04f);

        Transform playerTargetRight = ConfigureTarget(rightController, "Target_MainD", new Vector3(0f, 0f, -0.08f), Quaternion.Euler(0f, -90f, -90f));
        Transform playerTargetLeft = ConfigureTarget(leftController, "Target_MainG", new Vector3(0f, 0f, -0.08f), Quaternion.Euler(0f, 90f, 90f));
        ConfigureRig(playerAvatar, playerAnimator, playerTargetRight, playerTargetLeft);
        ConfigureBodyDriver(playerAvatar, head, leftController, rightController, playerOrigin, 5f);

        Transform ghostRig = FindRoot(scene, "GhostRig")?.transform;
        if (ghostRig == null)
        {
            ghostRig = new GameObject("GhostRig").transform;
            Undo.RegisterCreatedObjectUndo(ghostRig.gameObject, "Créer GhostRig");
            ghostRig.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        Transform ghostHead = GetOrCreateChild(ghostRig, "GhostHead");
        Transform ghostLeft = GetOrCreateChild(ghostRig, "GhostLeft");
        Transform ghostRight = GetOrCreateChild(ghostRig, "GhostRight");
        ghostHead.localPosition = Vector3.zero;
        ghostHead.localRotation = Quaternion.identity;
        ghostLeft.localPosition = Vector3.zero;
        ghostLeft.localRotation = Quaternion.identity;
        ghostRight.localPosition = Vector3.zero;
        ghostRight.localRotation = Quaternion.identity;

        GameObject ghostAvatar = FindRoot(scene, "GhostAvatar");
        if (ghostAvatar == null)
        {
            ghostAvatar = UnityEngine.Object.Instantiate(playerAvatar);
            ghostAvatar.name = "GhostAvatar";
            Undo.RegisterCreatedObjectUndo(ghostAvatar, "Créer GhostAvatar");
        }
        ghostAvatar.name = "GhostAvatar";
        ghostAvatar.transform.SetPositionAndRotation(playerAvatar.transform.position, playerAvatar.transform.rotation);
        ghostAvatar.transform.localScale = playerAvatar.transform.localScale;
        AvatarAnimatorParameters ghostParameters = ghostAvatar.GetComponent<AvatarAnimatorParameters>();
        if (ghostParameters != null) Undo.DestroyObjectImmediate(ghostParameters);

        Transform ghostTargetRight = ConfigureTarget(ghostRight, "Target_MainD", new Vector3(0f, 0f, -0.08f), Quaternion.Euler(0f, -90f, -90f));
        Transform ghostTargetLeft = ConfigureTarget(ghostLeft, "Target_MainG", new Vector3(0f, 0f, -0.08f), Quaternion.Euler(0f, 90f, 90f));
        Animator ghostAnimator = ConfigureAvatar(ghostAvatar, controller, true);
        ConfigureRig(ghostAvatar, ghostAnimator, ghostTargetRight, ghostTargetLeft);
        ConfigureBodyDriver(ghostAvatar, ghostHead, ghostLeft, ghostRight, playerOrigin, 0f);

        GestureGhost appearance = ghostAvatar.GetComponent<GestureGhost>() ?? Undo.AddComponent<GestureGhost>(ghostAvatar);
        Shader ghostShader = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath)?.shader;
        SetReference(appearance, "_ghostShader", ghostShader);
        Material ghostMaterial = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);
        if (ghostMaterial != null)
        {
            int ghostLayer = LayerMask.NameToLayer("Ghost");
            if (ghostLayer < 0)
            {
                EditorUtility.DisplayDialog("TP04", "La couche Ghost manque dans Project Settings > Tags and Layers.", "OK");
                return;
            }
            SetLayerRecursively(ghostAvatar.transform, ghostLayer);
            foreach (Renderer renderer in ghostAvatar.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = ghostMaterial;
                renderer.sharedMaterials = materials;
            }
        }

        GesturePlayer gesturePlayer = ghostAvatar.GetComponent<GesturePlayer>() ?? Undo.AddComponent<GesturePlayer>(ghostAvatar);
        SetReference(gesturePlayer, "playerHead", head);
        SetReference(gesturePlayer, "playerLeft", leftController);
        SetReference(gesturePlayer, "playerRight", rightController);
        SetReference(gesturePlayer, "floor", playerOrigin);
        SetReference(gesturePlayer, "playerAvatar", playerAvatar.transform);
        SetReference(gesturePlayer, "ghostHead", ghostHead);
        SetReference(gesturePlayer, "ghostLeft", ghostLeft);
        SetReference(gesturePlayer, "ghostRight", ghostRight);

        GameObject tools = FindRoot(scene, "GestureTools");
        if (tools == null)
        {
            tools = new GameObject("GestureTools");
            Undo.RegisterCreatedObjectUndo(tools, "Créer GestureTools");
        }
        GestureRecorder recorder = tools.GetComponent<GestureRecorder>() ?? Undo.AddComponent<GestureRecorder>(tools);
        SetReference(recorder, "head", head);
        SetReference(recorder, "leftController", leftController);
        SetReference(recorder, "rightController", rightController);
        SetReference(recorder, "floor", playerOrigin);
        SetReference(recorder, "avatarAnimator", playerAnimator);
        SetReference(recorder, "player", gesturePlayer);

        EnsureGestureFolder();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = playerAvatar;
        Debug.Log("TP04 : PlayerAvatar, IK des bras, contrôleurs GripL/GripR, GhostAvatar et GestureTools sont configurés. Enregistrez ensuite un geste dans Quest Link via GestureRecorder > Enregistrer un geste.");
        EditorUtility.DisplayDialog("TP04 configuré", "Avatar, IK, Animator, ghost et enregistreur raccordés dans PlayScene. La capture du geste et l’ajustement final des cibles restent à faire dans Quest Link.", "OK");
    }

    [MenuItem("Fruit Ninja VR/TP04/Créer un geste d’exemple synthétique")]
    static void CreateSyntheticGestureExample()
    {
        const string path = "Assets/FruitNinja/Avatar/Gestures/Geste_Demo_Synthetique.asset";
        EnsureGestureFolder();
        GestureClip clip = AssetDatabase.LoadAssetAtPath<GestureClip>(path);
        if (clip == null)
        {
            clip = ScriptableObject.CreateInstance<GestureClip>();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.eyeHeight = 1.62f;
        clip.frames.Clear();
        clip.frames.Add(DemoFrame(0f, new Vector3(-0.30f, 1.08f, 0.42f), new Vector3(0.30f, 1.08f, 0.42f), 0.65f, 0.65f));
        clip.frames.Add(DemoFrame(0.65f, new Vector3(0.28f, 1.28f, 0.48f), new Vector3(-0.28f, 0.88f, 0.52f), 0.85f, 0.85f));
        clip.frames.Add(DemoFrame(1.20f, new Vector3(-0.30f, 1.08f, 0.42f), new Vector3(0.30f, 1.08f, 0.42f), 0.65f, 0.65f));
        clip.frames.Add(DemoFrame(1.85f, new Vector3(-0.28f, 0.88f, 0.52f), new Vector3(0.28f, 1.28f, 0.48f), 0.85f, 0.85f));
        clip.frames.Add(DemoFrame(2.40f, new Vector3(-0.30f, 1.08f, 0.42f), new Vector3(0.30f, 1.08f, 0.42f), 0.65f, 0.65f));
        clip.SmoothPositions(2);
        EditorUtility.SetDirty(clip);

        Scene scene = SceneManager.GetActiveScene();
        GameObject ghostAvatar = FindRoot(scene, "GhostAvatar");
        GesturePlayer player = ghostAvatar != null ? ghostAvatar.GetComponent<GesturePlayer>() : null;
        if (player != null) SetReference(player, "clip", clip);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Clip synthétique créé pour prévisualiser le ghost : " + path + ". Il ne remplace pas l’enregistrement du geste en Quest Link.");
        EditorUtility.DisplayDialog("Geste de démonstration", "Le clip synthétique Geste_Demo_Synthetique est assigné à GesturePlayer. Il permet de prévisualiser le ghost; enregistrez ensuite votre geste réel en Quest Link pour remplacer cet exemple.", "OK");
    }

    static GestureFrame DemoFrame(float time, Vector3 left, Vector3 right, float gripLeft, float gripRight)
    {
        GesturePose head = new GesturePose { position = new Vector3(0f, 1.62f, 0f), rotation = Quaternion.identity };
        return new GestureFrame
        {
            time = time,
            head = head,
            left = new GesturePose { position = left, rotation = Quaternion.Euler(0f, 0f, 0f) },
            right = new GesturePose { position = right, rotation = Quaternion.Euler(0f, 0f, 0f) },
            gripLeft = gripLeft,
            gripRight = gripRight
        };
    }

    static AnimatorController LoadOrRenameController()
    {
        string targetPath = "Assets/FruitNinja/Avatar/Animations/AC_PlayerAvatar.controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(targetPath);
        if (controller != null) return controller;

        controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) return null;
        string error = AssetDatabase.RenameAsset(ControllerPath, "AC_PlayerAvatar");
        if (!string.IsNullOrEmpty(error)) Debug.LogWarning("Le contrôleur conserve son nom actuel : " + error);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<AnimatorController>(targetPath) ?? controller;
    }

    static void ConfigureController(AnimatorController controller, AnimationClip idle)
    {
        AnimatorControllerLayer[] layers = controller.layers;
        if (layers.Length == 0) return;

        layers[0].name = "Base Idle";
        layers[0].defaultWeight = 1f;
        AnimatorState[] states = layers[0].stateMachine.states.Select(s => s.state).ToArray();
        AnimatorState idleState = states.FirstOrDefault(s => s.name.Contains("Idle")) ?? layers[0].stateMachine.AddState("Idle");
        idleState.name = "Idle";
        idleState.motion = idle;
        layers[0].stateMachine.defaultState = idleState;
        for (int i = 1; i < layers.Length; i++) layers[i].defaultWeight = 1f;
        controller.layers = layers;
        EditorUtility.SetDirty(controller);
    }

    static InputActionReference CreateActionReference(InputAction action, string path)
    {
        InputActionReference reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
        if (reference == null)
        {
            reference = InputActionReference.Create(action);
            AssetDatabase.CreateAsset(reference, path);
        }
        else
        {
            reference.Set(action);
            EditorUtility.SetDirty(reference);
        }
        return reference;
    }

    static bool HasGripActions(InputActionAsset asset)
    {
        return asset != null
            && asset.FindAction("XRI Left Interaction/Select Value", false) != null
            && asset.FindAction("XRI Right Interaction/Select Value", false) != null;
    }

    static Animator ConfigureAvatar(GameObject avatar, AnimatorController controller, bool ghost)
    {
        Animator animator = avatar.GetComponent<Animator>() ?? avatar.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            animator = Undo.AddComponent<Animator>(avatar);
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault(a => a.isHuman);
        }
        if (animator.transform != avatar.transform)
        {
            Debug.LogWarning("Animator trouvé sous la racine de l’avatar ; AvatarBodyDriver doit être placé sur l’objet Animator.", avatar);
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = ghost ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.AlwaysAnimate;
        return animator;
    }

    static void ConfigureBodyDriver(GameObject avatar, Transform head, Transform leftController, Transform rightController, Transform floor, float delay)
    {
        AvatarBodyDriver driver = avatar.GetComponent<AvatarBodyDriver>() ?? Undo.AddComponent<AvatarBodyDriver>(avatar);
        SetReference(driver, "head", head);
        SetReference(driver, "leftController", leftController);
        SetReference(driver, "rightController", rightController);
        SetReference(driver, "floor", floor);
        SetReference(driver, "torso", null);
        SetFloat(driver, "calibrationDelay", delay);
    }

    static void ConfigureRig(GameObject avatar, Animator animator, Transform targetRight, Transform targetLeft)
    {
        RigBuilder builder = avatar.GetComponent<RigBuilder>() ?? Undo.AddComponent<RigBuilder>(avatar);
        Transform rigTransform = GetOrCreateChild(avatar.transform, "Rig_Corps");
        Rig rig = rigTransform.GetComponent<Rig>() ?? Undo.AddComponent<Rig>(rigTransform.gameObject);

        ConfigureArm(rigTransform, animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, targetRight, "IK_BrasDroit", "Hint_CoudeD");
        ConfigureArm(rigTransform, animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, targetLeft, "IK_BrasGauche", "Hint_CoudeG");
        builder.layers = new List<RigLayer> { new RigLayer(rig) };

        BoneRenderer boneRenderer = avatar.GetComponent<BoneRenderer>() ?? Undo.AddComponent<BoneRenderer>(avatar);
        List<Transform> bones = new List<Transform>();
        foreach (HumanBodyBones bone in Enum.GetValues(typeof(HumanBodyBones)))
        {
            if (bone == HumanBodyBones.LastBone) continue;
            Transform transform = animator.GetBoneTransform(bone);
            if (transform != null && !bones.Contains(transform)) bones.Add(transform);
        }
        boneRenderer.transforms = bones.ToArray();
        EditorUtility.SetDirty(builder);
    }

    static void ConfigureArm(Transform rig, Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand, Transform target, string ikName, string hintName)
    {
        Transform root = animator.GetBoneTransform(upper);
        Transform mid = animator.GetBoneTransform(lower);
        Transform tip = animator.GetBoneTransform(hand);
        if (root == null || mid == null || tip == null)
        {
            Debug.LogError("Mapping Humanoid incomplet pour " + ikName + " : vérifier l’Avatar du FBX.", animator);
            return;
        }

        Transform ikTransform = GetOrCreateChild(rig, ikName);
        TwoBoneIKConstraint constraint = ikTransform.GetComponent<TwoBoneIKConstraint>() ?? Undo.AddComponent<TwoBoneIKConstraint>(ikTransform.gameObject);
        Transform hint = GetOrCreateChild(ikTransform, hintName);
        hint.position = mid.position + Vector3.down * 0.2f - animator.transform.forward * 0.3f;
        hint.rotation = Quaternion.identity;

        TwoBoneIKConstraintData data = constraint.data;
        data.root = root;
        data.mid = mid;
        data.tip = tip;
        data.target = target;
        data.hint = hint;
        data.targetPositionWeight = 1f;
        data.targetRotationWeight = 1f;
        data.hintWeight = 1f;
        data.maintainTargetPositionOffset = false;
        data.maintainTargetRotationOffset = false;
        constraint.data = data;
        constraint.weight = 1f;
        EditorUtility.SetDirty(constraint);
    }

    static Transform ConfigureTarget(Transform parent, string name, Vector3 localPosition, Quaternion localRotation)
    {
        Transform target = GetOrCreateChild(parent, name);
        target.localPosition = localPosition;
        target.localRotation = localRotation;
        target.localScale = Vector3.one;
        return target;
    }

    static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning($"Champ sérialisé introuvable : {target.name}.{propertyName}", target);
            return;
        }
        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);
    }

    static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogWarning($"Champ sérialisé introuvable : {target.name}.{propertyName}", target);
            return;
        }
        property.floatValue = value;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);
    }

    static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) return child;
        GameObject created = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(created, "Créer " + name);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    static Transform FindDeep(IEnumerable<GameObject> roots, string name)
    {
        foreach (GameObject root in roots)
        {
            Transform found = FindDeep(root.transform, name);
            if (found != null) return found;
        }
        return null;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name.Equals(name, StringComparison.OrdinalIgnoreCase)) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name.Equals(name, StringComparison.OrdinalIgnoreCase)) return root;
        return null;
    }

    static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++) SetLayerRecursively(root.GetChild(i), layer);
    }

    static void EnsureGestureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/FruitNinja/Avatar/Gestures"))
            AssetDatabase.CreateFolder("Assets/FruitNinja/Avatar", "Gestures");
    }
}
