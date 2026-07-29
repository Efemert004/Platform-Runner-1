using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Renderer))]
[RequireComponent(typeof(Collider))]
public class WallPainter : MonoBehaviour
{
    [Header("Brush")]
    [SerializeField] private Transform brushTransform;
    [SerializeField] private Collider brushCollider;
    [SerializeField] private float brushDepth = -0.08f;

    [Header("Instruction")]
    [SerializeField] private GameObject holdTheBrushImage;

    [Header("Painting")]
    [SerializeField] private int textureSize = 512;
    [SerializeField, Range(4, 80)] private int brushRadius = 24;
    [SerializeField] private Color brushColor = Color.yellow;

    [Header("UI")]
    [SerializeField] private TMP_Text paintedPercentageText;

    [Header("Completion")]
    [Tooltip("Animator that plays the celebration (e.g. the player). Its Back Flip trigger " +
             "fires once when the wall is (almost) fully painted.")]
    [SerializeField] private Animator celebrationAnimator;
    [Tooltip("Trigger parameter on that controller that transitions into the Back Flip state.")]
    [SerializeField] private string backFlipTrigger = "DoBackFlip";
    [Tooltip("Painted % that counts as 'done'. Edge pixels make an exact 100% impossible, " +
             "so ~95 is a realistic completion point.")]
    [SerializeField, Range(50f, 100f)] private float completionThreshold = 95f;
    [Tooltip("Optional extra reactions when the wall is completed (confetti, sound, next scene...).")]
    [SerializeField] private UnityEvent onWallCompleted;

    [Header("100% Celebration")]
    [SerializeField] private GameObject confettiPrefab;
    [SerializeField, Range(95f, 100f)]
    private float fullCompletionThreshold = 99.95f;
    [SerializeField] private float restartButtonDelay = 2f;
    [SerializeField] private int firstSceneBuildIndex;

    private bool completionTriggered;
    private bool fullCompletionTriggered;
    private bool restartButtonCreated;

    private Camera paintingCamera;
    private Renderer wallRenderer;
    private Texture2D paintTexture;
    private Material runtimeMaterial;
    private PaintPercentageUI percentageUI;
    private Sprite restartButtonSprite;
    private Texture2D restartButtonTexture;
    private TMP_Text brushHintText;
    private CanvasGroup brushHintCanvasGroup;

    private Vector2 brushUV = new Vector2(0.5f, 0.5f);
    private Vector2 grabOffset;
    private bool isHoldingBrush;
    private bool hasGrabbedBrushOnce;
    private Coroutine brushHintCoroutine;

    private bool[] paintedPixels;
    private int paintedPixelCount;

    private void Awake()
    {
        brushColor = Color.yellow;
        paintingCamera = Camera.main;
        wallRenderer = GetComponent<Renderer>();
        FindHoldTheBrushImage();

        CreatePaintTexture();
        UpdateBrushPosition();
        SetupPercentageUI();
        UpdatePercentageText();
    }

    private void Update()
    {
        if (paintingCamera == null || Pointer.current == null)
            return;

        var pointer = Pointer.current;

        // Finger ilk kez ekrana bastığında çalışır.
        if (pointer.press.wasPressedThisFrame)
        {
            Vector2 pointerPosition =
                pointer.position.ReadValue();

            bool grabbedBrush =
                TryGrabBrush(pointerPosition);

            if (!grabbedBrush &&
                hasGrabbedBrushOnce)
            {
                ShowHoldTheBrushHint();
            }

            // Fırça tutulduysa ilk noktayı da boya.
            if (isHoldingBrush)
                PaintCircle(brushUV);

            return;
        }

        // Fırça tutulurken finger hareketini uygula.
        if (isHoldingBrush && pointer.press.isPressed)
        {
            Vector2 pointerPosition =
                pointer.position.ReadValue();

            MoveBrush(pointerPosition);
            PaintCircle(brushUV);
        }

        // Finger bırakıldığında fırçayı bırak.
        if (pointer.press.wasReleasedThisFrame)
        {
            isHoldingBrush = false;
        }
    }

    private bool TryGrabBrush(Vector2 pointerPosition)
    {
        if (brushCollider == null ||
            brushTransform == null)
            return false;

        Ray ray =
            paintingCamera.ScreenPointToRay(pointerPosition);

        if (!Physics.Raycast(ray, out RaycastHit hit))
            return false;

        if (hit.collider != brushCollider)
            return false;

        isHoldingBrush = true;
        hasGrabbedBrushOnce = true;
        HideHoldTheBrushImage();

        Vector3 brushScreenPoint =
            paintingCamera.WorldToScreenPoint(
                brushTransform.position
            );

        Vector2 brushScreenPosition = new Vector2(
            brushScreenPoint.x,
            brushScreenPoint.y
        );

        // Fırça kenarından tutulduğunda merkezi parmağa sıçramasın.
        grabOffset =
            brushScreenPosition - pointerPosition;

        return true;
    }

