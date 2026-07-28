using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Compact, live leaderboard shown in the top-left corner during the race
/// (the brief places ranking top-left, the FAIL counter top-right).
/// The UI is built at runtime so its text remains dynamic and scales cleanly
/// across portrait phone resolutions.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RaceManager))]
public sealed class LiveLeaderboardUI : MonoBehaviour
{
    private static readonly Color PanelColor = new Color32(6, 91, 82, 238);
    
    private static readonly Color CreamColor = new Color32(255, 245, 216, 255);
    private static readonly Color PlayerColor = new Color32(233, 79, 100, 255);
    private static readonly Color DefaultRowColor = new Color32(22, 117, 105, 245);
    private static readonly Color GoldColor = new Color32(244, 183, 53, 255);
    private static readonly Color SilverColor = new Color32(151, 181, 198, 255);
    private static readonly Color BronzeColor = new Color32(202, 126, 72, 255);

    [Header("Content")]
    [SerializeField, Range(3, 6)] private int visibleRowCount = 5;
    [SerializeField] private string playerDisplayName = "PLAYER";   
    [SerializeField, Min(0.05f)] private float refreshInterval = 0.15f;

    [Header("Layout")]
    [SerializeField] private Vector2 referenceResolution = new Vector2(1080f, 1920f);
    [SerializeField] private Vector2 panelSize = new Vector2(470f, 405f);
    [SerializeField] private Vector2 topLeftMargin = new Vector2(24f, 24f);

    private readonly List<IRacer> sortedRacers = new List<IRacer>(16);
    private readonly List<RankedRacer> displayedRacers = new List<RankedRacer>(6);
    private readonly Dictionary<IRacer, float> startProgress = new Dictionary<IRacer, float>();
    private readonly List<RowView> rows = new List<RowView>(6);

    private RaceManager raceManager;
    private Canvas leaderboardCanvas;
    private RectTransform safeAreaRoot;
    private Sprite roundedSprite;
    private Texture2D roundedTexture;
    private float nextRefreshTime;
    private Rect lastSafeArea;
    private Vector2Int lastScreenSize;

    private struct RankedRacer
    {
        public IRacer Racer;
        public int Rank;

        public RankedRacer(IRacer racer, int rank)
        {
            Racer = racer;
            Rank = rank;
        }
    }

    private sealed class RowView
    {
        public GameObject Root;
        public Image Background;
        public Image RankBadge;
        public TMP_Text RankText;
        public TMP_Text NameText;
        public TMP_Text ProgressText;
    }

    private void Awake()
    {
        raceManager = GetComponent<RaceManager>();
        BuildInterface();
        ApplySafeArea();
        RefreshRows();

        // Hidden until the player taps to start; revealed on the race's Started event.
        if (raceManager != null && !raceManager.HasStarted)
        {
            leaderboardCanvas.enabled = false;
            raceManager.Started += HandleRaceStarted;
        }
    }

    private void HandleRaceStarted()
    {
        if (leaderboardCanvas != null)
            leaderboardCanvas.enabled = true;
    }

    private void Update()
    {
        if (Screen.safeArea != lastSafeArea ||
            Screen.width != lastScreenSize.x ||
            Screen.height != lastScreenSize.y)
        {
            ApplySafeArea();
        }

        if (Time.unscaledTime < nextRefreshTime)
            return;

        nextRefreshTime = Time.unscaledTime + refreshInterval;
        RefreshRows();
    }

    private void OnDestroy()
    {
        if (raceManager != null)
            raceManager.Started -= HandleRaceStarted;

        if (leaderboardCanvas != null)
            Destroy(leaderboardCanvas.gameObject);

        if (roundedSprite != null)
            Destroy(roundedSprite);

        if (roundedTexture != null)
            Destroy(roundedTexture);
    }

