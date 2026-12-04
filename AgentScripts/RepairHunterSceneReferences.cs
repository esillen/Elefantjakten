using System;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RepairHunterSceneReferences
{
    private const string ScenePath = "Assets/ElephantHunt/Scenes/JungleClearing.unity";

    public static string All()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException($"Expected active scene {ScenePath}, got {scene.path}.");

        HunterController hunter = UnityEngine.Object.FindAnyObjectByType<HunterController>(FindObjectsInactive.Include);
        GameState gameState = UnityEngine.Object.FindAnyObjectByType<GameState>(FindObjectsInactive.Include);
        GameHud hud = UnityEngine.Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include);

        if (hunter == null || gameState == null || hud == null)
            throw new InvalidOperationException("HunterController, GameState, or GameHud is missing from the active scene.");

        SetReference(hunter, "gameState", gameState);
        SetReference(hunter, "hud", hud);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Reconnected HunterController.gameState and HunterController.hud.";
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
