using System;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class UpdateTrajectoryPreview
{
    private const string ScenePath = "Assets/ElephantHunt/Scenes/JungleClearing.unity";
    private const string HunterPrefabPath = "Assets/ElephantHunt/Prefabs/Hunter.prefab";

    public static string All()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException($"Expected active scene {ScenePath}, got {scene.path}.");

        UpdateHunterPrefab();

        GameObject hunter = GameObject.Find("Hunter");
        if (hunter == null)
            throw new InvalidOperationException("Missing scene object Hunter.");

        TrajectoryPreview preview = hunter.GetComponent<TrajectoryPreview>();
        if (preview == null)
            preview = hunter.AddComponent<TrajectoryPreview>();
        SetReference(hunter.GetComponent<HunterController>(), "trajectoryPreview", preview);

        GameHud hud = UnityEngine.Object.FindAnyObjectByType<GameHud>();
        Transform oldCrosshair = hud.transform.Find("Crosshair");
        if (oldCrosshair != null)
            UnityEngine.Object.DestroyImmediate(oldCrosshair.gameObject);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return scene.path;
    }

    private static void UpdateHunterPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HunterPrefabPath);
        try
        {
            TrajectoryPreview preview = root.GetComponent<TrajectoryPreview>();
            if (preview == null)
                preview = root.AddComponent<TrajectoryPreview>();
            SetReference(root.GetComponent<HunterController>(), "trajectoryPreview", preview);
            PrefabUtility.SaveAsPrefabAsset(root, HunterPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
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
