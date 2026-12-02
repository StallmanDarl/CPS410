using UnityEngine;
using TMPro;
using System.Diagnostics;

public class UserManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject usernamePanel;
    [SerializeField] private GameObject mainmenuPanel;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TextMeshProUGUI playerIdText;

    public static string LocalUsername { get; private set; }
    public static string LocalPlayerId { get; private set; }

    private void Start()
    {
        LoadOrCreateUserData();
    }
    private void LoadOrCreateUserData()
    {
        if (PlayerPrefs.HasKey("PlayerID"))
        {
            LocalPlayerId = PlayerPrefs.GetString("PlayerID");
        }
        else 
        {
            LocalPlayerId = "Player_" + Random.Range(1000,9999);
            PlayerPrefs.SetString("PlayerID", LocalPlayerId);
            PlayerPrefs.Save();
        }

        if (PlayerPrefs.HasKey("Username"))
        {
            LocalUsername = PlayerPrefs.GetString("Username");

            if (usernamePanel != null && mainmenuPanel != null) 
            {
                usernamePanel.SetActive(false);
                mainmenuPanel.SetActive(true);
            }
        }
        else
        {
            if (usernamePanel != null && mainmenuPanel != null) 
            {
                mainmenuPanel.SetActive(false);
                usernamePanel.SetActive(true);
            }
        }

        if (playerIdText != null)
        {
            playerIdText.text = "ID: " + LocalPlayerId;
        }
    }    
    public void SaveUsername()
    {
        string enteredName = usernameInput.text.Trim();

        if (string.IsNullOrEmpty(enteredName))
        {
            UnityEngine.Debug.LogWarning("Username cannot be empty!");
            return;
        }

        LocalUsername = enteredName;

        PlayerPrefs.SetString("Username", LocalUsername);
        PlayerPrefs.Save();

       UnityEngine.Debug.Log($"Saved Player's Username: {LocalUsername} with Player ID: {LocalPlayerId}");

        if (usernamePanel != null && mainmenuPanel != null)
        {
            usernamePanel.SetActive(false);
            mainmenuPanel.SetActive(true);
        }
    }
}
