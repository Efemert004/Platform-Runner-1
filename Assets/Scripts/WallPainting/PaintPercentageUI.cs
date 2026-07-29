using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(TMP_Text))]
public sealed class PaintPercentageUI : MonoBehaviour
{
    private static readonly Color Cream =
        new Color32(255, 245, 216, 255);
    private static readonly Color DarkTeal =
        new Color32(6, 91, 82, 255);
    private static readonly Color Coral =
        new Color32(233, 79, 100, 255);
    private static readonly Color Mint =
        new Color32(129, 230, 190, 150);
    private static readonly Color Shadow =
        new Color32(1, 30, 28, 105);

    private TMP_Text percentageLabel;
    private Image progressFill;
    private RectTransform safeAreaRoot;
    private Sprite roundedSprite;
    private Texture2D roundedTexture;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;
    private bool isBuilt;

    private void Awake()
    {
        Build();
        ApplySafeArea();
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

    public void SetPercentage(float percentage)
    {
        Build();

        float clampedPercentage =
            Mathf.Clamp(percentage, 0f, 100f);

        percentageLabel.text =
            "<b>PAINTED</b>  " +
            $"<color=#{ColorUtility.ToHtmlStringRGB(Coral)}>" +
            $"{clampedPercentage:0.0}%</color>";

        progressFill.fillAmount =
            clampedPercentage / 100f;
    }

    private void Build()
    {
        if (isBuilt)
            return;

        isBuilt = true;
        percentageLabel = GetComponent<TMP_Text>();
        CreateRoundedSprite();

        RectTransform originalRect =
            percentageLabel.rectTransform;
        Transform canvasParent = originalRect.parent;
        int originalSiblingIndex =
            originalRect.GetSiblingIndex();

        safeAreaRoot = CreateRect(
            "PaintPercentageSafeArea",
            canvasParent
        );
        StretchToParent(
            safeAreaRoot,
            Vector2.zero,
            Vector2.zero
        );
        safeAreaRoot.SetSiblingIndex(
            originalSiblingIndex
        );

        RectTransform shadowRect = CreateImage(
            "PaintPercentageShadow",
            safeAreaRoot,
            Shadow
        ).rectTransform;

        SetTopRightCardRect(
            shadowRect,
            new Vector2(-18f, -40f)
        );
        shadowRect.SetSiblingIndex(originalSiblingIndex);

        RectTransform cardRect = CreateImage(
            "PaintPercentageCard",
            safeAreaRoot,
            Cream
        ).rectTransform;

        SetTopRightCardRect(
            cardRect,
            new Vector2(-24f, -32f)
        );
        cardRect.SetSiblingIndex(originalSiblingIndex + 1);

        percentageLabel.transform.SetParent(
            cardRect,
            false
        );

        percentageLabel.rectTransform.anchorMin =
            Vector2.zero;
        percentageLabel.rectTransform.anchorMax =
            Vector2.one;
        percentageLabel.rectTransform.offsetMin =
            new Vector2(92f, 32f);
        percentageLabel.rectTransform.offsetMax =
            new Vector2(-18f, -10f);
        percentageLabel.rectTransform.localScale =
            Vector3.one;

        percentageLabel.alignment =
            TextAlignmentOptions.MidlineLeft;
        percentageLabel.fontSize = 30f;
        percentageLabel.fontStyle =
            FontStyles.Bold;
        percentageLabel.color = DarkTeal;
        percentageLabel.textWrappingMode =
            TextWrappingModes.NoWrap;
        percentageLabel.raycastTarget = false;

        RectTransform badgeRect = CreateImage(
            "PercentageBadge",
            cardRect,
            Coral
        ).rectTransform;

        badgeRect.anchorMin =
            new Vector2(0f, 0.5f);
        badgeRect.anchorMax =
            new Vector2(0f, 0.5f);
        badgeRect.pivot =
            new Vector2(0f, 0.5f);
        badgeRect.anchoredPosition =
            new Vector2(14f, 7f);
        badgeRect.sizeDelta =
            new Vector2(62f, 62f);

        TMP_Text badgeText = CreateText(
            "PercentageSymbol",
            badgeRect,
            "%"
        );
        badgeText.fontSize = 35f;
        badgeText.fontStyle = FontStyles.Bold;
        badgeText.color = Color.white;
        badgeText.alignment =
            TextAlignmentOptions.Center;

        StretchToParent(
            badgeText.rectTransform,
            Vector2.zero,
            Vector2.zero
        );

        RectTransform progressBackground =
            CreateImage(
                "PaintProgressBackground",
                cardRect,
                Mint
            ).rectTransform;

        progressBackground.anchorMin =
            new Vector2(0f, 0f);
        progressBackground.anchorMax =
            new Vector2(1f, 0f);
        progressBackground.pivot =
            new Vector2(0.5f, 0f);
        progressBackground.offsetMin =
            new Vector2(92f, 13f);
        progressBackground.offsetMax =
            new Vector2(-18f, 27f);

        progressFill = CreateImage(
            "PaintProgressFill",
            progressBackground,
            Coral
        );
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod =
            Image.FillMethod.Horizontal;
        progressFill.fillOrigin = 0;
        progressFill.fillAmount = 0f;

        StretchToParent(
            progressFill.rectTransform,
            Vector2.zero,
            Vector2.zero
        );

        ApplySafeArea();
    }

    private static RectTransform CreateRect(
        string objectName,
        Transform parent)
    {
        GameObject rectObject = new GameObject(
            objectName,
            typeof(RectTransform)
        );

        rectObject.transform.SetParent(parent, false);

        return rectObject.GetComponent<RectTransform>();
    }

    private Image CreateImage(
        string objectName,
        Transform parent,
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
        image.sprite = roundedSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;

        return image;
    }

    private static TMP_Text CreateText(
        string objectName,
        Transform parent,
        string text)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );

