using System;
using ElephantHunt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildAudio
{
    private const string AudioRoot = "Assets/ElephantHunt/Audio";
    private const string AnimalPrefabPath = "Assets/ElephantHunt/Prefabs/JungleAnimal.prefab";
    private const string HunterPrefabPath = "Assets/ElephantHunt/Prefabs/Hunter.prefab";
    private const string ScenePath = "Assets/ElephantHunt/Scenes/JungleClearing.unity";

    public static string All()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        string[] animalPaths =
        {
            AudioRoot + "/DeerDeath.wav",
            AudioRoot + "/BoarDeath.wav",
            AudioRoot + "/JaguarDeath.wav",
            AudioRoot + "/TapirDeath.wav",
            AudioRoot + "/CapybaraDeath.wav"
        };
        foreach (string path in animalPaths)
            ConfigureImporter(path, false);
        ConfigureImporter(AudioRoot + "/ArrowRelease.wav", false);
        ConfigureImporter(AudioRoot + "/DreamyJungleLoop.wav", true);

        AudioClip[] animalClips = Array.ConvertAll(animalPaths, LoadClip);
        AudioClip arrowClip = LoadClip(AudioRoot + "/ArrowRelease.wav");
        AudioClip musicClip = LoadClip(AudioRoot + "/DreamyJungleLoop.wav");

        UpdateAnimalPrefab(animalClips);
        UpdateHunterPrefab(arrowClip);
        UpdateSceneMusic(musicClip);
        AssetDatabase.SaveAssets();
        return "Wired 5 animal death clips, arrow release, and looping jungle music.";
    }

    private static void ConfigureImporter(string path, bool music)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null)
            throw new InvalidOperationException($"Missing AudioImporter for {path}.");

        importer.forceToMono = !music;
        importer.loadInBackground = music;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = music ? 0.68f : 1f;
        settings.preloadAudioData = !music;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    private static AudioClip LoadClip(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null)
            throw new InvalidOperationException($"Missing AudioClip at {path}.");
        return clip;
    }

    private static void UpdateAnimalPrefab(AudioClip[] clips)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(AnimalPrefabPath);
        try
        {
            AudioSource source = GetOrAdd<AudioSource>(root);
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 2f;
            source.maxDistance = 28f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.dopplerLevel = 0f;
            source.volume = 0.78f;

            AnimalAudio audio = GetOrAdd<AnimalAudio>(root);
            SetArray(audio, "deathClips", clips);
            PrefabUtility.SaveAsPrefabAsset(root, AnimalPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateHunterPrefab(AudioClip arrowClip)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(HunterPrefabPath);
        try
        {
            AudioSource source = GetOrAdd<AudioSource>(root);
            source.playOnAwake = false;
            source.spatialBlend = 0.45f;
            source.dopplerLevel = 0f;
            source.volume = 0.72f;

            HunterAudio audio = GetOrAdd<HunterAudio>(root);
            SetObject(audio, "arrowRelease", arrowClip);
            PrefabUtility.SaveAsPrefabAsset(root, HunterPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateSceneMusic(AudioClip musicClip)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException($"Expected active scene {ScenePath}, got {scene.path}.");

        GameObject musicObject = GameObject.Find("JungleMusic");
        if (musicObject == null)
            musicObject = new GameObject("JungleMusic");

        AudioSource source = GetOrAdd<AudioSource>(musicObject);
        source.clip = musicClip;
        source.loop = true;
        source.playOnAwake = true;
        source.spatialBlend = 0f;
        source.volume = 0.24f;
        source.priority = 160;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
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
            throw new InvalidOperationException($"Missing serialized property {target.GetType().Name}.{propertyName}.");
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray<T>(UnityEngine.Object target, string propertyName, T[] values) where T : UnityEngine.Object
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing serialized property {target.GetType().Name}.{propertyName}.");
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
