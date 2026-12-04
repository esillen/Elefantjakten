using System;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class UpdateAnimalAndCamera
{
    private const string ScenePath = "Assets/ElephantHunt/Scenes/JungleClearing.unity";

    public static string All()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException($"Expected active scene {ScenePath}, got {scene.path}.");

        GameObject hunter = Require("Hunter");
        GameObject cameraObject = Require("ElephantEyesCamera");
        GameObject spawnerObject = Require("AnimalSpawner");
        GameObject revealObject = Require("RevealSequence");
        hunter.transform.rotation = Quaternion.identity;

        CameraHunterLook tracking = cameraObject.GetComponent<CameraHunterLook>();
        if (tracking == null)
            tracking = cameraObject.AddComponent<CameraHunterLook>();

        AnimalSpawner spawner = spawnerObject.GetComponent<AnimalSpawner>();
        CameraReveal reveal = revealObject.GetComponent<CameraReveal>();
        SetReference(tracking, "target", hunter.transform);
        SetReference(spawner, "hunter", hunter.transform);
        SetReference(reveal, "cameraTracking", tracking);
        UpdateVegetation();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return scene.path;
    }

    private static void UpdateVegetation()
    {
        GameObject ground = Require("ClearingGround");
        ground.transform.localScale = new Vector3(24f, ground.transform.localScale.y, 24f);

        GameObject oldDense = GameObject.Find("DenseJungle");
        if (oldDense != null)
            UnityEngine.Object.DestroyImmediate(oldDense);

        GameObject treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ElephantHunt/Prefabs/JungleTree.prefab");
        GameObject bushPrefab = CreateBushPrefab();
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

    private static GameObject CreateBushPrefab()
    {
        const string path = "Assets/ElephantHunt/Prefabs/JungleBush.prefab";
        Material leaf = AssetDatabase.LoadAssetAtPath<Material>("Assets/ElephantHunt/Materials/Leaf.mat");
        Material leafLight = AssetDatabase.LoadAssetAtPath<Material>("Assets/ElephantHunt/Materials/LeafLight.mat");
        Material wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/ElephantHunt/Materials/Wood.mat");
        var root = new GameObject("JungleBush");
        Primitive("Stem", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.10f, 0.45f, 0.10f), wood);
        Primitive("LeavesA", PrimitiveType.Sphere, root.transform, new Vector3(-0.45f, 0.75f, 0f), new Vector3(0.8f, 0.65f, 0.75f), leaf);
        Primitive("LeavesB", PrimitiveType.Sphere, root.transform, new Vector3(0.4f, 0.8f, 0.1f), new Vector3(0.85f, 0.72f, 0.8f), leafLight);
        Primitive("LeavesC", PrimitiveType.Sphere, root.transform, new Vector3(0f, 1.15f, -0.15f), new Vector3(0.9f, 0.7f, 0.8f), leaf);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        item.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(item.GetComponent<Collider>());
        return item;
    }

    private static GameObject Require(string name)
    {
        GameObject item = GameObject.Find(name);
        if (item == null)
            throw new InvalidOperationException($"Missing scene object {name}.");
        return item;
    }

    private static void SetReference(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing serialized property {target.GetType().Name}.{propertyName}.");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
