using System;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildChristmasWebEnding
{
    private const string ScenePath = "Assets/ElephantHunt/Scenes/JungleClearing.unity";
    private const string EndingText = "Du skjöt elefanten! Koden till kupans juljakt är DJUGL";

    public static string Build()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException($"Expected active scene {ScenePath}, got {scene.path}.");

        GameHud hud = UnityEngine.Object.FindAnyObjectByType<GameHud>(FindObjectsInactive.Include);
        if (hud == null)
            throw new InvalidOperationException("GameHud is missing from the active scene.");

        Transform chargeBar = hud.transform.Find("ChargeBar");
        if (chargeBar != null)
            UnityEngine.Object.DestroyImmediate(chargeBar.gameObject);

        Transform overlayTransform = hud.transform.Find("ChristmasEndingOverlay");
        GameObject overlayObject;
        if (overlayTransform == null)
        {
            overlayObject = new GameObject(
                "ChristmasEndingOverlay",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(UnityEngine.UI.Image));
            overlayTransform = overlayObject.transform;
            overlayTransform.SetParent(hud.transform, false);
        }
        else
        {
            overlayObject = overlayTransform.gameObject;
        }

        var overlayRect = overlayObject.GetComponent<RectTransform>();
        var background = overlayObject.GetComponent<UnityEngine.UI.Image>();
        if (overlayRect == null || background == null)
            throw new InvalidOperationException("ChristmasEndingOverlay has an invalid UI structure.");

        Stretch(overlayRect);
        background.color = new Color(0f, 0f, 0f, 0f);
        background.raycastTarget = false;

        Transform textTransform = overlayTransform.Find("ChristmasEndingText");
        UnityEngine.UI.Text text;
        if (textTransform == null)
        {
            var textObject = new GameObject(
                "ChristmasEndingText",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(UnityEngine.UI.Text));
            textTransform = textObject.transform;
            textTransform.SetParent(overlayTransform, false);
            text = textObject.GetComponent<UnityEngine.UI.Text>();
        }
        else
        {
            text = textTransform.GetComponent<UnityEngine.UI.Text>();
        }

        if (text == null)
            throw new InvalidOperationException("ChristmasEndingText is missing its Text component.");

        RectTransform textRect = text.rectTransform;
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition = Vector2.zero;
        textRect.sizeDelta = new Vector2(1400f, 240f);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = EndingText;
        text.fontSize = 56;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 1f, 1f, 0f);
        text.raycastTarget = false;

        var serializedHud = new SerializedObject(hud);
        SetReference(serializedHud, "christmasEndingOverlay", overlayObject);
        SetReference(serializedHud, "christmasEndingBackground", background);
        SetReference(serializedHud, "christmasEndingText", text);
        serializedHud.ApplyModifiedPropertiesWithoutUndo();

        overlayTransform.SetAsLastSibling();
        overlayObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return chargeBar == null
            ? "Christmas web ending updated; no ChargeBar remained."
            : "Christmas web ending added and ChargeBar removed.";
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static void SetReference(SerializedObject target, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty property = target.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing serialized property GameHud.{propertyName}.");
        property.objectReferenceValue = value;
    }
}