    private void FindHoldTheBrushImage()
    {
        if (holdTheBrushImage != null)
            return;

        Transform[] sceneTransforms =
            Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (Transform sceneTransform in sceneTransforms)
        {
            string normalizedName =
                sceneTransform.name
                    .Replace(" ", "")
                    .Replace("_", "")
                    .Replace("-", "")
                    .ToLowerInvariant();

            Animator instructionAnimator =
                sceneTransform.GetComponent<Animator>();
            string controllerName =
                instructionAnimator != null &&
                instructionAnimator
                    .runtimeAnimatorController != null
                    ? instructionAnimator
                        .runtimeAnimatorController.name
                        .Replace(" ", "")
                        .Replace("_", "")
                        .Replace("-", "")
                        .ToLowerInvariant()
                    : string.Empty;

            if (!normalizedName.Contains("holdthebrush") &&
                !controllerName.Contains("holdthebrush"))
                continue;

            holdTheBrushImage =
                sceneTransform.gameObject;
            return;
        }
    }

    private void HideHoldTheBrushImage()
    {
        if (holdTheBrushImage != null)
            holdTheBrushImage.SetActive(false);
    }

    private void ShowHoldTheBrushHint()
    {
        if (brushHintCoroutine != null)
            StopCoroutine(brushHintCoroutine);

        brushHintCoroutine =
            StartCoroutine(
                ShowHoldTheBrushHintTemporarily()
            );
    }

    private IEnumerator
        ShowHoldTheBrushHintTemporarily()
    {
        if (!CreateBrushHintText())
        {
            brushHintCoroutine = null;
            yield break;
        }

        brushHintText.gameObject.SetActive(true);
        brushHintText.rectTransform.SetAsLastSibling();

        const float duration = 1f;
        const float maximumAlpha = 0.55f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            brushHintCanvasGroup.alpha = Mathf.Lerp(
                maximumAlpha,
                0f,
                elapsed / duration
            );
            yield return null;
        }