        textObject.transform.SetParent(parent, false);

        TMP_Text createdText =
            textObject.GetComponent<TMP_Text>();
        createdText.text = text;
        createdText.raycastTarget = false;

        return createdText;
    }

    private static void SetTopRightCardRect(
        RectTransform rect,
        Vector2 position)
    {
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(410f, 106f);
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

    private void ApplySafeArea()
    {
        if (safeAreaRoot == null)
            return;

        Rect safeArea = Screen.safeArea;
        float screenWidth =
            Mathf.Max(1f, Screen.width);
        float screenHeight =
            Mathf.Max(1f, Screen.height);

        safeAreaRoot.anchorMin = new Vector2(
            safeArea.xMin / screenWidth,
            safeArea.yMin / screenHeight
        );
        safeAreaRoot.anchorMax = new Vector2(
            safeArea.xMax / screenWidth,
            safeArea.yMax / screenHeight
        );
        safeAreaRoot.offsetMin = Vector2.zero;
        safeAreaRoot.offsetMax = Vector2.zero;

        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(
            Screen.width,
            Screen.height
        );
    }

    private void CreateRoundedSprite()
    {
        const int textureSize = 64;
        const float radius = 18f;

        roundedTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        roundedTexture.name =
            "Paint Percentage Rounded Rectangle";
        roundedTexture.wrapMode =
            TextureWrapMode.Clamp;
        roundedTexture.filterMode =
            FilterMode.Bilinear;

        Color32[] pixels =
            new Color32[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float closestX = Mathf.Clamp(
                    x,
                    radius,
                    textureSize - radius - 1f
                );

                float closestY = Mathf.Clamp(
                    y,
                    radius,
                    textureSize - radius - 1f
                );

                float distance = Vector2.Distance(
                    new Vector2(x, y),
                    new Vector2(closestX, closestY)
                );

                byte alpha =
                    distance <= radius
                        ? (byte)255
                        : (byte)0;

                pixels[y * textureSize + x] =
                    new Color32(255, 255, 255, alpha);
            }
        }

        roundedTexture.SetPixels32(pixels);
        roundedTexture.Apply();

        roundedSprite = Sprite.Create(
            roundedTexture,
            new Rect(
                0f,
                0f,
                textureSize,
                textureSize
            ),
            new Vector2(0.5f, 0.5f),
            textureSize,
            0,
            SpriteMeshType.FullRect,
            new Vector4(
                radius,
                radius,
                radius,
                radius
            )
        );

        roundedSprite.name =
            "Paint Percentage Rounded Rectangle";
    }

    private void OnDestroy()
    {
        if (roundedSprite != null)
            Destroy(roundedSprite);

        if (roundedTexture != null)
            Destroy(roundedTexture);
    }
}
