using LightSide;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One control hint row: a button picture and a short text. Shows whether the
/// player is pressing that control right now. Lives on the root of the
/// Tutorial Control Hint Row prefab; TutorialControlHintsView places it.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class TutorialControlHintRowView : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private RawImage glyph;
    [SerializeField] private UniText label;

    [Tooltip("Optional. Tinted while the control is pressed.")]
    [SerializeField] private Graphic backing;

    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Pressed Look")]
    [SerializeField] private Color idleBackingColor = new Color(0f, 0f, 0f, 0.7f);
    [SerializeField] private Color pressedBackingColor = new Color(0f, 0f, 0f, 0.92f);

    [Tooltip("Opacity of the text and the button picture while the control is not pressed. Pressed, they are fully bright.")]
    [Range(0f, 1f)]
    [SerializeField] private float idleContentAlpha = 0.7f;

    [Tooltip("Scale of the button picture while pressed.")]
    [Min(0.1f)]
    [SerializeField] private float pressedGlyphScale = 0.92f;

    private RectTransform rectTransform;
    private Vector2 basePosition;
    private Color labelColor = Color.white;
    private Color glyphColor = Color.white;
    private bool colorsRead;

    public TutorialControlHint Control { get; private set; }

    /// <summary>0 when the row starts to appear, 1 when it is fully shown.</summary>
    public float Appear01 { get; private set; }

    private RectTransform RectTransform => rectTransform != null ? rectTransform : rectTransform = (RectTransform)transform;

    public void SetContent(TutorialControlHint control, Texture glyphTexture, string text)
    {
        Control = control;

        if (glyph != null)
        {
            glyph.texture = glyphTexture;
            glyph.enabled = glyphTexture != null;
        }

        if (label != null) label.Text = text;

        SetPressed(false);
    }

    /// <summary>Left-middle anchored position inside the hints panel.</summary>
    public void SetPosition(Vector2 position)
    {
        RectTransform rect = RectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        basePosition = position;
    }

    public void SetAppear(float appear01, float slideDistance)
    {
        Appear01 = Mathf.Clamp01(appear01);

        float eased = 1f - (1f - Appear01) * (1f - Appear01);
        if (canvasGroup != null) canvasGroup.alpha = eased;

        RectTransform.anchoredPosition = basePosition + new Vector2(-(1f - eased) * slideDistance, 0f);
    }

    public void SetPressed(bool pressed)
    {
        if (!colorsRead)
        {
            if (label != null) labelColor = label.color;
            if (glyph != null) glyphColor = glyph.color;
            colorsRead = true;
        }

        float contentAlpha = pressed ? 1f : idleContentAlpha;

        if (backing != null) backing.color = pressed ? pressedBackingColor : idleBackingColor;
        if (label != null) label.color = WithAlpha(labelColor, labelColor.a * contentAlpha);

        if (glyph != null)
        {
            float scale = pressed ? pressedGlyphScale : 1f;
            glyph.rectTransform.localScale = new Vector3(scale, scale, 1f);
            glyph.color = WithAlpha(glyphColor, glyphColor.a * contentAlpha);
        }
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
