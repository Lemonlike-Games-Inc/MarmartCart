using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Runs each tutorial player's guidebook: opens it on the pages a section
/// lists when that section starts, turns pages (D-pad left and right), goes on
/// or closes (A), and reopens the latest page (Menu button). While a book is
/// open it tells that player's TutorialCourse, which holds their cart still;
/// the other players are not affected. The views live in the Banner layer of
/// ViewportCanvasSystem. See Docs/Design/onboarding-tutorial.md.
/// </summary>
[DisallowMultipleComponent]
public sealed class TutorialGuidebookPresenter : MonoBehaviour
{
    private const int MaxViews = PlayerViewService.MaxViews;

    [Header("References")]
    [SerializeField] private TutorialUIProfile profile;

    [Tooltip("Auto-found if left empty.")]
    [SerializeField] private ViewportCanvasSystem viewportCanvas;

    [Tooltip("Empty: every active TutorialCourse in the scene.")]
    [SerializeField] private TutorialCourse[] courses;

    [Header("Input")]
    [Tooltip("Real-time seconds after the book opens before A does anything, so a press meant for the game does not close it.")]
    [Min(0f)]
    [SerializeField] private float submitGuardSeconds = 0.35f;

    private sealed class PlayerBook
    {
        public TutorialGuidebookPresenter Owner;
        public TutorialCourse Course;
        public TutorialGuidebookView View;
        public CartControlScript BoundControl;
        public int UnlockedPages;

        // The pages of the latest pop (one section's pages): A walks through
        // these and then closes the book, whatever else is unlocked.
        public int PopFirst;
        public int PopLast;
        public float OpenedAt;

        public void HandlePrevious() { Owner.Step(this, -1); }
        public void HandleNext() { Owner.Step(this, 1); }
        public void HandleSubmit() { Owner.Submit(this); }
    }

    // Element 0 = P1. Null where no course exists for that player.
    private readonly PlayerBook[] books = new PlayerBook[MaxViews];
    private readonly System.Collections.Generic.List<string> pageNameBuffer = new System.Collections.Generic.List<string>(4);

    #region Unity

    private void Awake()
    {
        if (viewportCanvas == null)
            viewportCanvas = ViewportCanvasSystem.Instance != null
                ? ViewportCanvasSystem.Instance
                : FindFirstObjectByType<ViewportCanvasSystem>();

        if (courses == null || courses.Length == 0)
            courses = FindObjectsByType<TutorialCourse>(FindObjectsSortMode.None);

        for (int i = 0; i < courses.Length; i++)
        {
            TutorialCourse course = courses[i];
            if (course == null) continue;

            int slot = course.PlayerIndex - 1;
            if (slot < 0 || slot >= MaxViews || books[slot] != null) continue;

            books[slot] = new PlayerBook { Owner = this, Course = course };
        }

        if (profile == null || profile.GuidebookPrefab == null)
            Debug.LogError("[UI] TutorialGuidebookPresenter needs a TutorialUIProfile with a guidebook prefab. The guidebook will not show.", this);
    }

    private void OnEnable()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            if (books[i] == null) continue;

