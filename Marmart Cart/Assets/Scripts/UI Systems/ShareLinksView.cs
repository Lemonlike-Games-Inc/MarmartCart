using System;
using LightSide;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Booth share block on the Match result screen: the game logo and a row of
/// QR codes, each with a short caption, so a photo or screenshot of the final
/// scores carries our links. See Docs/Design/ui-architecture.md.
///
/// Presentation only: MetaRoundController raises the result events; this view
/// builds one block in the full-screen root of the viewport canvas and shows
/// it. Content, size and position are the values below, in 1920x1080
/// reference pixels. The caption look lives in the caption prefab.
/// </summary>
[DisallowMultipleComponent]
public sealed class ShareLinksView : MonoBehaviour
{
    public enum ScreenAnchor
    {
        TopLeft,
        TopCentre,
        TopRight,
        BottomLeft,
        BottomCentre,
        BottomRight,
        Centre
    }

    [Serializable]
    private struct Link
    {
        [Tooltip("The QR code image.")]
        public Sprite code;

        [Tooltip("Short text under the code: where it leads.")]
        public string caption;
    }

    [Header("References")]
    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private MetaRoundController roundController;

    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private ViewportCanvasSystem viewportCanvas;

    [Tooltip("Prefab with the UniText label for the captions. It auto-sizes to the caption box.")]
    [SerializeField] private UniText captionPrefab;

    [Header("Content")]
    [Tooltip("Game logo, left of the codes. Empty = no logo.")]
    [SerializeField] private Sprite logo;

    [SerializeField] private Link[] links = Array.Empty<Link>();

    [Header("When")]
    [Tooltip("Also show it with every Round result, not only with the final Match result.")]
    [SerializeField] private bool showOnRoundResults;

    [Header("Position (1920x1080 reference pixels)")]
    [Tooltip("Screen edge or corner the block sticks to.")]
    [SerializeField] private ScreenAnchor anchor = ScreenAnchor.TopCentre;

    [Tooltip("Distance from that edge or corner. On a centred axis it shifts the block instead (right / up).")]
    [SerializeField] private Vector2 offset = new Vector2(0f, 24f);

    [Tooltip("Size of the whole block. 1 = the sizes below.")]
    [Min(0.1f)]
    [SerializeField] private float scale = 1f;

    [Header("Layout (1920x1080 reference pixels)")]
    [Tooltip("Width of one QR code. Its height follows the image.")]
    [Min(16f)]
    [SerializeField] private float codeWidth = 150f;

    [Tooltip("Height of the logo. Its width follows the image.")]
    [Min(16f)]
    [SerializeField] private float logoHeight = 170f;

    [Tooltip("Height of the caption box under each code.")]
    [Min(0f)]
    [SerializeField] private float captionHeight = 30f;

    [Tooltip("Gap between the logo and the codes, and between two codes.")]
    [Min(0f)]
    [SerializeField] private float spacing = 16f;

    [Tooltip("Gap between the panel edge and its content.")]
    [Min(0f)]
    [SerializeField] private float padding = 16f;

    [Header("Panel")]
    [SerializeField] private Color panelColor = new Color(0.11f, 0.17f, 0.29f, 0.9f);

    [Tooltip("Optional sliced sprite for the panel (rounded corners). Empty = a plain rectangle.")]
    [SerializeField] private Sprite panelSprite;

    private RectTransform block;
    private Image panel;
    private Image logoImage;
    private Image[] codeImages = Array.Empty<Image>();
    private UniText[] captions = Array.Empty<UniText>();
    private bool visible;

    #region Unity

    private void Awake()
    {
        if (roundController == null)
            roundController = FindFirstObjectByType<MetaRoundController>();

        if (viewportCanvas == null)
            viewportCanvas = ViewportCanvasSystem.Instance != null
                ? ViewportCanvasSystem.Instance
                : FindFirstObjectByType<ViewportCanvasSystem>();

        if (captionPrefab == null)
            Debug.LogWarning("[UI] ShareLinksView has no caption prefab. The codes will show without captions.", this);
    }

    private void OnEnable()
    {
        if (roundController == null) return;

        roundController.RoundStarted += Hide;
        roundController.RoundResultShown += HandleRoundResultShown;
        roundController.MatchResultShown += Show;
    }

    private void OnDisable()
    {
        if (roundController != null)
        {
            roundController.RoundStarted -= Hide;
            roundController.RoundResultShown -= HandleRoundResultShown;
            roundController.MatchResultShown -= Show;
        }

        Hide();
    }

    private void OnDestroy()
    {
        if (block != null) Destroy(block.gameObject);
    }

#if UNITY_EDITOR
    private bool layoutDirty;

    // Lets the position and sizes be tuned in the Inspector while the block is on screen in Play Mode.
    private void OnValidate()
    {
        layoutDirty = true;
    }

    private void Update()
    {
        if (!layoutDirty) return;

        layoutDirty = false;
        if (block != null) ApplyLayout();
    }
#endif

    #endregion

    #region Show / Hide

    private void HandleRoundResultShown()
    {
        if (showOnRoundResults) Show();
    }

    [ContextMenu("TEST - Show (Play Mode)")]
    public void Show()
    {
        if (!Application.isPlaying || !EnsureBuilt()) return;

        ApplyLayout();

        if (visible) return;

        visible = true;
        block.gameObject.SetActive(true);
        Debug.Log("[UI] Share links shown", this);
    }

