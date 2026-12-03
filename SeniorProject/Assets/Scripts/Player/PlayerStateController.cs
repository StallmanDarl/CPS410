using System.Diagnostics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerStateController : NetworkBehaviour
{
    public static bool GameHasStarted = false;

    [Header("Components to Disable in Lobby")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private MonoBehaviour[] scriptsToDisable;
    [SerializeField] private CharacterController characterController;

    private bool gameplayEnabled = false;

    //Don't delete this shit
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        GameHasStarted = false;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        string currentSceneName = SceneManager.GetActiveScene().name;
        bool isMenuScene = currentSceneName.Contains("Menu") || currentSceneName.Contains("Lobby");

        if (!IsOwner)
        {
            if (playerInput != null) playerInput.enabled = false;
            foreach (var script in scriptsToDisable)
            {
                if (script != null) script.enabled = false;
            }
            return;
        }

        if (isMenuScene && !GameHasStarted)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (characterController != null) characterController.enabled = false;
            if (playerInput != null) playerInput.enabled = false;

            foreach (var script in scriptsToDisable)
            {
                if (script != null) script.enabled = false;
            }
        }
        else if (!isMenuScene)
        {
            GameHasStarted = true;
            EnableGameplay();
        }
    }

    public void EnableGameplay()
    {
        if (!IsOwner || gameplayEnabled) return;
        gameplayEnabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (characterController != null)
        {
            characterController.enabled = true;
        }

        if (playerInput != null)
        {
            playerInput.enabled = true;
            playerInput.ActivateInput();

            if (playerInput.actions != null)
            {
                var playerMap = playerInput.actions.FindActionMap("Player", throwIfNotFound: false);
                if (playerMap != null)
                {
                    playerMap.Enable();
                }
                else
                {
                    UnityEngine.Debug.LogWarning("[PlayerStateController] Could not find 'Player' action map.");
                }
            }
        }

        foreach (var script in scriptsToDisable)
        {
            if (script != null) script.enabled = true;
        }
    }
}