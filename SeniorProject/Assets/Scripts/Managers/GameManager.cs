using System;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing,
    Paused,
    Won,
    Lost
}

/// <summary>
/// Central game state for The Archives Beneath.
/// API used by other scripts (QuestionPedestal, EnemyHealth):
///   - GameManager.Instance
///   - Knowledge (read)
///   - AddKnowledge(int amount)
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TMP_Text knowledgeText;

    [Header("Progression")]
    [SerializeField, Min(0)] private int startingKnowledge = 0;

    [Header("Win Condition")]
    [Tooltip("Reaching this much Knowledge wins the game. Set to 0 to disable.")]
    [SerializeField, Min(0)] private int knowledgeToWin = 100;

    [Header("Persistence (optional)")]
    [SerializeField] private bool saveProgress = false;
    [SerializeField] private string saveKey = "ArchivesBeneath_Knowledge";

    [Header("Options")]
    [SerializeField] private bool persistAcrossScenes = false;

    /// <summary>Total accumulated Knowledge. Used for target-grade selection and rewards.</summary>
    public int Knowledge { get; private set; }

    /// <summary>Raised whenever Knowledge changes. Argument is the new total.</summary>
    public event Action<int> OnKnowledgeChanged;

    /// <summary>Current game state (Playing, Paused, Won, Lost).</summary>
    public GameState State { get; private set; } = GameState.Playing;

    /// <summary>Raised whenever the game state changes. Argument is the new state.</summary>
    public event Action<GameState> OnStateChanged;

    /// <summary>Knowledge needed to win (0 = no win by Knowledge).</summary>
    public int KnowledgeToWin => knowledgeToWin;

    /// <summary>True while the game is paused or finished. Gameplay scripts should stop reacting to input.</summary>
    public static bool IsGameplayBlocked =>
        Instance != null && Instance.State != GameState.Playing;

    private void Awake()
    {
        // Singleton: keep the first instance, destroy duplicates.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        State = GameState.Playing;
        Time.timeScale = 1f;

        if (persistAcrossScenes)
        {
            // DontDestroyOnLoad only works on root objects.
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        Knowledge = saveProgress ? PlayerPrefs.GetInt(saveKey, startingKnowledge) : startingKnowledge;
        UpdateKnowledgeUI();

        // Pause / Win / Game Over screens. Added automatically so no scene setup is needed.
        if (FindAnyObjectByType<GameScreensUI>() == null)
            gameObject.AddComponent<GameScreensUI>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    /// <summary>Adds Knowledge (correct answers, enemy kills). Zero or negative amounts are ignored.</summary>
    public void AddKnowledge(int amount)
    {
        if (amount <= 0)
            return;

        // Guard against int overflow.
        Knowledge = (int)Math.Min((long)Knowledge + amount, int.MaxValue);
        NotifyChanged();

        if (saveProgress) Save();

        if (knowledgeToWin > 0 && Knowledge >= knowledgeToWin)
            Win();
    }

    // ---------- Game state ----------

    /// <summary>Pauses the game (only while playing).</summary>
    public void Pause()
    {
        if (State == GameState.Playing)
            SetState(GameState.Paused);
    }

    /// <summary>Resumes the game (only while paused).</summary>
    public void Resume()
    {
        if (State == GameState.Paused)
            SetState(GameState.Playing);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing) Pause();
        else if (State == GameState.Paused) Resume();
    }

    /// <summary>Ends the game with a win.</summary>
    public void Win()
    {
        if (State == GameState.Playing)
            SetState(GameState.Won);
    }

    /// <summary>Ends the game with a loss (e.g., player died).</summary>
    public void Lose()
    {
        if (State == GameState.Playing)
            SetState(GameState.Lost);
    }

    /// <summary>Reloads the current scene and starts a fresh run.</summary>
    public void Restart()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>Quits the application (stops Play mode in the editor).</summary>
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetState(GameState newState)
    {
        if (State == newState) return;

        State = newState;
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;

        if (newState == GameState.Playing)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        OnStateChanged?.Invoke(newState);
    }

    /// <summary>Resets Knowledge to the starting value (testing / new game).</summary>
    public void ResetProgress()
    {
        Knowledge = startingKnowledge;
        NotifyChanged();

        if (saveProgress)
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }
    }

    private void NotifyChanged()
    {
        UpdateKnowledgeUI();
        OnKnowledgeChanged?.Invoke(Knowledge);
    }

    private void UpdateKnowledgeUI()
    {
        if (knowledgeText != null)
            knowledgeText.text = Knowledge.ToString();
    }

    private void Save()
    {
        PlayerPrefs.SetInt(saveKey, Knowledge);
        PlayerPrefs.Save();
    }
}