        brushHintCanvasGroup.alpha = 0f;
        brushHintText.gameObject.SetActive(false);
        brushHintCoroutine = null;
    }

    private bool CreateBrushHintText()
    {
        if (brushHintText != null &&
            brushHintCanvasGroup != null)
            return true;

        Canvas canvas =
            Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            Debug.LogWarning(
                "[WallPainter] Hold the brush yazısı için Canvas bulunamadı."
            );
            return false;
        }

        GameObject textObject = new GameObject(
            "HoldTheBrushHintText",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI),
            typeof(CanvasGroup)
        );

        textObject.transform.SetParent(
            canvas.transform,
            false
        );

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();
        textRect.anchorMin =
            new Vector2(0.5f, 0.5f);
        textRect.anchorMax =
            new Vector2(0.5f, 0.5f);
        textRect.pivot =
            new Vector2(0.5f, 0.5f);
        textRect.anchoredPosition =
            new Vector2(0f, 150f);
        textRect.sizeDelta =
            new Vector2(720f, 130f);

        brushHintText =
            textObject.GetComponent<TMP_Text>();
        brushHintText.text = "HOLD THE BRUSH";
        brushHintText.font =
            TMP_Settings.defaultFontAsset;
        brushHintText.fontSize = 52f;
        brushHintText.fontStyle =
            FontStyles.Bold;
        brushHintText.alignment =
            TextAlignmentOptions.Center;
        brushHintText.color = Color.black;
        brushHintText.raycastTarget = false;

        brushHintCanvasGroup =
            textObject.GetComponent<CanvasGroup>();
        brushHintCanvasGroup.alpha = 0f;
        brushHintCanvasGroup.blocksRaycasts = false;
        brushHintCanvasGroup.interactable = false;

        return true;
    }

    private void MoveBrush(Vector2 pointerPosition)
    {
        // Duvarın sol ve sağ kenarlarının ekran konumları.
        Vector3 leftScreen =
            paintingCamera.WorldToScreenPoint(
                transform.TransformPoint(
                    new Vector3(-0.5f, 0f, 0f)
                )
            );

        Vector3 rightScreen =
            paintingCamera.WorldToScreenPoint(
                transform.TransformPoint(
                    new Vector3(0.5f, 0f, 0f)
                )
            );

        // Duvarın alt ve üst kenarlarının ekran konumları.
        Vector3 bottomScreen =
            paintingCamera.WorldToScreenPoint(
                transform.TransformPoint(
                    new Vector3(0f, -0.5f, 0f)
                )
            );

        Vector3 topScreen =
            paintingCamera.WorldToScreenPoint(
                transform.TransformPoint(
                    new Vector3(0f, 0.5f, 0f)
                )
            );

        if (Mathf.Abs(rightScreen.x - leftScreen.x) < 1f ||
            Mathf.Abs(topScreen.y - bottomScreen.y) < 1f)
            return;

        // Tutulan noktayı koruyarak fırçanın ekran hedefini belirle.
        Vector2 targetScreenPosition =
            pointerPosition + grabOffset;

        // Ekran konumunu doğrudan duvarın 0-1 UV aralığına çevir.
        // InverseLerp sonucu sınırlar; fırça duvardan dışarı çıkamaz.
        brushUV.x = Mathf.InverseLerp(
            leftScreen.x,
            rightScreen.x,
            targetScreenPosition.x
        );

        brushUV.y = Mathf.InverseLerp(
            bottomScreen.y,
            topScreen.y,
            targetScreenPosition.y
        );

        UpdateBrushPosition();
    }

    private void UpdateBrushPosition()
    {
        if (brushTransform == null)
            return;

        // Quad'ın yerel koordinatları -0.5 ile 0.5 arasındadır.
        Vector3 localPosition = new Vector3(
            brushUV.x - 0.5f,
            brushUV.y - 0.5f,
            brushDepth
        );

        brushTransform.position =
            transform.TransformPoint(localPosition);
    }

    private void CreatePaintTexture()
    {
        paintTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        paintTexture.wrapMode = TextureWrapMode.Clamp;
        paintTexture.filterMode = FilterMode.Bilinear;

        Color32 backgroundColor =
            new Color32(245, 245, 245, 255);

        Color32[] pixels =
            new Color32[textureSize * textureSize];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = backgroundColor;

        paintTexture.SetPixels32(pixels);
        paintTexture.Apply();

        paintedPixels =
            new bool[textureSize * textureSize];

        runtimeMaterial =
            new Material(wallRenderer.sharedMaterial);

        runtimeMaterial.mainTexture = paintTexture;
        wallRenderer.material = runtimeMaterial;
    }

    private void PaintCircle(Vector2 uv)
    {
        int centerX =
            Mathf.RoundToInt(uv.x * (textureSize - 1));

        int centerY =
            Mathf.RoundToInt(uv.y * (textureSize - 1));

        int newlyPaintedPixelCount = 0;

        for (int y = -brushRadius; y <= brushRadius; y++)
        {
            for (int x = -brushRadius; x <= brushRadius; x++)
            {
                // Karenin yalnızca daire içinde kalan kısmını boya.
                if (x * x + y * y >
                    brushRadius * brushRadius)
                    continue;

                int pixelX = centerX + x;
                int pixelY = centerY + y;

                if (pixelX < 0 || pixelX >= textureSize ||
                    pixelY < 0 || pixelY >= textureSize)
                    continue;

                int pixelIndex =
                    pixelY * textureSize + pixelX;

                paintTexture.SetPixel(
                    pixelX,
                    pixelY,
                    brushColor
                );

                // Bu piksel daha önce boyanmadıysa yüzdeye ekle.
                if (!paintedPixels[pixelIndex])
                {
                    paintedPixels[pixelIndex] = true;
                    paintedPixelCount++;
                    newlyPaintedPixelCount++;
                }
            }
        }

        paintTexture.Apply(false);

        if (newlyPaintedPixelCount > 0)
            UpdatePercentageText();
    }

    private void UpdatePercentageText()
    {
        float paintedPercentage =
            (float)paintedPixelCount /
            paintedPixels.Length * 100f;

        // Fire the celebration once when the wall is (almost) fully painted.
        if (!completionTriggered && paintedPercentage >= completionThreshold)
        {
            completionTriggered = true;

            if (celebrationAnimator != null && !string.IsNullOrEmpty(backFlipTrigger))
                celebrationAnimator.SetTrigger(backFlipTrigger);

            onWallCompleted?.Invoke();
        }

        if (!fullCompletionTriggered &&
            paintedPercentage >= fullCompletionThreshold)
        {
            fullCompletionTriggered = true;
            StartCoroutine(HandleFullCompletion());
        }

        if (percentageUI != null)
        {
            percentageUI.SetPercentage(
                paintedPercentage
            );
            return;
        }

        if (paintedPercentageText != null)
            paintedPercentageText.text =
                $"PAINTED: {paintedPercentage:0.0}%";
    }

    private void SetupPercentageUI()
    {
        if (paintedPercentageText == null)
            return;

        percentageUI =
            paintedPercentageText.GetComponent<
                PaintPercentageUI>();

        if (percentageUI == null)
        {
            percentageUI =
                paintedPercentageText.gameObject
                    .AddComponent<PaintPercentageUI>();
        }
    }

    public void SelectYellow()
    {
        brushColor = Color.yellow;
    }

    public void SelectRed()
    {
        brushColor = Color.red;
    }

    public void SelectBlue()
    {
        brushColor = Color.blue;
    }

    public void SetBrushSize(float newRadius)
    {
        brushRadius = Mathf.RoundToInt(newRadius);
    }

    private IEnumerator HandleFullCompletion()
    {
        SpawnConfettiEverywhere();

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, restartButtonDelay)
        );

        CreateRestartButton();
    }

    private void SpawnConfettiEverywhere()
    {
        if (confettiPrefab == null)
        {
            Debug.LogWarning(
                "[WallPainter] Confetti prefab bağlı değil."
            );
            return;
        }

        Vector3[] localSpawnPoints =
        {
            new Vector3(-0.43f, -0.43f, -0.35f),
            new Vector3(0f, -0.43f, -0.35f),
            new Vector3(0.43f, -0.43f, -0.35f),
            new Vector3(-0.43f, 0f, -0.35f),
            new Vector3(0f, 0f, -0.35f),
            new Vector3(0.43f, 0f, -0.35f),
            new Vector3(-0.43f, 0.43f, -0.35f),
            new Vector3(0f, 0.43f, -0.35f),
            new Vector3(0.43f, 0.43f, -0.35f)
        };

        foreach (Vector3 localPoint in localSpawnPoints)
        {
            GameObject confetti = Instantiate(
                confettiPrefab,
                transform.TransformPoint(localPoint),
                Quaternion.identity
            );

            ParticleSystem[] particleSystems =
                confetti.GetComponentsInChildren<
                    ParticleSystem>(true);

            foreach (
                ParticleSystem particleSystem
                in particleSystems)
            {
                ParticleSystem.MainModule main =
                    particleSystem.main;
                main.useUnscaledTime = true;
                main.loop = true;
                particleSystem.Play(true);
            }
        }
    }

    private void CreateRestartButton()
    {
        if (restartButtonCreated)
            return;

        restartButtonCreated = true;

        Canvas canvas =
            Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            Debug.LogError(
                "[WallPainter] Restart butonu için Canvas bulunamadı."
            );
            return;
        }

        CreateRestartButtonSprite();

        GameObject buttonObject = new GameObject(
            "RestartButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(Shadow)
        );

        buttonObject.transform.SetParent(
            canvas.transform,
            false
        );

        RectTransform buttonRect =
            buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin =
            new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax =
            new Vector2(0.5f, 0.5f);
        buttonRect.pivot =
            new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition =
            new Vector2(0f, -310f);
        buttonRect.sizeDelta =
            new Vector2(420f, 112f);

        Image buttonImage =
            buttonObject.GetComponent<Image>();
        buttonImage.sprite = restartButtonSprite;
        buttonImage.type = Image.Type.Sliced;
        buttonImage.color =
            new Color32(233, 79, 100, 255);

        Shadow shadow =
            buttonObject.GetComponent<Shadow>();
        shadow.effectColor =
            new Color32(1, 30, 28, 120);
        shadow.effectDistance =
            new Vector2(6f, -8f);

        Button button =
            buttonObject.GetComponent<Button>();
        button.targetGraphic = buttonImage;
        button.navigation =
            new Navigation
            {
                mode = Navigation.Mode.None
            };
        button.onClick.AddListener(RestartGame);

        GameObject textObject = new GameObject(
            "RestartLabel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );

        textObject.transform.SetParent(
            buttonRect,
            false
        );

        RectTransform textRect =
            textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TMP_Text label =
            textObject.GetComponent<TMP_Text>();
        label.text = "RESTART";
        label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = 42f;
        label.fontStyle = FontStyles.Bold;
        label.alignment =
            TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(firstSceneBuildIndex);
    }

    private void CreateRestartButtonSprite()
    {
        const int textureSize = 64;
        const float radius = 18f;

        restartButtonTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false
        );

        restartButtonTexture.name =
            "Restart Button Rounded Rectangle";
        restartButtonTexture.wrapMode =
            TextureWrapMode.Clamp;
        restartButtonTexture.filterMode =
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

                pixels[y * textureSize + x] =
                    new Color32(
                        255,
                        255,
                        255,
                        distance <= radius
                            ? (byte)255
                            : (byte)0
                    );
            }
        }

        restartButtonTexture.SetPixels32(pixels);
        restartButtonTexture.Apply();

        restartButtonSprite = Sprite.Create(
            restartButtonTexture,
            new Rect(
                0f,
                0f,
                textureSize,
                textureSize
            ),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(
                radius,
                radius,
                radius,
                radius
            )
        );
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);

        if (paintTexture != null)
            Destroy(paintTexture);

        if (restartButtonSprite != null)
            Destroy(restartButtonSprite);

        if (restartButtonTexture != null)
            Destroy(restartButtonTexture);
    }
}
