using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Pause, Win and Game Over screens. Listens to GameManager.OnStateChanged.
/// Builds its own canvas and buttons at runtime, so no scene setup is needed:
/// just add this component to any active GameObject (e.g., the GameManager object).
/// Esc toggles pause.
/// </summary>
public class GameScreensUI : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private string pauseTitle = "Paused";
    [SerializeField] private string winTitle = "You Win!";
    [SerializeField] private string loseTitle = "Game Over";

    private GameObject pausePanel;
    private GameObject winPanel;
    private GameObject losePanel;
    private GameManager subscribedTo;

    private void Start()
    {
        BuildUI();
        EnsureEventSystem();
        HideAll();
        TrySubscribe();
    }

    private void Update()
    {
        // GameManager may be created after this script; keep trying until subscribed.
        if (subscribedTo == null) TrySubscribe();

        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame &&
            GameManager.Instance != null)
        {
            GameManager.Instance.TogglePause();
        }
    }

    private void OnDestroy()
    {
        if (subscribedTo != null)
            subscribedTo.OnStateChanged -= HandleStateChanged;
    }

    private void TrySubscribe()
    {
        if (GameManager.Instance == null) return;
        subscribedTo = GameManager.Instance;
        subscribedTo.OnStateChanged += HandleStateChanged;
    }

    private void HandleStateChanged(GameState state)
    {
        HideAll();
        switch (state)
        {
            case GameState.Paused: pausePanel.SetActive(true); break;
            case GameState.Won:    winPanel.SetActive(true);   break;
            case GameState.Lost:   losePanel.SetActive(true);  break;
        }
    }

    private void HideAll()
    {
        pausePanel.SetActive(false);
        winPanel.SetActive(false);
        losePanel.SetActive(false);
    }

    // ---------- Runtime UI construction ----------

    private void BuildUI()
    {
        var canvasGO = new GameObject("GameScreensCanvas");
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        pausePanel = BuildPanel(canvasGO.transform, pauseTitle,
            ("Resume",  () => GameManager.Instance.Resume()),
            ("Restart", () => GameManager.Instance.Restart()),
            ("Quit",    () => GameManager.Instance.QuitGame()));

        winPanel = BuildPanel(canvasGO.transform, winTitle,
            ("Play Again", () => GameManager.Instance.Restart()),
            ("Quit",       () => GameManager.Instance.QuitGame()));

        losePanel = BuildPanel(canvasGO.transform, loseTitle,
            ("Retry", () => GameManager.Instance.Restart()),
            ("Quit",  () => GameManager.Instance.QuitGame()));
    }

    private GameObject BuildPanel(Transform parent, string title,
        params (string label, UnityEngine.Events.UnityAction action)[] buttons)
    {
        var panel = new GameObject(title + "Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        var layoutGO = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
        layoutGO.transform.SetParent(panel.transform, false);
        var layoutRect = layoutGO.GetComponent<RectTransform>();
        layoutRect.anchorMin = layoutRect.anchorMax = new Vector2(0.5f, 0.5f);
        layoutRect.sizeDelta = new Vector2(500, 600);
        var layout = layoutGO.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 24;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        MakeText(layoutGO.transform, title, 96, 140);

        foreach (var (label, action) in buttons)
            MakeButton(layoutGO.transform, label, action);

        return panel;
    }

    private static TMP_Text MakeText(Transform parent, string text, float size, float height)
    {
        var go = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        go.AddComponent<LayoutElement>().preferredHeight = height;
        return tmp;
    }

    private static void MakeButton(Transform parent, string label, UnityEngine.Events.UnityAction action)
    {
        var go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = new Color(0.2f, 0.25f, 0.4f, 1f);
        go.AddComponent<LayoutElement>().preferredHeight = 90;
        go.GetComponent<Button>().onClick.AddListener(action);

        var text = MakeText(go.transform, label, 48, 90);
        var rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        text.gameObject.name = "Label";
        Destroy(text.GetComponent<LayoutElement>());
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        DontDestroyOnLoad(go);
    }
}
