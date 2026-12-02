using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Security.Cryptography;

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

        PlayerNetworkSetup[] allPlayers = FindObjectsOfType<PlayerNetworkSetup>();

        foreach (var player in allPlayers)
        {
            GameObject newRow = Instantiate(playerRowPrefab, contentPanel);

            TextMeshProUGUI nameText = newRow.GetComponentInChildren<TextMeshProUGUI>();
            if (nameText != null )
            {
                string playerName = player.syncedUsername.Value.ToString();

                if (string.IsNullOrEmpty(playerName) || playerName == "Unassigned") 
                {
                    playerName = "Connecting...";
                }

                nameText.text = playerName;
            }
        }

    }
   
}

