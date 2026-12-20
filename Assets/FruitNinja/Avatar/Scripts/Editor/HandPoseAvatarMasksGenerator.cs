using UnityEditor;
using UnityEngine;

// Génère les masques Humanoid qui isolent chaque bras et ses doigts pour les couches d'animation des mains.
public static class HandPoseAvatarMasksGenerator
{
    const string Folder = "Assets/FruitNinja/Avatar/Animations";

    [MenuItem("Tools/Fruit Ninja/Créer les masques de main")]
    public static void CreateMasks()
    {
        EnsureFolder(Folder);
        SaveMask("Mask_Hand_Left", AvatarMaskBodyPart.LeftArm, AvatarMaskBodyPart.LeftFingers);
        SaveMask("Mask_Hand_Right", AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.RightFingers);
        AssetDatabase.SaveAssets();
        Debug.Log("Masques Mask_Hand_Left et Mask_Hand_Right créés dans " + Folder);
    }

    static void SaveMask(string name, params AvatarMaskBodyPart[] includedParts)
    {
        string path = Folder + "/" + name + ".mask";
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
        bool isNew = mask == null;
        if (isNew) mask = new AvatarMask { name = name };

        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
        foreach (AvatarMaskBodyPart part in includedParts)
            mask.SetHumanoidBodyPartActive(part, true);

        if (isNew) AssetDatabase.CreateAsset(mask, path);
        else EditorUtility.SetDirty(mask);
    }

    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
