using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the compact top-right FAIL card at runtime. Its palette and proportions
/// match LiveLeaderboardUI, and it respects the device safe area.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RaceManager))]
public sealed class FailCounterUI : MonoBehaviour
{
    public static FailCounterUI Instance { get; private set; }

    private static readonly Color DarkTeal =
        new Color32(6, 91, 82, 255);
    private static readonly Color Cream =
        new Color32(255, 245, 216, 255);
    private static readonly Color Pink =
        new Color32(233, 79, 100, 255);

    [Header("Layout")]
    [SerializeField] private Vector2 referenceResolution =
        new Vector2(1080f, 1920f);
    [SerializeField] private Vector2 cardSize =
        new Vector2(255f, 60f);
    [SerializeField] private Vector2 topRightMargin =
        new Vector2(24f, 40f);

    private RaceManager raceManager;
    private Canvas counterCanvas;
    private RectTransform safeAreaRoot;
    private RectTransform card;
    private TMP_Text countText;
    private Sprite roundedSprite;
    private Texture2D roundedTexture;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private int displayedCount;
    private Coroutine pulseRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        raceManager = GetComponent<RaceManager>();

        BuildInterface();
        ApplySafeArea();
        SetCount(0, false);

        if (raceManager != null && !raceManager.HasStarted)
        {
            counterCanvas.enabled = false;
            raceManager.Started += Show;
        }
    }

    private void Update()
    {
        if (Screen.safeArea != lastSafeArea ||
            Screen.width != lastScreenSize.x ||
            Screen.height != lastScreenSize.y)
        {
            ApplySafeArea();
        }
    }

    public void Show()
    {
        if (counterCanvas != null)
            counterCanvas.enabled = true;
    }

    public void SetCount(int count)
    {
        SetCount(count, true);
    }

    private void SetCount(int count, bool animate)
    {
        int safeCount = Mathf.Max(0, count);
        bool changed = safeCount != displayedCount;
        displayedCount = safeCount;

        if (countText != null)
            countText.SetText(displayedCount.ToString());

        if (animate && changed && isActiveAndEnabled && card != null)
        {
            if (pulseRoutine != null)
                StopCoroutine(pulseRoutine);

            pulseRoutine = StartCoroutine(PulseCard());
        }
    }

    private IEnumerator PulseCard()
    {
        const float duration = 0.18f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float scale = progress < 0.5f
                ? Mathf.Lerp(1f, 1.08f, progress * 2f)
                : Mathf.Lerp(1.08f, 1f, (progress - 0.5f) * 2f);

            card.localScale = Vector3.one * scale;
            yield return null;
        }

        card.localScale = Vector3.one;
        pulseRoutine = null;
    }

    private void BuildInterface()
    {
        CreateRoundedSprite();

        GameObject canvasObject = new GameObject(
            "FailCounterCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        counterCanvas = canvasObject.GetComponent<Canvas>();
        counterCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        counterCanvas.sortingOrder = 21;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        safeAreaRoot = CreateRect("SafeArea", canvasObject.transform);
        StretchToParent(safeAreaRoot);

        Image cardImage = CreateImage(
            "FailCard",
            safeAreaRoot,
            Cream);
        card = cardImage.rectTransform;
        AnchorTopRight(card, cardSize, topRightMargin);

        Shadow shadow = cardImage.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.02f, 0.20f, 0.18f, 0.25f);
        shadow.effectDistance = new Vector2(0f, -6f);
        shadow.useGraphicAlpha = true;

        RectTransform badge = CreateImage(
            "FailBadge",
            card,
            Pink).rectTransform;
        SetLeftRect(badge, 12f, 0f, 64f, 55f);

        TMP_Text warningText = CreateText(
            "Warning",
            badge,
            "!",
            40f,
            Cream,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchToParent(warningText.rectTransform);

        RectTransform labelArea = CreateRect("LabelArea", card);
        SetHorizontalRect(labelArea, 88f, 88f);

        TMP_Text label = CreateText(
            "Label",
            labelArea,
            "FAIL",
            25f,
            DarkTeal,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold);
        StretchToParent(label.rectTransform);

        RectTransform countArea = CreateRect("CountArea", card);
        SetRightRect(countArea, 14f, 0f, 76f, cardSize.y);

        countText = CreateText(
            "Count",
            countArea,
            "0",
            40f,
            Pink,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchToParent(countText.rectTransform);
    }

    private void ApplySafeArea()
    {
        if (safeAreaRoot == null)
            return;

        Rect safeArea = Screen.safeArea;
        float width = Mathf.Max(1f, Screen.width);
        float height = Mathf.Max(1f, Screen.height);

        safeAreaRoot.anchorMin = new Vector2(
            safeArea.xMin / width,
            safeArea.yMin / height);
        safeAreaRoot.anchorMax = new Vector2(
            safeArea.xMax / width,
            safeArea.yMax / height);
        safeAreaRoot.offsetMin = Vector2.zero;
        safeAreaRoot.offsetMax = Vector2.zero;

        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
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
            name = "FailCounterRoundedRectangle",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float nearestX =
                    Mathf.Clamp(x, radius, textureSize - radius - 1f);
                float nearestY =
                    Mathf.Clamp(y, radius, textureSize - radius - 1f);
                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(nearestX, nearestY));
                byte alpha = (byte)Mathf.RoundToInt(
                    Mathf.Clamp01(radius + 0.5f - distance) * 255f);

                pixels[y * textureSize + x] =
                    new Color32(255, 255, 255, alpha);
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
        roundedSprite.name = "FailCounterRoundedRectangle";
        roundedSprite.hideFlags = HideFlags.DontSave;
    }

    private Image CreateImage(
        string objectName,
        Transform parent,
        Color color)
    {
        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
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
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(
        string objectName,
        Transform parent)
    {
        GameObject go = new GameObject(
            objectName,
            typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void AnchorTopRight(
        RectTransform rect,
        Vector2 size,
        Vector2 margin)
    {
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(-margin.x, -margin.y);
    }

    private static void SetLeftRect(
        RectTransform rect,
        float left,
        float bottom,
        float width,
        float height)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition =
            new Vector2(left, bottom);
    }

    private static void SetHorizontalRect(
        RectTransform rect,
        float left,
        float right)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, 0f);
        rect.offsetMax = new Vector2(-right, 0f);
    }

    private static void SetRightRect(
        RectTransform rect,
        float right,
        float bottom,
        float width,
        float height)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition =
            new Vector2(-right, bottom);
    }

    private static void StretchToParent(
        RectTransform rect,
        float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = -Vector2.one * inset;
    }

    private void OnDestroy()
    {
        if (raceManager != null)
            raceManager.Started -= Show;

        if (Instance == this)
            Instance = null;

        if (counterCanvas != null)
            Destroy(counterCanvas.gameObject);

        if (roundedSprite != null)
            Destroy(roundedSprite);

        if (roundedTexture != null)
            Destroy(roundedTexture);
    }
}