    [ContextMenu("TEST - Hide (Play Mode)")]
    public void Hide()
    {
        if (!visible) return;

        visible = false;
        if (block != null) block.gameObject.SetActive(false);
    }

    #endregion

    #region Build

    private bool EnsureBuilt()
    {
        if (block != null) return true;

        if (viewportCanvas == null || viewportCanvas.FullscreenRoot == null)
        {
            Debug.LogError("[UI] ShareLinksView found no viewport canvas. The share links will not show.", this);
            return false;
        }

        var blockObject = new GameObject("Share Links", typeof(RectTransform), typeof(Image));
        block = (RectTransform)blockObject.transform;
        block.SetParent(viewportCanvas.FullscreenRoot, false);

        // First in the full-screen root, so a screen fade still covers it.
        block.SetAsFirstSibling();

        panel = blockObject.GetComponent<Image>();
        panel.raycastTarget = false;

        if (logo != null) logoImage = CreateImage("Logo", logo);

        int count = links != null ? links.Length : 0;
        codeImages = new Image[count];
        captions = new UniText[count];

        for (int i = 0; i < count; i++)
        {
            if (links[i].code == null) continue;

            codeImages[i] = CreateImage($"Code {i + 1}", links[i].code);

            if (captionPrefab == null || string.IsNullOrEmpty(links[i].caption)) continue;

            UniText caption = Instantiate(captionPrefab, block, false);
            caption.name = $"Caption {i + 1}";
            caption.Text = links[i].caption;
            captions[i] = caption;
        }

        blockObject.SetActive(false);
        return true;
    }

    private Image CreateImage(string objectName, Sprite sprite)
    {
        var imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(block, false);

        var image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    #endregion

    #region Layout

    // One row: the logo, then the codes. Codes share a bottom line, so every caption sits right under its code.
    private void ApplyLayout()
    {
        float logoWidth = logoImage != null ? logoHeight * Aspect(logoImage.sprite) : 0f;

        int codeCount = 0;
        float tallestCode = 0f;
        bool anyCaption = false;

        for (int i = 0; i < codeImages.Length; i++)
        {
            if (codeImages[i] == null) continue;

            codeCount++;
            tallestCode = Mathf.Max(tallestCode, codeWidth / Aspect(codeImages[i].sprite));
            if (captions[i] != null) anyCaption = true;
        }

        float codesWidth = codeCount > 0 ? codeCount * codeWidth + (codeCount - 1) * spacing : 0f;
        float codesHeight = tallestCode + (anyCaption ? captionHeight : 0f);
        float contentHeight = Mathf.Max(logoImage != null ? logoHeight : 0f, codesHeight);
        float contentWidth = logoWidth + codesWidth + (logoImage != null && codeCount > 0 ? spacing : 0f);

        block.sizeDelta = new Vector2(contentWidth + padding * 2f, contentHeight + padding * 2f);

        float x = padding;

        if (logoImage != null)
        {
            Place(logoImage.rectTransform, x, padding + (contentHeight - logoHeight) * 0.5f, logoWidth, logoHeight);
            x += logoWidth + spacing;
        }

        float codesTop = padding + (contentHeight - codesHeight) * 0.5f;

        for (int i = 0; i < codeImages.Length; i++)
        {
            if (codeImages[i] == null) continue;

            float codeHeight = codeWidth / Aspect(codeImages[i].sprite);
            Place(codeImages[i].rectTransform, x, codesTop + tallestCode - codeHeight, codeWidth, codeHeight);

            if (captions[i] != null)
                Place((RectTransform)captions[i].transform, x, codesTop + tallestCode, codeWidth, captionHeight);

            x += codeWidth + spacing;
        }

        panel.color = panelColor;
        panel.sprite = panelSprite;
        panel.type = panelSprite != null ? Image.Type.Sliced : Image.Type.Simple;

        Vector2 corner = AnchorPoint(anchor);
        block.anchorMin = corner;
        block.anchorMax = corner;
        block.pivot = corner;
        block.anchoredPosition = new Vector2(Inward(corner.x, offset.x), Inward(corner.y, offset.y));
        block.localScale = new Vector3(scale, scale, 1f);
    }

    // Child rect measured from the block's top-left corner, y going down.
    private static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        Vector2 topLeft = new Vector2(0f, 1f);

        rect.anchorMin = topLeft;
        rect.anchorMax = topLeft;
        rect.pivot = topLeft;
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
    }

    // A positive distance moves away from the edge the block sticks to. A centred axis (0.5) just shifts.
    private static float Inward(float anchorOnAxis, float distance)
    {
        return anchorOnAxis > 0.75f ? -distance : distance;
    }

    private static Vector2 AnchorPoint(ScreenAnchor screenAnchor)
    {
        switch (screenAnchor)
        {
            case ScreenAnchor.TopLeft: return new Vector2(0f, 1f);
            case ScreenAnchor.TopCentre: return new Vector2(0.5f, 1f);
            case ScreenAnchor.TopRight: return new Vector2(1f, 1f);
            case ScreenAnchor.BottomLeft: return new Vector2(0f, 0f);
            case ScreenAnchor.BottomCentre: return new Vector2(0.5f, 0f);
            case ScreenAnchor.BottomRight: return new Vector2(1f, 0f);
            default: return new Vector2(0.5f, 0.5f);
        }
    }

    private static float Aspect(Sprite sprite)
    {
        if (sprite == null || sprite.rect.height <= 0f) return 1f;
        return sprite.rect.width / sprite.rect.height;
    }

    #endregion
}