            books[i].Course.SectionStarted += HandleSectionStarted;
            books[i].Course.GuidebookRequested += HandleGuidebookRequested;
        }

        if (viewportCanvas != null) viewportCanvas.LayoutChanged += HandleLayoutChanged;
    }

    private void OnDisable()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            PlayerBook book = books[i];
            if (book == null) continue;

            Bind(book, null);

            if (book.Course != null)
            {
                book.Course.SectionStarted -= HandleSectionStarted;
                book.Course.GuidebookRequested -= HandleGuidebookRequested;
                if (book.Course.IsReading) book.Course.SetReading(false);
            }

            if (book.View != null) book.View.Close(false);
        }

        if (viewportCanvas != null) viewportCanvas.LayoutChanged -= HandleLayoutChanged;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            if (books[i] != null && books[i].View != null) Destroy(books[i].View.gameObject);
        }
    }

    private void Update()
    {
        for (int i = 0; i < MaxViews; i++)
        {
            PlayerBook book = books[i];
            if (book == null) continue;

            CartControlScript control = book.Course.CartControl;
            if (control != book.BoundControl) Bind(book, control);

            if (control == null || book.UnlockedPages <= 0) continue;
            if (book.View == null || book.View.IsOpen) continue;

            // The Menu button reopens the latest pop from its first page. Players are not told.
            if (control.PairedDevice is Gamepad pad && pad.startButton.wasPressedThisFrame)
                OpenBook(book, book.PopFirst);
        }
    }

    #endregion

    #region Course and Layout Events

    private void HandleSectionStarted(TutorialCourse course, TutorialSection section)
    {
        if (section == null || section.GuidebookPageCount == 0) return;

        pageNameBuffer.Clear();
        for (int i = 0; i < section.GuidebookPageCount; i++) pageNameBuffer.Add(section.GetGuidebookPage(i));

        OpenPages(course, $"section '{section.DisplayName}'");
    }

    private void HandleGuidebookRequested(TutorialCourse course, string[] pageNames)
    {
        pageNameBuffer.Clear();
        pageNameBuffer.AddRange(pageNames);

        OpenPages(course, "a guidebook zone");
    }

    // Opens the player's book on the first page named in the buffer and
    // unlocks every page up to the last one named.
    private void OpenPages(TutorialCourse course, string askedBy)
    {
        PlayerBook book = FindBook(course);
        if (book == null) return;

        if (!EnsureView(book))
        {
            Debug.LogWarning($"[UI] P{course.PlayerIndex} guidebook could not open for {askedBy}: the view is not ready.", this);
            return;
        }

        int firstPage = -1;
        int lastPage = -1;

        for (int i = 0; i < pageNameBuffer.Count; i++)
        {
            int page = book.View.FindPage(pageNameBuffer[i]);

            if (page < 0)
            {
                Debug.LogWarning($"[UI] Guidebook has no page named '{pageNameBuffer[i]}' ({askedBy}).", this);
                continue;
            }

            if (firstPage < 0 || page < firstPage) firstPage = page;
            if (page > lastPage) lastPage = page;
        }

        if (firstPage < 0) return;

        book.UnlockedPages = Mathf.Max(book.UnlockedPages, lastPage + 1);
        book.PopFirst = firstPage;
        book.PopLast = lastPage;
        OpenBook(book, firstPage);
    }

    private void HandleLayoutChanged()
    {
        if (viewportCanvas == null || profile == null) return;

        float scale = profile.GetGuidebookScale(viewportCanvas.ActivePlayerCount);

        for (int i = 0; i < MaxViews; i++)
        {
            if (books[i] != null && books[i].View != null) books[i].View.ApplyLayout(scale);
        }
    }

    #endregion

    #region Book

    private void OpenBook(PlayerBook book, int page)
    {
        if (!EnsureView(book)) return;

        book.View.ApplyLayout(profile.GetGuidebookScale(viewportCanvas.ActivePlayerCount));
        book.View.Open(page, book.UnlockedPages, book.PopFirst, book.PopLast);
        book.OpenedAt = Time.unscaledTime;
        book.Course.SetReading(true);
    }

    private void CloseBook(PlayerBook book)
    {
        book.View.Close(true);
        book.Course.SetReading(false);
    }

    private void Step(PlayerBook book, int direction)
    {
        if (book.View == null || !book.View.IsOpen) return;

        int page = Mathf.Clamp(book.View.CurrentPage + direction, 0, book.UnlockedPages - 1);
        if (page != book.View.CurrentPage) book.View.ShowPage(page, book.UnlockedPages);
    }

    // A goes to the next page of the pop while there is one, and closes the
    // book on its last page. On an older page (turned back with the D-pad) it closes.
    private void Submit(PlayerBook book)
    {
        if (book.View == null || !book.View.IsOpen) return;
        if (Time.unscaledTime - book.OpenedAt < submitGuardSeconds) return;

        int page = book.View.CurrentPage;

        if (page >= book.PopFirst && page < book.PopLast)
            book.View.ShowPage(page + 1, book.UnlockedPages);
        else
            CloseBook(book);
    }

    private bool EnsureView(PlayerBook book)
    {
        if (book.View != null) return true;
        if (profile == null || profile.GuidebookPrefab == null) return false;
        if (viewportCanvas == null || !viewportCanvas.IsReady) return false;

        int playerIndex = book.Course.PlayerIndex;

        if (!viewportCanvas.TryGetPlayerLayer(playerIndex, ViewportCanvasSystem.PlayerLayer.Banner, out RectTransform layer))
            return false;

        TutorialGuidebookView view = Instantiate(profile.GuidebookPrefab, layer, false);
        view.name = $"P{playerIndex} Tutorial Guidebook";

        RectTransform rect = (RectTransform)view.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        view.Close(false);
        book.View = view;
        return true;
    }

    // Page turning and A come from the player's own cart input, so each
    // player only moves their own book.
    private void Bind(PlayerBook book, CartControlScript control)
    {
        if (book.BoundControl != null)
        {
            book.BoundControl.OnTutorialPrev -= book.HandlePrevious;
            book.BoundControl.OnTutorialNext -= book.HandleNext;
            book.BoundControl.OnMenuSubmitPressed -= book.HandleSubmit;
        }

        book.BoundControl = control;
        if (control == null) return;

        control.OnTutorialPrev += book.HandlePrevious;
        control.OnTutorialNext += book.HandleNext;
        control.OnMenuSubmitPressed += book.HandleSubmit;
    }

    private PlayerBook FindBook(TutorialCourse course)
    {
        for (int i = 0; i < MaxViews; i++)
        {
            if (books[i] != null && books[i].Course == course) return books[i];
        }

        return null;
    }

    #endregion
}
