using System;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using static System.Net.Mime.MediaTypeNames;

public enum GameState
{
    Playing,
    Paused,
    Won,
    Lost
}

public class GameManager : NetworkBehaviour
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

    private NetworkVariable<int> knowledge = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private NetworkVariable<GameState> gameState = new NetworkVariable<GameState>(
        GameState.Playing,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public int Knowledge => knowledge.Value;
    public int KnowledgeToWin => knowledgeToWin;
    public GameState State => gameState.Value;

    public event Action<int> OnKnowledgeChanged;
    public event Action<GameState> OnStateChanged;

    public static bool IsGameplayBlocked =>
        Instance != null && Instance.State != GameState.Playing;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Time.timeScale = 1f;

        if (persistAcrossScenes)
        {
            if (transform.parent != null) transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }

        if (FindAnyObjectByType<GameScreensUI>() == null)
            gameObject.AddComponent<GameScreensUI>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            knowledge.Value = saveProgress
                ? PlayerPrefs.GetInt(saveKey, startingKnowledge)
                : startingKnowledge;
            gameState.Value = GameState.Playing;
        }

        knowledge.OnValueChanged += HandleKnowledgeChanged;
        gameState.OnValueChanged += HandleGameStateChanged;

        UpdateKnowledgeUI(knowledge.Value);
        ApplyLocalStateVisuals(gameState.Value);

        if (IsServer && NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadComplete += HandleSceneLoadComplete;
        }
    }

    public override void OnNetworkDespawn()
    {
        knowledge.OnValueChanged -= HandleKnowledgeChanged;
        gameState.OnValueChanged -= HandleGameStateChanged;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadComplete -= HandleSceneLoadComplete;
        }

        base.OnNetworkDespawn();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }

    private void HandleSceneLoadComplete(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
    {
        if (!IsServer) return;
        StartCoroutine(EnablePlayerAfterSpawn(clientId));
    }

    private IEnumerator EnablePlayerAfterSpawn(ulong clientId)
    {
        yield return null;

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
            client.PlayerObject != null)
        {
            PlayerStateController controller = client.PlayerObject.GetComponent<PlayerStateController>();
            if (controller != null)
            {
                EnableGameplayClientRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
            }
        }
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void EnableGameplayClientRpc(RpcParams rpcParams = default)
    {
        PlayerStateController.GameHasStarted = true;

        var localPlayer = NetworkManager.Singleton != null
            ? NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject()
            : null;

        if (localPlayer != null)
        {
            PlayerStateController controller = localPlayer.GetComponent<PlayerStateController>();
            if (controller != null)
            {
                controller.EnableGameplay();
            }
        }
    }

    public void AddKnowledge(int amount)
    {
        if (!IsServer || amount <= 0)
            return;

        knowledge.Value = (int)Math.Min((long)knowledge.Value + amount, int.MaxValue);

        if (saveProgress)
            Save();

        if (knowledgeToWin > 0 && knowledge.Value >= knowledgeToWin)
            Win();
    }

    public void Pause()
    {
        if (!IsServer)
        {
            RequestSetStateServerRpc(GameState.Paused);
            return;
        }

        if (gameState.Value == GameState.Playing)
            gameState.Value = GameState.Paused;
    }

    public void Resume()
    {
        if (!IsServer)
        {
            RequestSetStateServerRpc(GameState.Playing);
            return;
        }

        if (gameState.Value == GameState.Paused)
            gameState.Value = GameState.Playing;
    }

    public void TogglePause()
    {
        if (gameState.Value == GameState.Playing) Pause();
        else if (gameState.Value == GameState.Paused) Resume();
    }

    public void Win()
    {
        if (!IsServer) return;

        if (gameState.Value == GameState.Playing)
            gameState.Value = GameState.Won;
    }

    public void Lose()
    {
        if (!IsServer) return;

        if (gameState.Value == GameState.Playing)
            gameState.Value = GameState.Lost;
    }

    [Rpc(SendTo.Server)]
    private void RequestSetStateServerRpc(GameState requestedState)
    {
        if (requestedState == GameState.Paused && gameState.Value == GameState.Playing)
            gameState.Value = GameState.Paused;
        else if (requestedState == GameState.Playing && gameState.Value == GameState.Paused)
            gameState.Value = GameState.Playing;
    }

    public void Restart()
    {
        if (IsServer && NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            gameState.Value = GameState.Playing;
            NetworkManager.Singleton.SceneManager.LoadScene(
                SceneManager.GetActiveScene().name,
                LoadSceneMode.Single
            );
        }
        else if (!NetworkManager.Singleton.IsListening)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ResetProgress()
    {
        if (!IsServer) return;

        knowledge.Value = startingKnowledge;

        if (saveProgress)
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }
    }

    private void HandleKnowledgeChanged(int oldVal, int newVal)
    {
        UpdateKnowledgeUI(newVal);
        OnKnowledgeChanged?.Invoke(newVal);
    }

    private void HandleGameStateChanged(GameState oldState, GameState newState)
    {
        ApplyLocalStateVisuals(newState);
        OnStateChanged?.Invoke(newState);
    }

    private void ApplyLocalStateVisuals(GameState state)
    {
        // Keep Time.timeScale at 1f in multiplayer so network updates and coroutines continue cleanly
        Time.timeScale = 1f;

        if (state == GameState.Playing)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void UpdateKnowledgeUI(int value)
    {
        if (knowledgeText != null)
            knowledgeText.text = value.ToString();
    }

    private void Save()
    {
        PlayerPrefs.SetInt(saveKey, knowledge.Value);
        PlayerPrefs.Save();
    }
}