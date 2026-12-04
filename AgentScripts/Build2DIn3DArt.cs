using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ElephantHunt;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class Build2DIn3DArt
{
    private const string SourceRoot = "Assets/ElephantHunt/Art/Sources";
    private const string SheetRoot = "Assets/ElephantHunt/Art/Sheets";
    private const string PrefabRoot = "Assets/ElephantHunt/Prefabs";
    private const int CellSize = 128;
    private const int CellPadding = 6;

    private const string HunterSheet = SheetRoot + "/HunterSheet_128px.png";
    private const string HunterAimSheet = SheetRoot + "/HunterAimDirections_128px.png";
    private const string HunterForwardIndicatorSheet = SheetRoot + "/HunterForwardIndicator_128px.png";
    private const string AnimalSheet = SheetRoot + "/AnimalSheet_128px.png";
    private const string AnimalHitSheet = SheetRoot + "/AnimalHitSheet_128px.png";
    private const string ElephantSheet = SheetRoot + "/ElephantHit_128px.png";
    private const string JungleSheet = SheetRoot + "/JungleAtlas_128px.png";

    public static string All()
    {
        Directory.CreateDirectory(SheetRoot);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        RepackGrid(SourceRoot + "/HunterSheet_Source.png", HunterSheet, 8, 6, true);
        RepackGrid(SourceRoot + "/HunterAimAngles_Source.png", HunterAimSheet, 4, 2, true);
        RepackGrid(SourceRoot + "/HunterForwardIndicator_Source.png", HunterForwardIndicatorSheet, 1, 1, true);
        RepackGrid(SourceRoot + "/AnimalSheet_Source.png", AnimalSheet, 8, 10, true, 2);
        RepackGrid(SourceRoot + "/AnimalHitSheet_Source.png", AnimalHitSheet, 5, 2, true);
        RepackGrid(SourceRoot + "/ElephantHit_Source.png", ElephantSheet, 1, 1, true);
        RepackGrid(SourceRoot + "/JungleAtlas_Source.png", JungleSheet, 5, 4, false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        SliceGrid(HunterSheet, "Hunter", 8, 6);
        SliceGrid(HunterAimSheet, "HunterAim", 4, 2);
        SliceGrid(HunterForwardIndicatorSheet, "HunterForwardIndicator", 1, 1);
        SliceGrid(AnimalSheet, "Animal", 8, 10);
        SliceGrid(AnimalHitSheet, "AnimalHit", 5, 2);
        SliceGrid(ElephantSheet, "ElephantHit", 1, 1);
        SliceGrid(JungleSheet, "Jungle", 5, 4);

        Sprite[] hunterSprites = LoadSprites(HunterSheet, 48);
        Sprite[] hunterAimSprites = LoadSprites(HunterAimSheet, 8);
        Sprite hunterForwardIndicatorSprite = LoadSprites(HunterForwardIndicatorSheet, 1)[0];
        Sprite[] animalSprites = LoadSprites(AnimalSheet, 80);
        Sprite[] animalHitSprites = LoadSprites(AnimalHitSheet, 10);
        Sprite[] elephantSprites = LoadSprites(ElephantSheet, 1);
        Sprite[] jungleSprites = LoadSprites(JungleSheet, 20);

        UpdateHunterForwardIndicatorPrefab(hunterForwardIndicatorSprite);
        UpdateHunterPrefab(hunterSprites, hunterAimSprites);
        UpdateAnimalPrefab(animalSprites, animalHitSprites);
        UpdateElephantPrefab(elephantSprites[0]);
        UpdateVegetationPrefab(PrefabRoot + "/JungleTree.prefab", jungleSprites.Take(10).ToArray(), new Vector3(6f, 7f, 1f));
        UpdateVegetationPrefab(PrefabRoot + "/JungleBush.prefab", jungleSprites.Skip(10).Take(10).ToArray(), new Vector3(3.2f, 2.8f, 1f));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return $"{hunterSprites.Length} hunter, {hunterAimSprites.Length} direct aim, 1 forward indicator, {animalSprites.Length} animal, {animalHitSprites.Length} hit, {elephantSprites.Length} elephant, {jungleSprites.Length} jungle sprites";
    }

    public static string AnimalsOnly()
    {
        Directory.CreateDirectory(SheetRoot);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        RepackGrid(SourceRoot + "/AnimalSheet_Source.png", AnimalSheet, 8, 10, true, 2);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        SliceGrid(AnimalSheet, "Animal", 8, 10);
        Sprite[] animalSprites = LoadSprites(AnimalSheet, 80);
        Sprite[] animalHitSprites = LoadSprites(AnimalHitSheet, 10);
        UpdateAnimalPrefab(animalSprites, animalHitSprites);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return $"{animalSprites.Length} consistently scaled animal sprites";
    }

    private static void RepackGrid(
        string sourcePath,
        string targetPath,
        int columns,
        int rows,
        bool componentBased,
        int sharedScaleRows = 1)
    {
        var sourceImporter = AssetImporter.GetAtPath(sourcePath) as TextureImporter;
        if (sourceImporter == null)
            throw new InvalidOperationException($"Missing texture importer for {sourcePath}.");

        sourceImporter.textureCompression = TextureImporterCompression.Uncompressed;
        sourceImporter.maxTextureSize = 4096;
        sourceImporter.npotScale = TextureImporterNPOTScale.None;
        sourceImporter.isReadable = true;
        sourceImporter.mipmapEnabled = false;
        sourceImporter.SaveAndReimport();

        Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(sourcePath);
        Color32[] sourcePixels = source.GetPixels32();
        int targetWidth = columns * CellSize;
        int targetHeight = rows * CellSize;
        var targetPixels = new Color32[targetWidth * targetHeight];
        List<RectInt> spriteBounds = componentBased
            ? FindComponentBounds(sourcePixels, source.width, source.height, columns, rows)
            : FindGridBounds(sourcePixels, source.width, source.height, columns, rows);

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                RectInt bounds = spriteBounds[row * columns + column];
                if (bounds.width == 0 || bounds.height == 0)
                    continue;

                int scaleGroupStart = row / sharedScaleRows * sharedScaleRows;
                int scaleGroupEnd = Mathf.Min(rows, scaleGroupStart + sharedScaleRows);
                int widest = bounds.width;
                int tallest = bounds.height;
                for (int scaleRow = scaleGroupStart; scaleRow < scaleGroupEnd; scaleRow++)
                {
                    for (int scaleColumn = 0; scaleColumn < columns; scaleColumn++)
                    {
                        RectInt candidate = spriteBounds[scaleRow * columns + scaleColumn];
                        widest = Mathf.Max(widest, candidate.width);
                        tallest = Mathf.Max(tallest, candidate.height);
                    }
                }

                float scale = Mathf.Min(
                    (CellSize - CellPadding * 2f) / widest,
                    (CellSize - CellPadding * 2f) / tallest);
                int drawWidth = Mathf.Max(1, Mathf.RoundToInt(bounds.width * scale));
                int drawHeight = Mathf.Max(1, Mathf.RoundToInt(bounds.height * scale));
                int drawX = column * CellSize + (CellSize - drawWidth) / 2;
                int targetCellY = (rows - row - 1) * CellSize;
                int drawY = targetCellY + CellPadding;

                for (int y = 0; y < drawHeight; y++)
                {
                    float sourceY = bounds.yMin + ((y + 0.5f) * bounds.height / drawHeight) - 0.5f;
                    for (int x = 0; x < drawWidth; x++)
                    {
                        float sourceX = bounds.xMin + ((x + 0.5f) * bounds.width / drawWidth) - 0.5f;
                        targetPixels[(drawY + y) * targetWidth + drawX + x] =
                            SampleBilinear(sourcePixels, source.width, source.height, sourceX, sourceY);
                    }
                }
            }
        }

        var target = new Texture2D(targetWidth, targetHeight, TextureFormat.RGBA32, false, false);
        target.SetPixels32(targetPixels);
        target.Apply(false, false);
        File.WriteAllBytes(Path.GetFullPath(targetPath), target.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(target);

        sourceImporter.isReadable = false;
        sourceImporter.SaveAndReimport();
    }

    private static List<RectInt> FindGridBounds(
        Color32[] pixels,
        int width,
        int height,
        int columns,
        int rows)
    {
        var result = new List<RectInt>(columns * rows);
        for (int row = 0; row < rows; row++)
        {
            int yMin = (rows - row - 1) * height / rows;
            int yMax = (rows - row) * height / rows;
            for (int column = 0; column < columns; column++)
            {
                int xMin = column * width / columns;
                int xMax = (column + 1) * width / columns;
                result.Add(FindAlphaBounds(pixels, width, xMin, yMin, xMax, yMax));
            }
        }
        return result;
    }

    private static List<RectInt> FindComponentBounds(
        Color32[] pixels,
        int width,
        int height,
        int columns,
        int rows)
    {
        int expectedCount = columns * rows;
        List<PixelComponent> components = FindComponents(pixels, width, height);
        if (components.Count < expectedCount)
            throw new InvalidOperationException($"Expected {expectedCount} sprite components, found {components.Count}.");

        components.Sort((a, b) => b.area.CompareTo(a.area));
        PixelComponent[] main = components.Take(expectedCount).ToArray();
        RectInt[] expandedBounds = main.Select(component => component.bounds).ToArray();
        float maxAccessoryDistance = Mathf.Max(width / (float)columns, height / (float)rows) * 0.8f;
        float maxAccessoryDistanceSquared = maxAccessoryDistance * maxAccessoryDistance;

        foreach (PixelComponent accessory in components.Skip(expectedCount))
        {
            if (accessory.area < 64)
                continue;

            int nearest = 0;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < main.Length; i++)
            {
                float distance = (accessory.center - main[i].center).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = i;
                    nearestDistance = distance;
                }
            }

            if (nearestDistance <= maxAccessoryDistanceSquared)
                expandedBounds[nearest] = Union(expandedBounds[nearest], accessory.bounds);
        }

        var entries = main
            .Select((component, index) => new ComponentEntry(component.center, expandedBounds[index]))
            .OrderByDescending(entry => entry.center.y)
            .ToArray();
        var ordered = new List<RectInt>(expectedCount);
        for (int row = 0; row < rows; row++)
        {
            ordered.AddRange(entries
                .Skip(row * columns)
                .Take(columns)
                .OrderBy(entry => entry.center.x)
                .Select(entry => entry.bounds));
        }
        return ordered;
    }

    private static List<PixelComponent> FindComponents(Color32[] pixels, int width, int height)
    {
        var components = new List<PixelComponent>();
        var visited = new bool[pixels.Length];
        var stack = new Stack<int>();

        for (int start = 0; start < pixels.Length; start++)
        {
            if (visited[start] || pixels[start].a <= 8)
                continue;

            int area = 0;
            int xMin = width;
            int yMin = height;
            int xMax = -1;
            int yMax = -1;
            visited[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int current = stack.Pop();
                int x = current % width;
                int y = current / width;
                area++;
                xMin = Mathf.Min(xMin, x);
                yMin = Mathf.Min(yMin, y);
                xMax = Mathf.Max(xMax, x);
                yMax = Mathf.Max(yMax, y);

                for (int deltaY = -1; deltaY <= 1; deltaY++)
                {
                    int nextY = y + deltaY;
                    if (nextY < 0 || nextY >= height)
                        continue;
                    for (int deltaX = -1; deltaX <= 1; deltaX++)
                    {
                        int nextX = x + deltaX;
                        if (nextX < 0 || nextX >= width)
                            continue;
                        int next = nextY * width + nextX;
                        if (visited[next] || pixels[next].a <= 8)
                            continue;
                        visited[next] = true;
                        stack.Push(next);
                    }
                }
            }

            var bounds = new RectInt(xMin, yMin, xMax - xMin + 1, yMax - yMin + 1);
            components.Add(new PixelComponent(area, bounds));
        }
        return components;
    }

    private static RectInt Union(RectInt a, RectInt b)
    {
        int xMin = Mathf.Min(a.xMin, b.xMin);
        int yMin = Mathf.Min(a.yMin, b.yMin);
        int xMax = Mathf.Max(a.xMax, b.xMax);
        int yMax = Mathf.Max(a.yMax, b.yMax);
        return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
    }

    private readonly struct PixelComponent
    {
        public readonly int area;
        public readonly RectInt bounds;
        public readonly Vector2 center;

        public PixelComponent(int area, RectInt bounds)
        {
            this.area = area;
            this.bounds = bounds;
            center = bounds.center;
        }
    }

    private readonly struct ComponentEntry
    {
        public readonly Vector2 center;
        public readonly RectInt bounds;

        public ComponentEntry(Vector2 center, RectInt bounds)
        {
            this.center = center;
            this.bounds = bounds;
        }
    }

    private static RectInt FindAlphaBounds(
        Color32[] pixels,
        int textureWidth,
        int xMin,
        int yMin,
        int xMax,
        int yMax)
    {
        int foundXMin = xMax;
        int foundYMin = yMax;
        int foundXMax = xMin - 1;
        int foundYMax = yMin - 1;

        for (int y = yMin; y < yMax; y++)
        {
            int offset = y * textureWidth;
            for (int x = xMin; x < xMax; x++)
            {
                if (pixels[offset + x].a <= 8)
                    continue;
                foundXMin = Mathf.Min(foundXMin, x);
                foundYMin = Mathf.Min(foundYMin, y);
                foundXMax = Mathf.Max(foundXMax, x);
                foundYMax = Mathf.Max(foundYMax, y);
            }
        }

        if (foundXMax < foundXMin || foundYMax < foundYMin)
            return new RectInt();

        const int sourcePadding = 2;
        foundXMin = Mathf.Max(xMin, foundXMin - sourcePadding);
        foundYMin = Mathf.Max(yMin, foundYMin - sourcePadding);
        foundXMax = Mathf.Min(xMax - 1, foundXMax + sourcePadding);
        foundYMax = Mathf.Min(yMax - 1, foundYMax + sourcePadding);
        return new RectInt(foundXMin, foundYMin, foundXMax - foundXMin + 1, foundYMax - foundYMin + 1);
    }

    private static Color32 SampleBilinear(
        Color32[] pixels,
        int width,
        int height,
        float x,
        float y)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, height - 1);
        int x1 = Mathf.Min(x0 + 1, width - 1);
        int y1 = Mathf.Min(y0 + 1, height - 1);
        float tx = Mathf.Clamp01(x - x0);
        float ty = Mathf.Clamp01(y - y0);

        Color a = Color.Lerp(pixels[y0 * width + x0], pixels[y0 * width + x1], tx);
        Color b = Color.Lerp(pixels[y1 * width + x0], pixels[y1 * width + x1], tx);
        return Color.Lerp(a, b, ty);
    }

    private static void SliceGrid(string assetPath, string prefix, int columns, int rows)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException($"Missing texture importer for {assetPath}.");

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = CellSize;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
            throw new InvalidOperationException($"No sprite data provider for {assetPath}. Operation aborted.");
        dataProvider.InitSpriteEditorDataProvider();

        var editCapability = dataProvider.GetDataProvider<ISpriteFrameEditCapability>();
        if (editCapability == null)
            throw new InvalidOperationException($"Edit capability not supported for {assetPath}. Operation aborted.");
        var capability = editCapability.GetEditCapability();
        if (!capability.HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !capability.HasCapability(EEditCapability.EditSpriteName) ||
            !capability.HasCapability(EEditCapability.EditSpriteRect) ||
            !capability.HasCapability(EEditCapability.EditPivot))
        {
            throw new InvalidOperationException($"Required sprite capabilities not supported for {assetPath}. Operation aborted.");
        }

        var rects = new List<SpriteRect>(columns * rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_r{row:00}_c{column:00}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(column * CellSize, (rows - row - 1) * CellSize, CellSize, CellSize),
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0f)
                });
            }
        }

        dataProvider.SetSpriteRects(rects.ToArray());
        var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameProvider == null)
            throw new InvalidOperationException($"Name/file ID provider not supported for {assetPath}. Operation aborted.");
        nameProvider.SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    private static Sprite[] LoadSprites(string path, int expectedCount)
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
            .ToArray();
        if (sprites.Length != expectedCount)
            throw new InvalidOperationException($"Expected {expectedCount} sprites at {path}, got {sprites.Length}.");
        return sprites;
    }

    private static void UpdateHunterForwardIndicatorPrefab(Sprite sprite)
    {
        const string path = PrefabRoot + "/HunterForwardIndicator.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            var created = new GameObject("HunterForwardIndicator");
            PrefabUtility.SaveAsPrefabAsset(created, path);
            UnityEngine.Object.DestroyImmediate(created);
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform visual = root.transform.Find("Visual");
            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
            }

            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.localScale = new Vector3(2.4f, 2.4f, 1f);
            SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
            renderer.sprite = sprite;
            renderer.sortingOrder = 2;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateHunterPrefab(Sprite[] sprites, Sprite[] aimSprites)
    {
        const string path = PrefabRoot + "/Hunter.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            DisableMeshes(root);
            SpriteRenderer renderer = EnsureSpriteVisual(root.transform, new Vector3(2.7f, 2.7f, 1f), out Transform visual);
            renderer.sprite = sprites[0];
            HunterSpriteAnimator animator = GetOrAdd<HunterSpriteAnimator>(root);
            SetObject(animator, "spriteRenderer", renderer);
            SetArray(animator, "sprites", sprites);
            SetArray(animator, "aimDirectionSprites", new[]
            {
                aimSprites[0], // Front
                aimSprites[7], // Front-left: positive view angle projects left on screen
                aimSprites[6], // Left side
                aimSprites[5], // Back-left
                aimSprites[4], // Back
                aimSprites[3], // Back-right
                aimSprites[2], // Right side
                aimSprites[7]  // Mirrored front-left at runtime
            });

            Transform oldIndicator = root.transform.Find("HunterForwardIndicator");
            if (oldIndicator != null)
                UnityEngine.Object.DestroyImmediate(oldIndicator.gameObject);

            GameObject indicatorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabRoot + "/HunterForwardIndicator.prefab");
            GameObject indicator = (GameObject)PrefabUtility.InstantiatePrefab(indicatorPrefab, root.transform);
            indicator.name = "HunterForwardIndicator";
            indicator.transform.localPosition = new Vector3(0f, 0.035f, 0f);
            indicator.transform.localRotation = Quaternion.identity;
            indicator.transform.localScale = Vector3.one;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateAnimalPrefab(Sprite[] sprites, Sprite[] hitSprites)
    {
        const string path = PrefabRoot + "/JungleAnimal.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            DisableMeshes(root);
            SpriteRenderer renderer = EnsureSpriteVisual(root.transform, new Vector3(2.4f, 2.4f, 1f), out Transform visual);
            renderer.sprite = sprites[0];
            AnimalSpriteAnimator animator = GetOrAdd<AnimalSpriteAnimator>(root);
            SetObject(animator, "spriteRenderer", renderer);
            SetObject(animator, "visual", visual);
            SetObject(animator, "hitbox", root.GetComponent<BoxCollider>());
            SetArray(animator, "sprites", sprites);
            SetArray(animator, "hitSprites", hitSprites);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateElephantPrefab(Sprite sprite)
    {
        const string path = PrefabRoot + "/Elephant.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            DisableMeshes(root);
            SpriteRenderer renderer = EnsureSpriteVisual(root.transform, new Vector3(6.5f, 6.5f, 1f), out _);
            renderer.sprite = sprite;
            SetArray(root.GetComponent<ElephantTarget>(), "revealRenderers", new Renderer[] { renderer });
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void UpdateVegetationPrefab(string path, Sprite[] variants, Vector3 scale)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            DisableMeshes(root);
            SpriteRenderer renderer = EnsureSpriteVisual(root.transform, scale, out _);
            renderer.sprite = variants[0];
            VegetationSpriteVariant variant = GetOrAdd<VegetationSpriteVariant>(root);
            SetObject(variant, "spriteRenderer", renderer);
            SetArray(variant, "variants", variants);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static SpriteRenderer EnsureSpriteVisual(Transform root, Vector3 scale, out Transform visual)
    {
        Transform billboard = root.Find("SpriteBillboard");
        if (billboard == null)
        {
            billboard = new GameObject("SpriteBillboard").transform;
            billboard.SetParent(root, false);
        }
        billboard.localPosition = Vector3.zero;
        GetOrAdd<BillboardSprite>(billboard.gameObject);

        visual = billboard.Find("Visual");
        if (visual == null)
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(billboard, false);
        }
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = scale;
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
        renderer.sortingOrder = 5;
        return renderer;
    }

    private static void DisableMeshes(GameObject root)
    {
        foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            renderer.enabled = false;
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

    private static void SetArray<T>(UnityEngine.Object target, string propertyName, T[] values) where T : UnityEngine.Object
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
            throw new InvalidOperationException($"Missing property {target.GetType().Name}.{propertyName}.");
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
