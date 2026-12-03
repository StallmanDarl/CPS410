using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerCameraSetup : NetworkBehaviour
{
    [Header("Camera References on Player Prefab")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener audioListener;

    private void Awake()
    {
        SetCameraActive(false);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        string sceneName = SceneManager.GetActiveScene().name;
        bool isMenuScene = sceneName.Contains("Menu") || sceneName.Contains("Lobby");

        if (!IsOwner || isMenuScene)
        {
            SetCameraActive(false);
            return;
        }

        ActivateGameplayCamera();
    }

    private void LateUpdate()
    {
        if (!IsSpawned) return;

        if (!IsOwner)
        {
            if (playerCamera != null && (playerCamera.enabled || playerCamera.gameObject.activeSelf))
            {
                SetCameraActive(false);
            }
            return;
        }

        string sceneName = SceneManager.GetActiveScene().name;
        bool isMenuScene = sceneName.Contains("Menu") || sceneName.Contains("Lobby");
        if (!isMenuScene && playerCamera != null && !playerCamera.enabled)
        {
            SetCameraActive(true);
        }
    }

    public void ActivateGameplayCamera()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!IsOwner || sceneName.Contains("Menu") || sceneName.Contains("Lobby"))
        {
            SetCameraActive(false);
            return;
        }

        PlayerCameraSetup[] allPlayerCams = FindObjectsByType<PlayerCameraSetup>(FindObjectsSortMode.None);
        foreach (PlayerCameraSetup setup in allPlayerCams)
        {
            if (setup != this)
            {
                setup.SetCameraActive(false);
            }
        }

        Camera[] allCameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        foreach (Camera cam in allCameras)
        {
            if (cam != playerCamera && cam.transform.root != transform.root)
            {
                cam.enabled = false;
                AudioListener otherListener = cam.GetComponent<AudioListener>();
                if (otherListener != null) otherListener.enabled = false;
            }
        }

        SetCameraActive(true);
    }

    private void SetCameraActive(bool active)
    {
        if (playerCamera != null)
        {
            if (!playerCamera.gameObject.activeSelf && active)
                playerCamera.gameObject.SetActive(true);

            playerCamera.enabled = active;
        }

        if (audioListener != null)
        {
            audioListener.enabled = active;
        }
    }
}