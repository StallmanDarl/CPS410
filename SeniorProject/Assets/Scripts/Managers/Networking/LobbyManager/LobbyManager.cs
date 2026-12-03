using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using TMPro;
using System.Threading.Tasks;
using System.Diagnostics;

public class LobbyManager : MonoBehaviour
{
    //Assigns a reference to the UI objects being used
    [Header("UI References")]
    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private TextMeshProUGUI joinCodeText;
    [SerializeField] private string startingGameScene;
    [SerializeField] private UnityEngine.UI.Button startButton;

    private async void Start()
    {
        //Attempts to sign into the Unity Gaming Services
        await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    //Host Button Code
    public async void CreateRelay()
    {
        try
        {
            //Allows initially for host + 3 other players to join
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(3);

            //Creates join code
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            joinCodeText.text = "Invite Code: " + joinCode;

            //This gives the Unity Transport component data from Relay using dtls security
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, "dtls")
            );

            //Starts hosting
            NetworkManager.Singleton.StartHost();
            UnityEngine.Debug.Log("Hosting game with code: " + joinCode);
            startButton.gameObject.SetActive(true);
        }
        catch (RelayServiceException e)
        {
            UnityEngine.Debug.LogError(e);
        }
    }

    //Join Button Code
    public async void JoinRelay()
    {
        string joinCode = joinCodeInput.text;
        try
        {
            //Gets into host's allocation using the join code
            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            //Gives the client's Unity Transport component the data also using dtls security
            NetworkManager.Singleton.GetComponent<UnityTransport>().SetRelayServerData(
                AllocationUtils.ToRelayServerData(joinAllocation, "dtls")
            );

            //Starts the client
            NetworkManager.Singleton.StartClient();
            UnityEngine.Debug.Log("Successfully joined the host with code: " + joinCode);
        }
        catch (RelayServiceException e)
        {
            UnityEngine.Debug.LogError(e);
        }
    }

    public void StartGame()
    {
        // Ensure only the server/host can trigger the game start
        if (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsHost)
        {
            if (string.IsNullOrEmpty(startingGameScene))
            {
                UnityEngine.Debug.LogError("[LobbyManager] Starting Game Scene name is empty! Please assign it in the Inspector.");
                return;
            }

            UnityEngine.Debug.Log($"[LobbyManager] Loading game scene: {startingGameScene}");

            // This instructs Netcode to command all connected clients to transition scenes together
            PlayerStateController.GameHasStarted = true;
            NetworkManager.Singleton.SceneManager.LoadScene(startingGameScene, LoadSceneMode.Single);
        }
        else
        {
            UnityEngine.Debug.LogWarning("[LobbyManager] Only the host can start the game.");
        }
    }

}
