using System.IO;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

public static class AddressablesPart2Setup
{
    private const string DataPath = "Assets/AddressableAssetsData";
    private const string ContentRoot = "Assets/AddressableContent";
    private const string PcFolder = ContentRoot + "/PCVR";
    private const string QuestFolder = ContentRoot + "/Quest";
    private const string QuestMaterialsFolder = QuestFolder + "/Materials";

    [MenuItem("Fruit Ninja VR/Part 2/Configure Addressables and Variants")]
    public static void Configure()
    {
        EnsureConfigured();
        Debug.Log("Part 2 Addressables groups and platform variants are ready.");
    }

    public static void EnsureConfigured()
    {
        EnsureFolders();
        CreatePlatformVariants();

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            settings = AddressableAssetSettings.Create(DataPath, "AddressableAssetSettings", true, true);
            if (settings == null)
            {
                throw new BuildFailedException("Unity could not create the Addressables settings asset.");
            }

            AddressableAssetSettingsDefaultObject.Settings = settings;
        }

        AddressableAssetGroup pcFx = GetOrCreateGroup(settings, "FX_PCVR");
        AddressableAssetGroup questFx = GetOrCreateGroup(settings, "FX_Quest");
        AddressableAssetGroup pcPrefabs = GetOrCreateGroup(settings, "Prefabs_PCVR");
        AddressableAssetGroup questPrefabs = GetOrCreateGroup(settings, "Prefabs_Quest");

        AddEntry(settings, pcFx, PcFolder + "/JuiceFx_PC.prefab", RuntimePoolService.PcJuiceAddress, "pcvr");
        AddEntry(settings, pcFx, PcFolder + "/ExplosionFx_PC.prefab", RuntimePoolService.PcExplosionAddress, "pcvr");
        AddEntry(settings, questFx, QuestFolder + "/JuiceFx_Quest.prefab", RuntimePoolService.QuestJuiceAddress, "quest");
        AddEntry(settings, questFx, QuestFolder + "/ExplosionFx_Quest.prefab", RuntimePoolService.QuestExplosionAddress, "quest");
        AddEntry(settings, pcPrefabs, PcFolder + "/Apple_PC.prefab", RuntimePoolService.PcAppleAddress, "pcvr");
        AddEntry(settings, questPrefabs, QuestFolder + "/Apple_Quest.prefab", RuntimePoolService.QuestAppleAddress, "quest");

        settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, settings, true, true);
        AssetDatabase.SaveAssets();
    }

    public static void SetBuildGroups(BuildTarget target)
    {
        EnsureConfigured();
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        bool isQuest = target == BuildTarget.Android;
        SetIncluded(settings, "FX_PCVR", !isQuest);
        SetIncluded(settings, "Prefabs_PCVR", !isQuest);
        SetIncluded(settings, "FX_Quest", isQuest);
        SetIncluded(settings, "Prefabs_Quest", isQuest);
        AssetDatabase.SaveAssets();
    }

    public static void EnableAllGroups()
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            return;
        }

        SetIncluded(settings, "FX_PCVR", true);
        SetIncluded(settings, "Prefabs_PCVR", true);
        SetIncluded(settings, "FX_Quest", true);
        SetIncluded(settings, "Prefabs_Quest", true);
        AssetDatabase.SaveAssets();
    }

    private static void EnsureFolders()
    {
        CreateFolder("Assets", "AddressableContent");
        CreateFolder(ContentRoot, "PCVR");
        CreateFolder(ContentRoot, "Quest");
        CreateFolder(QuestFolder, "Materials");
        CreateFolder("Assets", "AddressableAssetsData");
        AssetDatabase.Refresh();
    }

    private static void CreateFolder(string parent, string folderName)
    {
        string path = parent + "/" + folderName;
        if (!AssetDatabase.IsValidFolder(path))
        {
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }

    private static void CreatePlatformVariants()
    {
        CopyPrefab("Assets/Prefabs/Fx/JuiceFx.prefab", PcFolder + "/JuiceFx_PC.prefab", false, false);
        CopyPrefab("Assets/Prefabs/Fx/ExplosionFx.prefab", PcFolder + "/ExplosionFx_PC.prefab", false, false);
        CopyPrefab("Assets/Prefabs/Fx/JuiceFx.prefab", QuestFolder + "/JuiceFx_Quest.prefab", true, false);
        CopyPrefab("Assets/Prefabs/Fx/ExplosionFx.prefab", QuestFolder + "/ExplosionFx_Quest.prefab", true, false);
        CopyPrefab("Assets/Prefabs/Fruits/apple.prefab", PcFolder + "/Apple_PC.prefab", false, true);
        CopyPrefab("Assets/Prefabs/Fruits/apple.prefab", QuestFolder + "/Apple_Quest.prefab", true, true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void CopyPrefab(string sourcePath, string destinationPath, bool questVariant, bool apple)
    {
        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Addressable source prefab was not found.", sourcePath);
        }

        if (!File.Exists(destinationPath) && !AssetDatabase.CopyAsset(sourcePath, destinationPath))
        {
            throw new BuildFailedException("Unity could not create the platform prefab at " + destinationPath);
        }

        GameObject prefabContents = PrefabUtility.LoadPrefabContents(destinationPath);
        try
        {
            prefabContents.name = Path.GetFileNameWithoutExtension(destinationPath);
            if (questVariant)
            {
                OptimizeForQuest(prefabContents, apple);
            }
            else
            {
                SetPcVisualQuality(prefabContents, apple);
            }

            PrefabUtility.SaveAsPrefabAsset(prefabContents, destinationPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    private static void SetPcVisualQuality(GameObject root, bool apple)
    {
        if (!apple)
        {
            return;
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].shadowCastingMode = ShadowCastingMode.On;
            renderers[i].receiveShadows = true;
            renderers[i].lightProbeUsage = LightProbeUsage.BlendProbes;
            renderers[i].reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
        }
    }

    private static void OptimizeForQuest(GameObject root, bool apple)
    {
        ParticleSystem[] particles = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particles.Length; i++)
        {
            ParticleSystem.MainModule main = particles[i].main;
            main.maxParticles = Mathf.Max(8, Mathf.CeilToInt(main.maxParticles * 0.6f));

            ParticleSystem.EmissionModule emission = particles[i].emission;
            if (emission.rateOverTime.mode == ParticleSystemCurveMode.Constant)
            {
                emission.rateOverTime = emission.rateOverTime.constant * 0.6f;
            }

            ParticleSystemRenderer particleRenderer = particles[i].GetComponent<ParticleSystemRenderer>();
            if (particleRenderer != null)
            {
                particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
                particleRenderer.receiveShadows = false;
                particleRenderer.lightProbeUsage = LightProbeUsage.Off;
                particleRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            ParticleSystem.CollisionModule collision = particles[i].collision;
            collision.enabled = false;
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].shadowCastingMode = ShadowCastingMode.Off;
            renderers[i].receiveShadows = false;
            renderers[i].lightProbeUsage = LightProbeUsage.Off;
            renderers[i].reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderers[i].motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        if (apple)
        {
            SetQuestAppleMaterials(root);
        }
    }

    private static void SetQuestAppleMaterials(GameObject root)
    {
        Shader questShader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (questShader == null)
        {
            questShader = Shader.Find("Universal Render Pipeline/Unlit");
        }

        if (questShader == null)
        {
            throw new BuildFailedException("A URP Simple Lit or Unlit shader is required for the Quest apple variant.");
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
        {
            Material[] sourceMaterials = renderers[rendererIndex].sharedMaterials;
            Material[] questMaterials = new Material[sourceMaterials.Length];
            for (int materialIndex = 0; materialIndex < sourceMaterials.Length; materialIndex++)
            {
                string materialPath = QuestMaterialsFolder + "/Apple_Quest_" + rendererIndex + "_" + materialIndex + ".mat";
                Material questMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (questMaterial == null)
                {
                    questMaterial = new Material(questShader);
                    Material source = sourceMaterials[materialIndex];
                    if (source != null)
                    {
                        if (source.HasProperty("_BaseColor"))
                        {
                            questMaterial.SetColor("_BaseColor", source.GetColor("_BaseColor"));
                        }
                        else if (source.HasProperty("_Color"))
                        {
                            questMaterial.color = source.color;
                        }

                        Texture baseTexture = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : source.mainTexture;
                        if (baseTexture != null)
                        {
                            if (questMaterial.HasProperty("_BaseMap"))
                            {
                                questMaterial.SetTexture("_BaseMap", baseTexture);
                            }
                            else
                            {
                                questMaterial.mainTexture = baseTexture;
                            }
                        }
                    }

                    if (questMaterial.HasProperty("_Smoothness"))
                    {
                        questMaterial.SetFloat("_Smoothness", 0f);
                    }

                    AssetDatabase.CreateAsset(questMaterial, materialPath);
                }

                questMaterials[materialIndex] = questMaterial;
            }

            renderers[rendererIndex].sharedMaterials = questMaterials;
        }
    }

    private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string groupName)
    {
        AddressableAssetGroup group = settings.FindGroup(groupName);
        if (group == null)
        {
            group = settings.CreateGroup(
                groupName,
                false,
                false,
                true,
                null,
                typeof(BundledAssetGroupSchema),
                typeof(ContentUpdateGroupSchema));
        }

        BundledAssetGroupSchema bundledSchema = group.GetSchema<BundledAssetGroupSchema>();
        bundledSchema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
        bundledSchema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
        bundledSchema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
        bundledSchema.IncludeInBuild = true;
        return group;
    }

    private static void AddEntry(AddressableAssetSettings settings, AddressableAssetGroup group, string assetPath, string address, string label)
    {
        string guid = AssetDatabase.AssetPathToGUID(assetPath);
        if (string.IsNullOrEmpty(guid))
        {
            throw new BuildFailedException("Addressable asset is missing or has no GUID: " + assetPath);
        }

        AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
        entry.address = address;
        settings.AddLabel(label);
        entry.labels.Add(label);
    }

    private static void SetIncluded(AddressableAssetSettings settings, string groupName, bool include)
    {
        AddressableAssetGroup group = settings.FindGroup(groupName);
        if (group == null)
        {
            throw new BuildFailedException("Addressables group was not found: " + groupName);
        }

        BundledAssetGroupSchema schema = group.GetSchema<BundledAssetGroupSchema>();
        if (schema == null)
        {
            throw new BuildFailedException("Addressables group is missing its bundled asset schema: " + groupName);
        }

        schema.IncludeInBuild = include;
    }
}
