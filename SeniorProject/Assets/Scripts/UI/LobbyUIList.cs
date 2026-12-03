using UnityEngine;
using TMPro;
using Unity.Netcode;

public class LobbyUIList : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform contentPanel;
    [SerializeField] private GameObject playerRowPrefab;

    private void Update()
    {
        RefreshPlayerList();
    }

    public void RefreshPlayerList()
    {
        if (contentPanel == null || playerRowPrefab == null) return;

        foreach (Transform child in contentPanel)
        {
            Destroy(child.gameObject);
        }

        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsClient) return;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            GameObject newRow = Instantiate(playerRowPrefab, contentPanel);

            TextMeshProUGUI nameText = newRow.GetComponentInChildren<TextMeshProUGUI>();
            if (nameText != null)
            {
                string playerName = $"Player {client.ClientId}";

                if (client.PlayerObject != null)
                {
                    PlayerNetworkSetup networkSetup = client.PlayerObject.GetComponent<PlayerNetworkSetup>();
                    if (networkSetup != null)
                    {
                        string customName = networkSetup.syncedUsername.Value.ToString();
                        if (!string.IsNullOrEmpty(customName) && customName != "Unassigned")
                        {
                            playerName = customName;
                        }
                    }
                }

                if (client.ClientId == NetworkManager.Singleton.LocalClientId)
                {
                    playerName += " (You)";
                }

                nameText.text = playerName;
            }
        }
    }
}