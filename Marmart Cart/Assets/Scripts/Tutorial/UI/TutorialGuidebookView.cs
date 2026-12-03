using LightSide;
using UnityEngine;

/// <summary>
/// One player's guidebook ("How to shop like a human 101"), in the middle of
/// their view. Every page is a child object of Pages Root, laid out by hand in
/// the Tutorial Guidebook prefab; the page's object name is how a section
/// refers to it, and the order of the children is the order of the book.
/// Shows one page at a time. It only displays what TutorialGuidebookPresenter
/// tells it. Animates in unscaled time and turns its Update off when settled.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class TutorialGuidebookView : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private CanvasGroup canvasGroup;

    [Tooltip("The book itself, centred. The layout scales it; it pops a little when the book opens.")]
    [SerializeField] private RectTransform content;

    [Tooltip("Each direct child is one page. The child order is the page order.")]
    [SerializeField] private RectTransform pagesRoot;

    [Tooltip("Optional: shows which page of the open pop this is, for example \"1 / 2\".")]
    [SerializeField] private UniText pageCounter;

    [Tooltip(
        "Shown only when there is more than one page to turn: the page counter and the Pages hint. " +
        "A pop with a single page shows none of them.")]
    [SerializeField] private GameObject[] multiPageParts;

    [Header("Motion (real-time seconds)")]
    [Min(0.01f)]
    [SerializeField] private float showSeconds = 0.2f;

    [Min(0.01f)]
    [SerializeField] private float hideSeconds = 0.15f;

    [Tooltip("Scale the book starts from when it opens (1 = no pop).")]
    [Range(0.5f, 1f)]
    [SerializeField] private float openFromScale = 0.92f;

    private float layoutScale = 1f;
    private float shown01;
    private bool shownTarget;
    private int counterPage = -1;
    private int counterTotal = -1;
    private int popFirstPage;
    private int popLastPage;

    public bool IsOpen => shownTarget;
    public int CurrentPage { get; private set; } = -1;
    public int PageCount => pagesRoot != null ? pagesRoot.childCount : 0;

    private void Awake()
    {
        enabled = false;
    }

    private void Update()
    {
        float target = shownTarget ? 1f : 0f;
        shown01 = Mathf.MoveTowards(shown01, target, Time.unscaledDeltaTime / (shownTarget ? showSeconds : hideSeconds));
        Apply();

        if (shown01 != target) return;

        enabled = false;
        if (!shownTarget) gameObject.SetActive(false);
    }

    public void ApplyLayout(float scale)
    {
        layoutScale = scale;
        Apply();
    }

    /// <summary>The index of the page with this object name, or -1.</summary>
    public int FindPage(string pageName)
    {
        if (pagesRoot == null || string.IsNullOrEmpty(pageName)) return -1;

        for (int i = 0; i < pagesRoot.childCount; i++)
        {
            if (pagesRoot.GetChild(i).name == pageName) return i;
        }

        return -1;
    }

    /// <summary>
    /// Opens the book on a page. First and last say which pages belong to this
    /// pop (one section's pages): the counter counts inside that range.
    /// </summary>
    public void Open(int page, int unlockedPageCount, int popFirst, int popLast)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        popFirstPage = Mathf.Min(popFirst, popLast);
        popLastPage = Mathf.Max(popFirst, popLast);
        counterPage = -1;

        ShowPage(page, unlockedPageCount);
        shownTarget = true;
        Apply();
        enabled = true;
    }

    public void ShowPage(int page, int unlockedPageCount)
    {
        if (pagesRoot == null) return;

        CurrentPage = Mathf.Clamp(page, 0, Mathf.Max(0, PageCount - 1));

        for (int i = 0; i < pagesRoot.childCount; i++)
        {
            GameObject pageObject = pagesRoot.GetChild(i).gameObject;
            bool show = i == CurrentPage;
            if (pageObject.activeSelf != show) pageObject.SetActive(show);
        }

        // Inside the pop: "1 / 2". Turned back to an older page: its place in the whole book.
        bool inPop = CurrentPage >= popFirstPage && CurrentPage <= popLastPage;
        int number = inPop ? CurrentPage - popFirstPage + 1 : CurrentPage + 1;
        int total = inPop ? popLastPage - popFirstPage + 1 : Mathf.Max(unlockedPageCount, CurrentPage + 1);

        if (counterPage == number && counterTotal == total) return;

        counterPage = number;
        counterTotal = total;

        bool showParts = total > 1;

        if (multiPageParts != null)
        {
            for (int i = 0; i < multiPageParts.Length; i++)
            {
                GameObject part = multiPageParts[i];
                if (part != null && part.activeSelf != showParts) part.SetActive(showParts);
            }
        }

        if (pageCounter != null && showParts) pageCounter.Text = $"{number} / {total}";
    }

    public void Close(bool animate)
    {
        shownTarget = false;

        if (!animate || !gameObject.activeInHierarchy)
        {
            shown01 = 0f;
            Apply();
            enabled = false;
            if (gameObject.activeSelf) gameObject.SetActive(false);
            return;
        }

        enabled = true;
    }

    private void Apply()
    {
        float eased = 1f - (1f - shown01) * (1f - shown01);
        if (canvasGroup != null) canvasGroup.alpha = eased;

        if (content == null) return;

        float scale = layoutScale * Mathf.Lerp(openFromScale, 1f, eased);
        content.localScale = new Vector3(scale, scale, 1f);
    }
}
