using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Renderer))]
[RequireComponent(typeof(Collider))]
public class WallPainter : MonoBehaviour
{
    [Header("Brush")]
    [SerializeField] private Transform brushTransform;
    [SerializeField] private Collider brushCollider;
    [SerializeField] private float brushDepth = -0.08f;

    [Header("Painting")]
    [SerializeField] private int textureSize = 512;
    [SerializeField, Range(4, 80)] private int brushRadius = 24;
    [SerializeField] private Color brushColor = Color.yellow;

    [Header("UI")]
    [SerializeField] private TMP_Text paintedPercentageText;

    private Camera paintingCamera;
    private Renderer wallRenderer;
    private Texture2D paintTexture;
    private Material runtimeMaterial;
    private PaintPercentageUI percentageUI;

    private Vector2 brushUV = new Vector2(0.5f, 0.5f);
    private Vector2 grabOffset;
    private bool isHoldingBrush;

    private bool[] paintedPixels;
    private int paintedPixelCount;

    private void Awake()
    {
        paintingCamera = Camera.main;
        wallRenderer = GetComponent<Renderer>();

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
            TryGrabBrush(pointer.position.ReadValue());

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

    private void TryGrabBrush(Vector2 pointerPosition)
    {
        if (brushCollider == null ||
            brushTransform == null)
            return;

        Ray ray =
            paintingCamera.ScreenPointToRay(pointerPosition);

        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;

        if (hit.collider != brushCollider)
            return;

        isHoldingBrush = true;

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

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);

        if (paintTexture != null)
            Destroy(paintTexture);
    }
}
