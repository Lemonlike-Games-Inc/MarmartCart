using UnityEngine;

/// <summary>
/// The box that closes a tutorial section's way out. Closed: solid and in the
/// closed colour. Opened: passable at once, shows the open colour for a moment,
/// then disappears. Optional per section.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialSectionGate : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Tooltip("Auto-found on this object if left empty.")]
    [SerializeField] private Renderer gateRenderer;

    [Tooltip("The solid collider that blocks the cart. Auto-found on this object if left empty.")]
    [SerializeField] private Collider gateCollider;

    [SerializeField] private Color closedColor = new Color(0.9f, 0.15f, 0.15f, 0.6f);
    [SerializeField] private Color openColor = new Color(0.2f, 0.85f, 0.3f, 0.6f);

    [Tooltip("How long the open colour shows before the gate disappears.")]
    [Min(0f)]
    [SerializeField] private float openShowSeconds = 0.8f;

    private MaterialPropertyBlock block;
    private float hideTimer;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        ResolveParts();
        enabled = false;
    }

    private void Update()
    {
        hideTimer -= Time.deltaTime;
        if (hideTimer > 0f) return;

        if (gateRenderer != null) gateRenderer.enabled = false;
        enabled = false;
    }

    public void Close()
    {
        ResolveParts();
        IsOpen = false;
        enabled = false;

        if (gateCollider != null) gateCollider.enabled = true;

        if (gateRenderer != null)
        {
            gateRenderer.enabled = true;
            SetColor(closedColor);
        }
    }

    public void Open()
    {
        ResolveParts();
        if (IsOpen) return;

        IsOpen = true;
        if (gateCollider != null) gateCollider.enabled = false;

        SetColor(openColor);
        hideTimer = openShowSeconds;
        enabled = true;
    }

    private void ResolveParts()
    {
        if (gateRenderer == null) gateRenderer = GetComponent<Renderer>();
        if (gateCollider == null) gateCollider = GetComponent<Collider>();
    }

    private void SetColor(Color color)
    {
        if (gateRenderer == null) return;

        block ??= new MaterialPropertyBlock();
        gateRenderer.GetPropertyBlock(block);
        block.SetColor(BaseColorId, color);
        gateRenderer.SetPropertyBlock(block);
    }
}
