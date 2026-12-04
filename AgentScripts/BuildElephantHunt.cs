using System;
using System.Collections.Generic;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildElephantHunt
{
    private const string Root = "Assets/ElephantHunt";
    private const string Prefabs = Root + "/Prefabs";
    private const string Materials = Root + "/Materials";
    private const string Scenes = Root + "/Scenes";

    public static string All()
    {
        EnsureFolder(Root);
        EnsureFolder(Prefabs);
        EnsureFolder(Materials);
        EnsureFolder(Scenes);

        var mats = CreateMaterials();
        CreateArrowPrefab(mats);
        CreateAnimalPrefab(mats);
        CreateTreePrefab(mats);
        CreateBushPrefab(mats);
        ArrowProjectile arrowAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Arrow.prefab").GetComponent<ArrowProjectile>();
        CreateHunterPrefab(mats, arrowAsset);
        CreateElephantPrefab(mats);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        GameObject animalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/JungleAnimal.prefab");
        GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/JungleTree.prefab");
        GameObject bushPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/JungleBush.prefab");
        GameObject hunterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Hunter.prefab");
        GameObject elephantPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/Elephant.prefab");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "JungleClearing";
        BuildLighting();
        BuildClearing(mats, treePrefab, bushPrefab);

        GameObject elephantObject = (GameObject)PrefabUtility.InstantiatePrefab(elephantPrefab);
        elephantObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        elephantObject.name = "Elephant_Player_Secret";
        ElephantTarget elephant = elephantObject.GetComponent<ElephantTarget>();

        Camera camera = CreateCamera(elephant.transform);
        GameObject hunterObject = (GameObject)PrefabUtility.InstantiatePrefab(hunterPrefab);
        hunterObject.transform.SetPositionAndRotation(new Vector3(0f, 0f, 12f), Quaternion.identity);
        hunterObject.name = "Hunter";
        HunterController hunter = hunterObject.GetComponent<HunterController>();
        CameraHunterLook cameraTracking = camera.GetComponent<CameraHunterLook>();
        SetReference(cameraTracking, "target", hunter.transform);

        GameHud hud = BuildHud();
        AnimalSpawner spawner = CreateSpawner(animalPrefab.GetComponent<AnimalWalker>(), hunter.transform);
        CameraReveal reveal = CreateReveal(camera, cameraTracking);
        GameState gameState = new GameObject("GameState").AddComponent<GameState>();

        SetReference(gameState, "hud", hud);
        SetReference(gameState, "cameraReveal", reveal);
        SetReference(gameState, "hunter", hunter);
        SetReference(gameState, "animalSpawner", spawner);

        SetReference(hunter, "gameState", gameState);
        SetReference(hunter, "hud", hud);

        string scenePath = Scenes + "/JungleClearing.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Selection.activeObject = gameState;
        return scenePath;
    }

    private static Dictionary<string, Material> CreateMaterials()
    {
        var colors = new Dictionary<string, Color>
        {
            ["Ground"] = new Color(0.20f, 0.30f, 0.12f),
            ["Leaf"] = new Color(0.08f, 0.33f, 0.12f),
            ["LeafLight"] = new Color(0.16f, 0.46f, 0.18f),
            ["Wood"] = new Color(0.28f, 0.13f, 0.06f),
            ["Hunter"] = new Color(0.20f, 0.30f, 0.12f),
            ["Skin"] = new Color(0.62f, 0.39f, 0.24f),
            ["Animal"] = new Color(0.66f, 0.36f, 0.13f),
            ["Elephant"] = new Color(0.38f, 0.43f, 0.44f),
            ["Ivory"] = new Color(0.92f, 0.88f, 0.68f),
            ["Arrow"] = new Color(0.25f, 0.12f, 0.04f),
            ["Stone"] = new Color(0.25f, 0.28f, 0.25f)
        };

        var result = new Dictionary<string, Material>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var pair in colors)
        {
            string path = Materials + "/" + pair.Key + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { color = pair.Value };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.color = pair.Value;
                EditorUtility.SetDirty(material);
            }
            result[pair.Key] = material;
        }
        return result;
    }

    private static ArrowProjectile CreateArrowPrefab(Dictionary<string, Material> mats)
    {
        var root = new GameObject("Arrow");
        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0f, 0.55f);
        collider.size = new Vector3(0.08f, 0.08f, 1.25f);
        var body = root.AddComponent<Rigidbody>();
        body.mass = 0.08f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        ArrowProjectile projectile = root.AddComponent<ArrowProjectile>();

        Primitive("Shaft", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0f, 0.55f), new Vector3(0.035f, 0.55f, 0.035f), mats["Arrow"], Quaternion.Euler(90f, 0f, 0f));
        Primitive("Tip", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 1.14f), Vector3.one * 0.09f, mats["Stone"]);
        Primitive("Fletching", PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0.02f), new Vector3(0.18f, 0.035f, 0.18f), mats["Ivory"]);

        string path = Prefabs + "/Arrow.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Reimport(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ArrowProjectile>();
    }

    private static AnimalWalker CreateAnimalPrefab(Dictionary<string, Material> mats)
    {
        var root = new GameObject("JungleAnimal");
        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 0.45f, 0f);
        collider.size = new Vector3(1.2f, 1.4f, 2.4f);
        AnimalWalker walker = root.AddComponent<AnimalWalker>();

        Primitive("Body", PrimitiveType.Capsule, root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.75f, 0.65f, 1.05f), mats["Animal"], Quaternion.Euler(90f, 0f, 0f));
        Primitive("Head", PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.8f, 1.0f), Vector3.one * 0.48f, mats["Animal"]);
        Primitive("Snout", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.65f, 1.42f), new Vector3(0.35f, 0.25f, 0.45f), mats["Animal"]);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -0.42f : 0.42f;
            float z = i < 2 ? -0.62f : 0.62f;
            Primitive("Leg" + i, PrimitiveType.Cylinder, root.transform, new Vector3(x, 0f, z), new Vector3(0.13f, 0.45f, 0.13f), mats["Animal"]);
        }

        string path = Prefabs + "/JungleAnimal.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Reimport(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<AnimalWalker>();
    }

    private static HunterController CreateHunterPrefab(Dictionary<string, Material> mats, ArrowProjectile arrowPrefab)
    {
        var root = new GameObject("Hunter");
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1f, 0f);
        collider.height = 2f;
        collider.radius = 0.38f;
        TrajectoryPreview trajectoryPreview = root.AddComponent<TrajectoryPreview>();
        HunterController controller = root.AddComponent<HunterController>();

        Primitive("Body", PrimitiveType.Capsule, root.transform, new Vector3(0f, 1.1f, 0f), new Vector3(0.5f, 0.8f, 0.42f), mats["Hunter"]);
        Primitive("Head", PrimitiveType.Sphere, root.transform, new Vector3(0f, 2.15f, 0f), Vector3.one * 0.42f, mats["Skin"]);
        Primitive("Hat", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.55f, 0.08f, 0.55f), mats["Hunter"]);
        Primitive("LegL", PrimitiveType.Cylinder, root.transform, new Vector3(-0.2f, 0.38f, 0f), new Vector3(0.16f, 0.42f, 0.16f), mats["Hunter"]);
        Primitive("LegR", PrimitiveType.Cylinder, root.transform, new Vector3(0.2f, 0.38f, 0f), new Vector3(0.16f, 0.42f, 0.16f), mats["Hunter"]);

        var aimPivot = new GameObject("AimPivot").transform;
        aimPivot.SetParent(root.transform, false);
        aimPivot.localPosition = new Vector3(0f, 1.55f, 0.15f);
        Primitive("Bow", PrimitiveType.Cylinder, aimPivot, new Vector3(0.58f, 0f, 0.65f), new Vector3(0.035f, 0.7f, 0.035f), mats["Wood"]);
        Primitive("Arm", PrimitiveType.Cylinder, aimPivot, new Vector3(0.3f, 0f, 0.28f), new Vector3(0.12f, 0.45f, 0.12f), mats["Skin"], Quaternion.Euler(90f, 0f, 45f));

        var spawn = new GameObject("ArrowSpawn").transform;
        spawn.SetParent(aimPivot, false);
        spawn.localPosition = new Vector3(0.25f, 0f, 1.35f);

        SetReference(controller, "aimPivot", aimPivot);
        SetReference(controller, "arrowSpawn", spawn);
        SetReference(controller, "arrowPrefab", arrowPrefab);
        SetReference(controller, "trajectoryPreview", trajectoryPreview);

        string path = Prefabs + "/Hunter.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Reimport(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<HunterController>();
    }

    private static ElephantTarget CreateElephantPrefab(Dictionary<string, Material> mats)
    {
        var root = new GameObject("Elephant");
        var collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 2.45f, 0.6f);
        collider.height = 4.4f;
        collider.radius = 1.6f;
        ElephantTarget target = root.AddComponent<ElephantTarget>();

        Primitive("Body", PrimitiveType.Sphere, root.transform, new Vector3(0f, 2.0f, -0.35f), new Vector3(1.75f, 1.35f, 2.25f), mats["Elephant"]);
        Primitive("Head", PrimitiveType.Sphere, root.transform, new Vector3(0f, 3.25f, 1.35f), new Vector3(1.35f, 1.2f, 1.25f), mats["Elephant"]);
        Primitive("EarL", PrimitiveType.Sphere, root.transform, new Vector3(-1.25f, 3.35f, 1.2f), new Vector3(0.7f, 1.0f, 0.18f), mats["Elephant"]);
        Primitive("EarR", PrimitiveType.Sphere, root.transform, new Vector3(1.25f, 3.35f, 1.2f), new Vector3(0.7f, 1.0f, 0.18f), mats["Elephant"]);
        Primitive("Trunk", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.85f, 2.35f), new Vector3(0.34f, 1.25f, 0.34f), mats["Elephant"]);
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -0.95f : 0.95f;
            float z = i < 2 ? -1.05f : 0.55f;
            Primitive("Leg" + i, PrimitiveType.Cylinder, root.transform, new Vector3(x, 0.75f, z), new Vector3(0.42f, 0.85f, 0.42f), mats["Elephant"]);
        }
        Primitive("TuskL", PrimitiveType.Cylinder, root.transform, new Vector3(-0.52f, 2.65f, 2.45f), new Vector3(0.09f, 0.65f, 0.09f), mats["Ivory"], Quaternion.Euler(75f, 0f, 0f));
        Primitive("TuskR", PrimitiveType.Cylinder, root.transform, new Vector3(0.52f, 2.65f, 2.45f), new Vector3(0.09f, 0.65f, 0.09f), mats["Ivory"], Quaternion.Euler(75f, 0f, 0f));

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        var serialized = new SerializedObject(target);
        SerializedProperty list = serialized.FindProperty("revealRenderers");
        list.arraySize = renderers.Length;
        for (int i = 0; i < renderers.Length; i++)
            list.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();

        string path = Prefabs + "/Elephant.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Reimport(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ElephantTarget>();
    }

    private static GameObject CreateTreePrefab(Dictionary<string, Material> mats)
    {
        var root = new GameObject("JungleTree");
        Primitive("Trunk", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 2.4f, 0f), new Vector3(0.35f, 2.4f, 0.35f), mats["Wood"]);
        Primitive("CrownA", PrimitiveType.Sphere, root.transform, new Vector3(0f, 5.2f, 0f), new Vector3(1.8f, 1.3f, 1.8f), mats["Leaf"]);
        Primitive("CrownB", PrimitiveType.Sphere, root.transform, new Vector3(-1.1f, 4.8f, 0.2f), new Vector3(1.2f, 1.0f, 1.2f), mats["LeafLight"]);
        Primitive("CrownC", PrimitiveType.Sphere, root.transform, new Vector3(1.1f, 4.9f, -0.1f), new Vector3(1.3f, 1.05f, 1.3f), mats["Leaf"]);

        string path = Prefabs + "/JungleTree.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Reimport(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject CreateBushPrefab(Dictionary<string, Material> mats)
    {
        var root = new GameObject("JungleBush");
        Primitive("Stem", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.10f, 0.45f, 0.10f), mats["Wood"]);
        Primitive("LeavesA", PrimitiveType.Sphere, root.transform, new Vector3(-0.45f, 0.75f, 0f), new Vector3(0.8f, 0.65f, 0.75f), mats["Leaf"]);
        Primitive("LeavesB", PrimitiveType.Sphere, root.transform, new Vector3(0.4f, 0.8f, 0.1f), new Vector3(0.85f, 0.72f, 0.8f), mats["LeafLight"]);
        Primitive("LeavesC", PrimitiveType.Sphere, root.transform, new Vector3(0f, 1.15f, -0.15f), new Vector3(0.9f, 0.7f, 0.8f), mats["Leaf"]);

        string path = Prefabs + "/JungleBush.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Reimport(path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static void BuildLighting()
    {
        var lightObject = new GameObject("Sun");
        Light sun = lightObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.color = new Color(1f, 0.9f, 0.68f);
        lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.35f, 0.48f, 0.38f);
        RenderSettings.ambientEquatorColor = new Color(0.20f, 0.28f, 0.17f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.09f, 0.06f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.29f, 0.40f, 0.27f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
    }

    private static void BuildClearing(Dictionary<string, Material> mats, GameObject treePrefab, GameObject bushPrefab)
    {
        Primitive("ClearingGround", PrimitiveType.Cylinder, null, new Vector3(0f, -0.4f, 6f), new Vector3(24f, 0.4f, 24f), mats["Ground"]);

        var trees = new GameObject("JunglePerimeter").transform;
        for (int i = 0; i < 22; i++)
        {
            float angle = i / 22f * Mathf.PI * 2f;
            float radius = 15f + (i % 3) * 1.1f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0f, 6f + Mathf.Sin(angle) * radius);
            GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
            tree.transform.SetParent(trees);
            tree.transform.position = position;
            tree.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            tree.transform.localScale = Vector3.one * (0.75f + (i % 4) * 0.12f);
        }

        for (int i = 0; i < 10; i++)
        {
            float x = -10f + i * 2.2f;
            float z = i % 2 == 0 ? -3.2f : 16.5f;
            Primitive("Rock" + i, PrimitiveType.Sphere, null, new Vector3(x, 0.1f, z), new Vector3(0.7f, 0.4f, 0.6f), mats["Stone"], Quaternion.Euler(0f, i * 31f, 0f));
        }

        PopulateDenseJungle(treePrefab, bushPrefab);
    }

    private static void PopulateDenseJungle(GameObject treePrefab, GameObject bushPrefab)
    {
        var dense = new GameObject("DenseJungle").transform;
        Vector3 center = new Vector3(0f, 0f, 6f);

        for (int i = 0; i < 42; i++)
        {
            float angle = i / 42f * Mathf.PI * 2f + (i % 3) * 0.05f;
            float radius = 17.5f + (i % 3) * 2.2f;
            GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
            tree.transform.SetParent(dense);
            tree.transform.position = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            tree.transform.rotation = Quaternion.Euler(0f, i * 73f, 0f);
            tree.transform.localScale = Vector3.one * (0.75f + (i % 5) * 0.09f);
        }

        for (int i = 0; i < 96; i++)
        {
            float angle = i / 96f * Mathf.PI * 2f + (i % 5) * 0.035f;
            float radius = 13.5f + (i % 5) * 1.65f;
            GameObject bush = (GameObject)PrefabUtility.InstantiatePrefab(bushPrefab);
            bush.transform.SetParent(dense);
            bush.transform.position = center + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            bush.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
            bush.transform.localScale = Vector3.one * (0.8f + (i % 4) * 0.16f);
        }
    }

    private static Camera CreateCamera(Transform elephant)
    {
        var root = new GameObject("ElephantEyesCamera");
        root.tag = "MainCamera";
        root.transform.SetParent(elephant, false);
        root.transform.localPosition = new Vector3(0f, 3.45f, 2.75f);
        root.transform.localRotation = Quaternion.identity;
        Camera camera = root.AddComponent<Camera>();
        camera.fieldOfView = 62f;
        camera.nearClipPlane = 0.05f;
        root.AddComponent<AudioListener>();
        root.AddComponent<CameraHunterLook>();
        return camera;
    }

    private static CameraReveal CreateReveal(Camera camera, CameraHunterLook cameraTracking)
    {
        var root = new GameObject("RevealSequence");
        CameraReveal reveal = root.AddComponent<CameraReveal>();
        var view = new GameObject("RevealView").transform;
        view.SetParent(root.transform);
        view.position = new Vector3(10.5f, 7.5f, -8.5f);
        var focus = new GameObject("RevealFocus").transform;
        focus.SetParent(root.transform);
        focus.position = new Vector3(0f, 2.4f, 4.7f);
        SetReference(reveal, "targetCamera", camera);
        SetReference(reveal, "cameraTracking", cameraTracking);
        SetReference(reveal, "revealView", view);
        SetReference(reveal, "revealFocus", focus);
        return reveal;
    }

    private static AnimalSpawner CreateSpawner(AnimalWalker animalPrefab, Transform hunter)
    {
        AnimalSpawner spawner = new GameObject("AnimalSpawner").AddComponent<AnimalSpawner>();
        SetReference(spawner, "animalPrefab", animalPrefab);
        SetReference(spawner, "hunter", hunter);
        return spawner;
    }

    private static GameHud BuildHud()
    {
        var canvasObject = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        GameHud hud = canvasObject.AddComponent<GameHud>();

        Text kills = UiText("KillCount", canvasObject.transform, "Antal dödade djur: 0", 34, TextAnchor.UpperLeft);
        Anchor(kills.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(35f, -30f), new Vector2(620f, 70f));

        Text speech = UiText("HunterSpeech", canvasObject.transform, "Jag måste skjuta elefanten!", 46, TextAnchor.MiddleCenter);
        speech.color = new Color(1f, 0.92f, 0.65f);
        speech.fontStyle = FontStyle.Bold;
        Anchor(speech.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1100f, 90f));

        Image endingBackground = UiImage("ChristmasEndingOverlay", canvasObject.transform, new Color(0f, 0f, 0f, 0f), Vector2.zero);
        Anchor(endingBackground.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Text endingText = UiText("ChristmasEndingText", endingBackground.transform, "Du skjöt elefanten! Koden till kupans juljakt är DJUGL", 56, TextAnchor.MiddleCenter);
        endingText.fontStyle = FontStyle.Bold;
        Anchor(endingText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 240f));

        SetReference(hud, "killText", kills);
        SetReference(hud, "speechText", speech);
        SetReference(hud, "christmasEndingOverlay", endingBackground.gameObject);
        SetReference(hud, "christmasEndingBackground", endingBackground);
        SetReference(hud, "christmasEndingText", endingText);
        endingBackground.gameObject.SetActive(false);
        return hud;
    }

    private static Text UiText(string name, Transform parent, string value, int fontSize, TextAnchor alignment)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Text text = rect.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static Image UiImage(string name, Transform parent, Color color, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        Image image = rect.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Anchor(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, Quaternion? localRotation = null)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        if (parent != null)
            item.transform.SetParent(parent, false);
        item.transform.localPosition = localPosition;
        item.transform.localRotation = localRotation ?? Quaternion.identity;
        item.transform.localScale = localScale;
        item.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null)
            UnityEngine.Object.DestroyImmediate(collider);
        return item;
    }

    private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing serialized property {target.GetType().Name}.{propertyName}");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = path.Substring(0, path.LastIndexOf('/'));
        string name = path.Substring(path.LastIndexOf('/') + 1);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static void Reimport(string path)
    {
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
    }
}
