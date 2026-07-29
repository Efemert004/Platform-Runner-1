#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class PaintingControlsUISetup
{
    private const string PaintingSceneName =
        "PaintingScenes";

    private const string YellowSpritePath =
        "Assets/ProjectAssets/Sprite/Painting_Yellow.png";
    private const string RedSpritePath =
        "Assets/ProjectAssets/Sprite/Painting_Red.png";
    private const string BlueSpritePath =
        "Assets/ProjectAssets/Sprite/Painting_Blue.png";
    private const string SizeBarSpritePath =
        "Assets/ProjectAssets/Sprite/Painting_SizeBar.png";
    private const string SizeHandleSpritePath =
        "Assets/ProjectAssets/Sprite/Painting_SizeBarCircle.png";

    private static readonly Color Cream =
        new Color32(255, 245, 216, 245);
    private static readonly Color DarkTeal =
        new Color32(6, 91, 82, 255);
    private static readonly Color ShadowColor =
        new Color32(1, 30, 28, 110);

    static PaintingControlsUISetup()
    {
        EditorApplication.delayCall += TryAutomaticSetup;
    }

    [MenuItem(
        "Platform Runner/Setup Painting Controls UI")]
    public static void SetupFromMenu()
    {
        Setup(true);
    }

    private static void TryAutomaticSetup()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene activeScene =
            SceneManager.GetActiveScene();

        if (activeScene.name != PaintingSceneName)
            return;

        Setup(false);
    }

    private static void Setup(bool showMessages)
    {
        Scene activeScene =
            SceneManager.GetActiveScene();

        if (activeScene.name != PaintingSceneName)
        {
            if (showMessages)
            {
                EditorUtility.DisplayDialog(
                    "Painting Controls",
                    "Önce PaintingScenes sahnesini aç.",
                    "Tamam"
                );
            }

            return;
        }

        GameObject existingPanel =
            GameObject.Find("PaintingControlsPanel");

        if (existingPanel != null)
        {
            RepairExistingSlider(existingPanel);

            if (showMessages)
            {
                Selection.activeGameObject =
                    existingPanel;
            }

            return;
        }

        Canvas canvas = FindPaintingCanvas();
        WallPainter wallPainter =
            Object.FindFirstObjectByType<WallPainter>();

        if (canvas == null || wallPainter == null)
        {
            Debug.LogWarning(
                "[PaintingControlsUISetup] " +
                "PaintingUI Canvas veya WallPainter bulunamadı."
            );
            return;
        }

        Sprite yellowSprite =
            LoadUISprite(YellowSpritePath);
        Sprite redSprite =
            LoadUISprite(RedSpritePath);
        Sprite blueSprite =
            LoadUISprite(BlueSpritePath);
        Sprite sizeBarSprite =
            LoadUISprite(SizeBarSpritePath);
        Sprite sizeHandleSprite =
            LoadUISprite(SizeHandleSpritePath);

        if (yellowSprite == null ||
            redSprite == null ||
            blueSprite == null ||
            sizeBarSprite == null ||
            sizeHandleSprite == null)
        {
            Debug.LogError(
                "[PaintingControlsUISetup] " +
                "Painting UI sprite dosyaları yüklenemedi."
            );
            return;
        }

        Sprite panelSprite =
            AssetDatabase.GetBuiltinExtraResource<Sprite>(
                "UI/Skin/Background.psd"
            );

        RectTransform panel = CreateImage(
            "PaintingControlsPanel",
            canvas.transform,
            panelSprite,
            Cream
        ).rectTransform;

        Undo.RegisterCreatedObjectUndo(
            panel.gameObject,
            "Create Painting Controls UI"
        );

        panel.anchorMin = new Vector2(0.5f, 0f);
        panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition =
            new Vector2(0f, 55f);
        panel.sizeDelta =
            new Vector2(880f, 250f);

        Shadow panelShadow =
            panel.gameObject.AddComponent<Shadow>();
        panelShadow.effectColor = ShadowColor;
        panelShadow.effectDistance =
            new Vector2(6f, -8f);
        panelShadow.useGraphicAlpha = true;

        CreateLabel(
            "ColorsLabel",
            panel,
            "COLORS",
            new Vector2(-170f, 78f),
            new Vector2(410f, 55f)
        );

        Button yellowButton = CreateColorButton(
            "YellowButton",
            panel,
            yellowSprite,
            new Vector2(-310f, -18f)
        );

        Button redButton = CreateColorButton(
            "RedButton",
            panel,
            redSprite,
            new Vector2(-170f, -18f)
        );

        Button blueButton = CreateColorButton(
            "BlueButton",
            panel,
            blueSprite,
            new Vector2(-30f, -18f)
        );

        CreateLabel(
            "BrushSizeLabel",
            panel,
            "BRUSH SIZE",
            new Vector2(250f, 78f),
            new Vector2(350f, 55f)
        );

        Slider brushSizeSlider = CreateBrushSlider(
            panel,
            sizeBarSprite,
            sizeHandleSprite
        );

        PaintControlsUI controls =
            panel.gameObject.AddComponent<
                PaintControlsUI>();

        controls.Configure(
            wallPainter,
            yellowButton,
            redButton,
            blueButton,
            brushSizeSlider
        );

        EditorUtility.SetDirty(controls);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Selection.activeGameObject =
            panel.gameObject;

        Debug.Log(
            "[PaintingControlsUISetup] " +
            "Painting controls panel is ready."
        );
    }

    private static Canvas FindPaintingCanvas()
    {
        GameObject namedCanvas =
            GameObject.Find("PaintingUI");

        if (namedCanvas != null &&
            namedCanvas.TryGetComponent(
                out Canvas namedCanvasComponent))
        {
            return namedCanvasComponent;
        }

        return Object.FindFirstObjectByType<Canvas>();
    }

    private static Sprite LoadUISprite(string path)
    {
        TextureImporter importer =
            AssetImporter.GetAtPath(path)
                as TextureImporter;

        if (importer == null)
            return null;

        bool needsReimport =
            importer.textureType !=
                TextureImporterType.Sprite ||
            importer.spriteImportMode !=
                SpriteImportMode.Single ||
            !importer.alphaIsTransparency;

        if (needsReimport)
        {
            importer.textureType =
                TextureImporterType.Sprite;
            importer.spriteImportMode =
                SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(
            path
        );
    }

    private static Image CreateImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Color color)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        imageObject.transform.SetParent(parent, false);

        Image image =
            imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;

        if (sprite != null)
            image.type = Image.Type.Sliced;

        return image;
    }

    private static Button CreateColorButton(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 position)
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );

        buttonObject.transform.SetParent(parent, false);

        RectTransform rect =
            buttonObject.GetComponent<RectTransform>();
        rect.anchorMin =
            new Vector2(0.5f, 0.5f);
        rect.anchorMax =
            new Vector2(0.5f, 0.5f);
        rect.pivot =
            new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta =
            new Vector2(120f, 120f);

        Image image =
            buttonObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;

        Button button =
            buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.navigation =
            new Navigation
            {
                mode = Navigation.Mode.None
            };

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor =
            new Color(1f, 1f, 1f, 0.85f);
        colors.pressedColor =
            new Color(0.82f, 0.82f, 0.82f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        return button;
    }

    private static Slider CreateBrushSlider(
        Transform parent,
        Sprite barSprite,
        Sprite handleSprite)
    {
        GameObject sliderObject = new GameObject(
            "BrushSizeSlider",
            typeof(RectTransform),
            typeof(Slider)
        );

        sliderObject.transform.SetParent(parent, false);

        RectTransform sliderRect =
            sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin =
            new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax =
            new Vector2(0.5f, 0.5f);
        sliderRect.pivot =
            new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition =
            new Vector2(250f, -20f);
        sliderRect.sizeDelta =
            new Vector2(340f, 80f);

        Image background = CreateImage(
            "Background",
            sliderRect,
            barSprite,
            Color.white
        );
        background.type = Image.Type.Simple;
        background.preserveAspect = true;
        background.raycastTarget = true;
        StretchToParent(
            background.rectTransform,
            new Vector2(0f, 13f),
            new Vector2(0f, -13f)
        );

        GameObject handleAreaObject =
            new GameObject(
                "Handle Slide Area",
                typeof(RectTransform)
            );
        handleAreaObject.transform.SetParent(
            sliderRect,
            false
        );

        RectTransform handleArea =
            handleAreaObject.GetComponent<RectTransform>();
        StretchToParent(
            handleArea,
            new Vector2(35f, 0f),
            new Vector2(-35f, 0f)
        );

        Image handle = CreateImage(
            "Handle",
            handleArea,
            handleSprite,
            Color.white
        );
        handle.type = Image.Type.Simple;
        handle.preserveAspect = true;
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta =
            new Vector2(82f, 82f);

        Slider slider =
            sliderObject.GetComponent<Slider>();
        slider.minValue = 4f;
        slider.maxValue = 80f;
        slider.wholeNumbers = true;
        slider.value = 24f;
        slider.direction =
            Slider.Direction.LeftToRight;
        slider.fillRect = null;
        slider.handleRect =
            handle.rectTransform;
        slider.targetGraphic = handle;
        slider.navigation =
            new Navigation
            {
                mode = Navigation.Mode.None
            };

        return slider;
    }

    private static void RepairExistingSlider(
        GameObject existingPanel)
    {
        Slider slider =
            existingPanel.GetComponentInChildren<Slider>(
                true
            );

        if (slider == null)
            return;

        bool changed = false;

        Transform backgroundTransform =
            slider.transform.Find("Background");

        if (backgroundTransform != null &&
            backgroundTransform.TryGetComponent(
                out Image background) &&
            !background.raycastTarget)
        {
            background.raycastTarget = true;
            EditorUtility.SetDirty(background);
            changed = true;
        }

        if (slider.handleRect != null &&
            slider.handleRect.TryGetComponent(
                out Image handle) &&
            !handle.raycastTarget)
        {
            handle.raycastTarget = true;
            EditorUtility.SetDirty(handle);
            changed = true;
        }

        if (!changed)
            return;

        Scene activeScene =
            SceneManager.GetActiveScene();

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);

        Debug.Log(
            "[PaintingControlsUISetup] " +
            "Brush size slider raycast settings repaired."
        );
    }

    private static void CreateLabel(
        string objectName,
        Transform parent,
        string label,
        Vector2 position,
        Vector2 size)
    {
        GameObject labelObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );

        labelObject.transform.SetParent(parent, false);

        RectTransform rect =
            labelObject.GetComponent<RectTransform>();
        rect.anchorMin =
            new Vector2(0.5f, 0.5f);
        rect.anchorMax =
            new Vector2(0.5f, 0.5f);
        rect.pivot =
            new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TMP_Text text =
            labelObject.GetComponent<TMP_Text>();
        text.text = label;
        text.font =
            TMP_Settings.defaultFontAsset;
        text.fontSize = 30f;
        text.fontStyle = FontStyles.Bold;
        text.color = DarkTeal;
        text.alignment =
            TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    private static void StretchToParent(
        RectTransform rect,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }
}
#endif
