using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Prépare un contrôleur de mains avec deux Blend Trees 1D et un emplacement Idle à compléter avec l'avatar.
public static class HandPoseAnimatorControllerGenerator
{
    const string Folder = "Assets/FruitNinja/Avatar/Animations";
    const string ControllerPath = Folder + "/AvatarHands.controller";

    [MenuItem("Tools/Fruit Ninja/Créer le contrôleur de main")]
    public static void CreateController()
    {
        AnimationClip open = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "/Hand_Open.anim");
        AnimationClip grip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder + "/Hand_Grip.anim");
        AvatarMask leftMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder + "/Mask_Hand_Left.mask");
        AvatarMask rightMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder + "/Mask_Hand_Right.mask");
        if (open == null || grip == null || leftMask == null || rightMask == null)
        {
            Debug.LogError("Générez d'abord les clips et les masques de main.");
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null)
        {
            Debug.LogWarning("AvatarHands.controller existe déjà; il n'a pas été remplacé.");
            return;
        }

        controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("GripL", AnimatorControllerParameterType.Float);
        controller.AddParameter("GripR", AnimatorControllerParameterType.Float);

        AnimatorControllerLayer[] layers = controller.layers;
        layers[0].name = "Base Idle";
        AnimatorState idle = layers[0].stateMachine.AddState("Idle (à assigner)");
        layers[0].stateMachine.defaultState = idle;
        controller.layers = layers;

        AddHandLayer(controller, "Main gauche", "GripL", leftMask, open, grip);
        AddHandLayer(controller, "Main droite", "GripR", rightMask, open, grip);

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("AvatarHands.controller créé avec GripL, GripR et les deux masques de main. Assignez le clip Idle au calque Base Idle.");
    }

    static void AddHandLayer(AnimatorController controller, string layerName, string parameter,
        AvatarMask mask, AnimationClip open, AnimationClip grip)
    {
        controller.AddLayer(layerName);
        AnimatorControllerLayer[] layers = controller.layers;
        int index = layers.Length - 1;
        layers[index].avatarMask = mask;
        layers[index].defaultWeight = 1f;
        layers[index].blendingMode = AnimatorLayerBlendingMode.Override;

        BlendTree tree = new BlendTree
        {
            name = "BlendTree_" + parameter,
            blendType = BlendTreeType.Simple1D,
            blendParameter = parameter,
            useAutomaticThresholds = false,
        };
        AssetDatabase.AddObjectToAsset(tree, controller);
        tree.AddChild(open, 0f);
        tree.AddChild(grip, 1f);

        AnimatorState state = layers[index].stateMachine.AddState("Ouverte / prise");
        state.motion = tree;
        layers[index].stateMachine.defaultState = state;
        controller.layers = layers;
    }
}
