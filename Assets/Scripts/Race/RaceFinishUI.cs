using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Ends the race when the human player crosses the finish trigger, pauses the
/// game and shows a working restart button over the game view.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RaceManager))]
public sealed class RaceFinishUI : MonoBehaviour
{
    private static readonly Color OverlayColor = new Color32(5, 40, 45, 145);
    private static readonly Color PanelColor = new Color32(6, 91, 82, 248);
    private static readonly Color ShadowColor = new Color32(1, 30, 28, 150);
    private static readonly Color CreamColor = new Color32(255, 245, 216, 255);
    private static readonly Color CoralColor = new Color32(233, 79, 100, 255);
    private static readonly Color CoralPressedColor = new Color32(196, 53, 75, 255);

    [Header("Text")]
    [SerializeField] private string finishTitle = "FINISH!";
    [SerializeField] private string restartLabel = "RESTART";
    [SerializeField] private string paintingSceneName = "PaintingScenes";

    private RaceManager raceManager;
    private Canvas finishCanvas;
    private Sprite roundedSprite;
    private Texture2D roundedTexture;
    private bool raceEnded;

    private void Awake()
    {
        raceManager = GetComponent<RaceManager>();
    }

    private void OnEnable()
    {
        if (raceManager == null)
            raceManager = GetComponent<RaceManager>();

        raceManager.RacerFinished += HandleRacerFinished;
    }

    private void OnDisable()
    {
        if (raceManager != null)
            raceManager.RacerFinished -= HandleRacerFinished;
    }

    private void OnDestroy()
    {
        if (finishCanvas != null)
            Destroy(finishCanvas.gameObject);

        if (roundedSprite != null)
            Destroy(roundedSprite);

        if (roundedTexture != null)
            Destroy(roundedTexture);

        if (raceEnded)
            Time.timeScale = 1f;
    }

    private void HandleRacerFinished(IRacer racer)
    {
        if (raceEnded || racer == null || !racer.IsPlayer)
            return;

        raceEnded = true;
       Time.timeScale = 1f;

        SceneManager.LoadScene(paintingSceneName);
    }

    public void RestartRace()
    {
        Time.timeScale = 1f;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.buildIndex >= 0)
        {
            SceneManager.LoadScene(activeScene.buildIndex);
            return;
        }

        SceneManager.LoadScene(activeScene.name);
    }

    private void BuildFinishScreen()
    {
        CreateRoundedSprite();

        GameObject canvasObject = new GameObject(
            "RaceFinishCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        finishCanvas = canvasObject.GetComponent<Canvas>();
        finishCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        finishCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Image overlay = CreateImage(
            "DimmedBackground",
            canvasObject.transform,
            OverlayColor,
            false);
        StretchToParent(overlay.rectTransform);

        RectTransform shadow = CreateImage(
            "FinishPanelShadow",
            canvasObject.transform,
            ShadowColor,
            true).rectTransform;
        SetCenteredRect(shadow, new Vector2(540f, 330f), new Vector2(10f, -12f));

        RectTransform panel = CreateImage(
            "FinishPanel",
            canvasObject.transform,
            PanelColor,
            true).rectTransform;
        SetCenteredRect(panel, new Vector2(540f, 330f), Vector2.zero);

        TMP_Text title = CreateText(
            "FinishTitle",
            panel,
            finishTitle,
            72f,
            CreamColor,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        SetTopRect(title.rectTransform, 24f, 28f, 92f);

        int playerRank = raceManager.PlayerRank;
        int racerCount = raceManager.Racers.Count;
        string rankLabel = playerRank > 0
            ? $"RANK  {playerRank} / {racerCount}"
            : "RACE COMPLETE";

        TMP_Text rank = CreateText(
            "FinalRank",
            panel,
            rankLabel,
            34f,
            CreamColor,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        SetTopRect(rank.rectTransform, 24f, 122f, 48f);

        Image buttonImage = CreateImage(
            "RestartButton",
            panel,
            CoralColor,
            true);
        RectTransform buttonRect = buttonImage.rectTransform;
        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0f, 32f);
        buttonRect.sizeDelta = new Vector2(390f, 90f);

        Button restartButton = buttonImage.gameObject.AddComponent<Button>();
        restartButton.targetGraphic = buttonImage;
        restartButton.onClick.AddListener(RestartRace);

        ColorBlock buttonColors = restartButton.colors;
        buttonColors.normalColor = Color.white;
        buttonColors.highlightedColor = new Color32(255, 225, 225, 255);
        buttonColors.pressedColor = CoralPressedColor;
        buttonColors.selectedColor = Color.white;
        buttonColors.colorMultiplier = 1f;
        restartButton.colors = buttonColors;

        TMP_Text buttonText = CreateText(
            "RestartText",
            buttonRect,
            restartLabel,
            43f,
            CreamColor,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchToParent(buttonText.rectTransform, 8f);
    }

    private void CreateRoundedSprite()
    {
        const int textureSize = 64;
        const float radius = 16f;

        roundedTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false)
        {
            name = "FinishUIRoundedRectangle",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float nearestX = Mathf.Clamp(x, radius, textureSize - radius - 1f);
                float nearestY = Mathf.Clamp(y, radius, textureSize - radius - 1f);
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(nearestX, nearestY));
                byte alpha = (byte)Mathf.RoundToInt(
                    Mathf.Clamp01(radius + 0.5f - distance) * 255f);

                pixels[y * textureSize + x] = new Color32(255, 255, 255, alpha);
            }
        }

        roundedTexture.SetPixels32(pixels);
        roundedTexture.Apply(false, true);

        roundedSprite = Sprite.Create(
            roundedTexture,
            new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        roundedSprite.name = "FinishUIRoundedRectangle";
        roundedSprite.hideFlags = HideFlags.DontSave;
    }

    private Image CreateImage(
        string objectName,
        Transform parent,
        Color color,
        bool rounded)
    {
        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = objectName == "RestartButton";

        if (rounded)
        {
            image.sprite = roundedSprite;
            image.type = Image.Type.Sliced;
        }

        return image;
    }

    private static TMP_Text CreateText(
        string objectName,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        FontStyles style)
    {
        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    private static void SetCenteredRect(
        RectTransform rect,
        Vector2 size,
        Vector2 offset)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
    }

    private static void SetTopRect(
        RectTransform rect,
        float horizontalInset,
        float top,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(horizontalInset, -top - height);
        rect.offsetMax = new Vector2(-horizontalInset, -top);
    }

    private static void StretchToParent(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
