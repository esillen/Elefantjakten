using System;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class ApplyVisualPolish
{
    private const string HunterPrefabPath = "Assets/ElephantHunt/Prefabs/Hunter.prefab";
    private const string GroundPrefabPath = "Assets/ElephantHunt/Prefabs/JungleClearingGround.prefab";
    private const string GroundTexturePath = "Assets/ElephantHunt/Art/Sources/JungleClearingGround_Source.png";
    private const string GroundMaterialPath = "Assets/ElephantHunt/Materials/JungleClearingGround.mat";
    private const string ScenePath = "Assets/ElephantHunt/Scenes/JungleClearing.unity";

    public static string All()
    {
        ConfigureGroundTexture();
        Material groundMaterial = CreateGroundMaterial();
        CreateGroundPrefab(groundMaterial);
        UpdateHunterPrefab();
        UpdateScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return "Updated high arrow spawn, intro speech bubble, and jungle clearing ground";
    }

    private static void ConfigureGroundTexture()
    {
        var importer = AssetImporter.GetAtPath(GroundTexturePath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException($"Missing ground texture at {GroundTexturePath}.");

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
    }

    private static Material CreateGroundMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            throw new InvalidOperationException("URP Lit shader was not found.");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, GroundMaterialPath);
        }
        else
        {
            material.shader = shader;
        }

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(GroundTexturePath);
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void CreateGroundPrefab(Material material)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "JungleClearingGroundVisual";
        try
        {
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>());
            MeshRenderer renderer = ground.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            PrefabUtility.SaveAsPrefabAsset(ground, GroundPrefabPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(ground);
        }
    }

    private static void UpdateHunterPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HunterPrefabPath);
        try
        {
            Transform arrowSpawn = root.transform.Find("AimPivot/ArrowSpawn");
            if (arrowSpawn == null)
                throw new InvalidOperationException("Hunter prefab is missing AimPivot/ArrowSpawn.");
            Vector3 spawnPosition = arrowSpawn.localPosition;
            spawnPosition.y = 0.45f;
            arrowSpawn.localPosition = spawnPosition;

            Transform previousBubble = root.transform.Find("IntroSpeechBubble");
            if (previousBubble != null)
                UnityEngine.Object.DestroyImmediate(previousBubble.gameObject);

            GameObject bubble = CreateSpeechBubble(root.transform);
            HunterController controller = root.GetComponent<HunterController>();
            HunterIntroSequence intro = GetOrAdd<HunterIntroSequence>(root);
            SetObject(intro, "hunterController", controller);
            SetObject(intro, "speechBubble", bubble);
            SetFloat(controller, "speechInterval", 14f);
            SetFloat(controller, "minShotSpeed", 5.5f);
            bubble.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, HunterPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static GameObject CreateSpeechBubble(Transform parent)
    {
        var bubble = new GameObject("IntroSpeechBubble", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(BillboardSprite));
        RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
        bubbleRect.SetParent(parent, false);
        bubbleRect.localPosition = new Vector3(0f, 3.25f, 0f);
        bubbleRect.localScale = Vector3.one * 0.008f;
        bubbleRect.sizeDelta = new Vector2(360f, 110f);

        Canvas canvas = bubble.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.SetParent(bubbleRect, false);
        Stretch(backgroundRect, Vector2.zero, Vector2.zero);
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = new Color(1f, 0.96f, 0.78f, 0.98f);
        backgroundImage.raycastTarget = false;
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (uiSprite != null)
        {
            backgroundImage.sprite = uiSprite;
            backgroundImage.type = Image.Type.Sliced;
        }

        var tail = new GameObject("Tail", typeof(RectTransform), typeof(Image));
        RectTransform tailRect = tail.GetComponent<RectTransform>();
        tailRect.SetParent(bubbleRect, false);
        tailRect.anchorMin = new Vector2(0.5f, 0f);
        tailRect.anchorMax = new Vector2(0.5f, 0f);
        tailRect.pivot = new Vector2(0.5f, 0.5f);
        tailRect.anchoredPosition = new Vector2(-85f, -10f);
        tailRect.sizeDelta = new Vector2(34f, 34f);
        tailRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image tailImage = tail.GetComponent<Image>();
        tailImage.color = backgroundImage.color;
        tailImage.raycastTarget = false;

        var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(bubbleRect, false);
        Stretch(textRect, new Vector2(18f, 12f), new Vector2(-18f, -12f));
        Text text = textObject.GetComponent<Text>();
        text.text = "Jag måste skjuta elefanten!";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 29;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.14f, 0.08f, 0.03f, 1f);
        text.raycastTarget = false;

        return bubble;
    }

    private static void UpdateScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject clearingCollider = GameObject.Find("ClearingGround");
        if (clearingCollider == null)
            throw new InvalidOperationException("Scene is missing ClearingGround.");

        Vector3 colliderPosition = clearingCollider.transform.position;
        colliderPosition.y = -0.55f;
        clearingCollider.transform.position = colliderPosition;
        MeshRenderer colliderRenderer = clearingCollider.GetComponent<MeshRenderer>();
        if (colliderRenderer != null)
            colliderRenderer.enabled = false;

        GameObject previousVisual = GameObject.Find("JungleClearingGroundVisual");
        if (previousVisual != null)
            UnityEngine.Object.DestroyImmediate(previousVisual);

        GameObject groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefabPath);
        GameObject groundVisual = (GameObject)PrefabUtility.InstantiatePrefab(groundPrefab, scene);
        groundVisual.name = "JungleClearingGroundVisual";
        groundVisual.transform.position = new Vector3(0f, -0.08f, 6f);

        AnimalSpawner spawner = UnityEngine.Object.FindAnyObjectByType<AnimalSpawner>();
        if (spawner == null)
            throw new InvalidOperationException("Scene is missing AnimalSpawner.");
        SetVector2(spawner, "clearingCenter", new Vector2(0f, 7f));
        SetFloat(spawner, "clearingHalfWidth", 13f);
        SetFloat(spawner, "clearingHalfDepth", 10f);
        SetFloat(spawner, "bushOvershoot", 1f);
        SetVector2(spawner, "fromBlockedAngleRange", new Vector2(180f, 360f));
        SetVector2(spawner, "toBlockedAngleRange", new Vector2(180f, 360f));
        SetFloat(spawner, "minimumTravelAngle", 80f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void SetObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing property {target.GetType().Name}.{propertyName}.");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(UnityEngine.Object target, string propertyName, float value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing property {target.GetType().Name}.{propertyName}.");
        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetVector2(UnityEngine.Object target, string propertyName, Vector2 value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing property {target.GetType().Name}.{propertyName}.");
        property.vector2Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