    private void BuildInterface()
    {
        CreateRoundedSprite();

        GameObject canvasObject = new GameObject(
            "LiveLeaderboardCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        leaderboardCanvas = canvasObject.GetComponent<Canvas>();
        leaderboardCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        leaderboardCanvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        safeAreaRoot = CreateRect("SafeArea", canvasObject.transform);
        StretchToParent(safeAreaRoot);

        

        RectTransform panel = CreateImage(
        "LeaderboardPanel",
        safeAreaRoot,
        Color.clear).rectTransform;          // yeşil yerine şeffaf
        AnchorTopLeft(panel, panelSize, topLeftMargin);

        RectTransform title = CreateImage(
            "Title",
            panel,
            CreamColor).rectTransform;
        SetTopRect(title, 16f, 16f, 64f);

        TMP_Text titleText = CreateText(
            "TitleText",
            title,
            "LEADERBOARD",
            36f,
            PanelColor,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        StretchToParent(titleText.rectTransform, 8f);

        const float rowGap = 8f;
        const float firstRowTop = 94f;
        const float bottomPadding = 14f;
        float rowHeight =
            (panelSize.y -
             firstRowTop -
             bottomPadding -
             (visibleRowCount - 1) * rowGap) /
            visibleRowCount;

        for (int i = 0; i < visibleRowCount; i++)
        {
            RectTransform rowRoot = CreateImage(
                $"RankRow_{i + 1}",
                panel,
                DefaultRowColor).rectTransform;

            SetTopRect(
                rowRoot,
                16f,
                firstRowTop + i * (rowHeight + rowGap),
                rowHeight);

            RowView row = new RowView
            {
                Root = rowRoot.gameObject,
                Background = rowRoot.GetComponent<Image>()
            };

            RectTransform badge = CreateImage(
                "RankBadge",
                rowRoot,
                CreamColor).rectTransform;
            SetLeftRect(badge, 6f, 5f, 52f, rowHeight - 10f);
            row.RankBadge = badge.GetComponent<Image>();

            row.RankText = CreateText(
                "Rank",
                badge,
                "-",
                26f,
                PanelColor,
                TextAlignmentOptions.Center,
                FontStyles.Bold);
            StretchToParent(row.RankText.rectTransform);

            RectTransform nameArea = CreateRect("NameArea", rowRoot);
            SetHorizontalRect(nameArea, 68f, 122f, 0f);
            row.NameText = CreateText(
                "Name",
                nameArea,
                string.Empty,
                25f,
                CreamColor,
                TextAlignmentOptions.MidlineLeft,
                FontStyles.Bold);
            StretchToParent(row.NameText.rectTransform);

            RectTransform progressArea = CreateRect("ProgressArea", rowRoot);
            SetRightRect(progressArea, 10f, 0f, 105f, rowHeight);
            row.ProgressText = CreateText(
                "Progress",
                progressArea,
                "0m",
                21f,
                CreamColor,
                TextAlignmentOptions.MidlineRight,
                FontStyles.Bold);
            StretchToParent(row.ProgressText.rectTransform);

            rows.Add(row);
        }
    }

    private void RefreshRows()
    {
        if (raceManager == null)
            return;

        sortedRacers.Clear();

        IReadOnlyList<IRacer> racers = raceManager.Racers;
        for (int i = 0; i < racers.Count; i++)
        {
            IRacer racer = racers[i];
            if (!IsValid(racer))
                continue;

            sortedRacers.Add(racer);

            if (!startProgress.ContainsKey(racer))
                startProgress.Add(racer, racer.ForwardProgress);
        }

        sortedRacers.Sort(CompareRacers);
        SelectDisplayedRacers();

        for (int i = 0; i < rows.Count; i++)
        {
            RowView row = rows[i];
            bool hasRacer = i < displayedRacers.Count;
            row.Root.SetActive(hasRacer);

            if (!hasRacer)
                continue;

            RankedRacer ranked = displayedRacers[i];
            bool isPlayer = ranked.Racer.IsPlayer;
            float distance = Mathf.Max(
                0f,
                ranked.Racer.ForwardProgress - startProgress[ranked.Racer]);

            row.Background.color = isPlayer
                ? PlayerColor
                : GetRankColor(ranked.Rank);

            row.RankBadge.color = isPlayer ? CreamColor : GetBadgeColor(ranked.Rank);
            row.RankText.color = isPlayer ? PlayerColor : PanelColor;
            row.RankText.SetText(ranked.Rank.ToString());
            row.NameText.SetText(GetDisplayName(ranked.Racer));
            row.ProgressText.SetText("{0:0}m", distance);
        }
    }

    private void SelectDisplayedRacers()
    {
        displayedRacers.Clear();

        if (sortedRacers.Count == 0)
            return;

        int playerIndex = -1;
        for (int i = 0; i < sortedRacers.Count; i++)
        {
            if (sortedRacers[i].IsPlayer)
            {
                playerIndex = i;
                break;
            }
        }

        int normalCount = Mathf.Min(visibleRowCount, sortedRacers.Count);

        if (playerIndex < 0 || playerIndex < visibleRowCount)
        {
            for (int i = 0; i < normalCount; i++)
                displayedRacers.Add(new RankedRacer(sortedRacers[i], i + 1));

            return;
        }

        int leaderCount = Mathf.Max(1, visibleRowCount - 1);
        for (int i = 0; i < leaderCount && i < sortedRacers.Count; i++)
            displayedRacers.Add(new RankedRacer(sortedRacers[i], i + 1));

        displayedRacers.Add(new RankedRacer(sortedRacers[playerIndex], playerIndex + 1));
    }

    private static bool IsValid(IRacer racer)
    {
        if (racer == null)
            return false;

        if (racer is Object unityObject && unityObject == null)
            return false;

        return racer.RacerTransform != null;
    }

    private static int CompareRacers(IRacer left, IRacer right)
    {
        int progressComparison = right.ForwardProgress.CompareTo(left.ForwardProgress);
        if (progressComparison != 0)
            return progressComparison;

        if (left.IsPlayer != right.IsPlayer)
            return left.IsPlayer ? -1 : 1;

        return string.CompareOrdinal(
            left.RacerTransform.name,
            right.RacerTransform.name);
    }

    private string GetDisplayName(IRacer racer)
    {
        if (racer.IsPlayer)
            return string.IsNullOrWhiteSpace(playerDisplayName)
                ? "PLAYER"
                : playerDisplayName.ToUpperInvariant();

        string objectName = racer.RacerTransform.name;
        const string prefix = "Opponent_";

        if (objectName.StartsWith(prefix) &&
            int.TryParse(objectName.Substring(prefix.Length), out int index))
        {
            return $"BOT {index + 1:00}";
        }

        return "BOT";
    }

    private static Color GetRankColor(int rank)
    {
        switch (rank)
        {
            case 1:
                return new Color32(178, 126, 27, 250);
            case 2:
                return new Color32(88, 126, 145, 250);
            case 3:
                return new Color32(155, 89, 48, 250);
            default:
                return DefaultRowColor;
        }
    }

    private static Color GetBadgeColor(int rank)
    {
        switch (rank)
        {
            case 1:
                return GoldColor;
            case 2:
                return SilverColor;
            case 3:
                return BronzeColor;
            default:
                return CreamColor;
        }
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
            name = "LeaderboardRoundedRectangle",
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
        roundedSprite.name = "LeaderboardRoundedRectangle";
        roundedSprite.hideFlags = HideFlags.DontSave;
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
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
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void AnchorTopLeft(
        RectTransform rect,
        Vector2 size,
        Vector2 margin)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(margin.x, -margin.y);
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
        rect.anchoredPosition = new Vector2(left, 0f);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetRightRect(
        RectTransform rect,
        float right,
        float verticalInset,
        float width,
        float height)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-right, 0f);
        rect.sizeDelta = new Vector2(width, height - verticalInset * 2f);
    }

    private static void SetHorizontalRect(
        RectTransform rect,
        float left,
        float right,
        float verticalInset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, verticalInset);
        rect.offsetMax = new Vector2(-right, -verticalInset);
    }

    private static void StretchToParent(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
