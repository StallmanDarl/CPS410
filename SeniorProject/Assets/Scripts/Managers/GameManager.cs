using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TMP_Text knowledgeText;

    private NetworkVariable<int> knowledge = new NetworkVariable<int>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public int Knowledge => knowledge.Value;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        knowledge.OnValueChanged += OnKnowledgeChanged;
        UpdateKnowledgeUI(knowledge.Value);

        if (IsServer && NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadComplete += HandleSceneLoadComplete;
        }
    }

    public override void OnNetworkDespawn()
    {
        knowledge.OnValueChanged -= OnKnowledgeChanged;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnLoadComplete -= HandleSceneLoadComplete;
        }

        base.OnNetworkDespawn();
    }

    private void HandleSceneLoadComplete(ulong clientId, string sceneName, LoadSceneMode loadSceneMode)
    {
        if (!IsServer) return;
        StartCoroutine(EnablePlayerAfterSpawn(clientId));
    }

    private IEnumerator EnablePlayerAfterSpawn(ulong clientId)
    {
        yield return null;

        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null)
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

        var localPlayer = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject();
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
        if (!IsServer) return;

        if (amount <= 0)
            return;

        knowledge.Value += amount;
    }

    private void OnKnowledgeChanged(int oldVal, int newVal)
    {
        UpdateKnowledgeUI(newVal);
    }

    private void UpdateKnowledgeUI(int value)
    {
        if (knowledgeText != null)
            knowledgeText.text = value.ToString();
    }
}