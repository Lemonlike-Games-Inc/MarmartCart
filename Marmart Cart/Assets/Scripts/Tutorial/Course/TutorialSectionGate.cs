using UnityEngine;

/// <summary>
/// The block that closes a tutorial section's way out. Closed: solid and in
/// the closed colour. Opened (the section's missions are done): passable at
/// once, shows the open colour for a moment, fades and disappears. A section
/// finds the gate among its children. Optional per section.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialSectionGate : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Tooltip("Auto-found on this object if left empty. Its material needs a _BaseColor (URP Lit or Unlit, transparent).")]
    [SerializeField] private Renderer gateRenderer;

    [Tooltip("The solid collider that blocks the cart. Auto-found on this object if left empty.")]
    [SerializeField] private Collider gateCollider;

    [SerializeField] private Color closedColor = new Color(0.9f, 0.15f, 0.15f, 0.55f);
    [SerializeField] private Color openColor = new Color(0.2f, 0.85f, 0.3f, 0.55f);

    [Tooltip("Seconds the open colour shows before the gate starts to fade.")]
    [Min(0f)]
    [SerializeField] private float openShowSeconds = 0.5f;

    [Tooltip("Seconds the gate takes to fade out after that.")]
    [Min(0f)]
    [SerializeField] private float fadeSeconds = 0.4f;

    private MaterialPropertyBlock block;
    private float openTimer;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        ResolveParts();
        enabled = false;
    }

    private void Update()
    {
        openTimer += Time.deltaTime;

        if (openTimer < openShowSeconds) return;

        float fade01 = fadeSeconds > 0f ? Mathf.Clamp01((openTimer - openShowSeconds) / fadeSeconds) : 1f;

        if (fade01 < 1f)
        {
            Color color = openColor;
            color.a *= 1f - fade01;
            SetColor(color);
            return;
        }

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
        openTimer = 0f;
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
