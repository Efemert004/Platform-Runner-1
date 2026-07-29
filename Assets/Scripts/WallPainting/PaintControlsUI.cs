using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PaintControlsUI : MonoBehaviour
{
    [SerializeField] private WallPainter wallPainter;
    [SerializeField] private Button yellowButton;
    [SerializeField] private Button redButton;
    [SerializeField] private Button blueButton;
    [SerializeField] private Slider brushSizeSlider;

    private Button selectedButton;

    public void Configure(
        WallPainter painter,
        Button yellow,
        Button red,
        Button blue,
        Slider sizeSlider)
    {
        wallPainter = painter;
        yellowButton = yellow;
        redButton = red;
        blueButton = blue;
        brushSizeSlider = sizeSlider;
    }

    private void OnEnable()
    {
        if (yellowButton != null)
            yellowButton.onClick.AddListener(SelectYellow);

        if (redButton != null)
            redButton.onClick.AddListener(SelectRed);

        if (blueButton != null)
            blueButton.onClick.AddListener(SelectBlue);

        if (brushSizeSlider != null)
        {
            brushSizeSlider.onValueChanged.AddListener(
                SetBrushSize
            );
        }

        SelectYellow();

        if (wallPainter != null &&
            brushSizeSlider != null)
        {
            wallPainter.SetBrushSize(
                brushSizeSlider.value
            );
        }
    }

    private void OnDisable()
    {
        if (yellowButton != null)
            yellowButton.onClick.RemoveListener(SelectYellow);

        if (redButton != null)
            redButton.onClick.RemoveListener(SelectRed);

        if (blueButton != null)
            blueButton.onClick.RemoveListener(SelectBlue);

        if (brushSizeSlider != null)
        {
            brushSizeSlider.onValueChanged.RemoveListener(
                SetBrushSize
            );
        }
    }

    private void SelectYellow()
    {
        wallPainter?.SelectYellow();
        SelectButton(yellowButton);
    }

    private void SelectRed()
    {
        wallPainter?.SelectRed();
        SelectButton(redButton);
    }

    private void SelectBlue()
    {
        wallPainter?.SelectBlue();
        SelectButton(blueButton);
    }

    private void SetBrushSize(float value)
    {
        wallPainter?.SetBrushSize(value);
    }

    private void SelectButton(Button button)
    {
        if (selectedButton != null)
            selectedButton.transform.localScale =
                Vector3.one;

        selectedButton = button;

        if (selectedButton != null)
        {
            selectedButton.transform.localScale =
                Vector3.one * 1.12f;
        }
    }
}
