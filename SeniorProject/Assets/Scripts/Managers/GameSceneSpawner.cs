using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class GameSceneSpawner : NetworkBehaviour
{
    [Header("Custom Spawn Points")]
    [SerializeField] private Transform[] spawnPoints;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            StartCoroutine(PlacePlayersAndStartRoutine());
        }
    }

    private IEnumerator PlacePlayersAndStartRoutine()
    {
        // Wait one physics step so scene colliders and spawned player objects settle
        yield return new WaitForFixedUpdate();
        yield return null;

        int index = 0;
        foreach (var kvp in NetworkManager.Singleton.ConnectedClients)
        {
            NetworkObject playerObj = kvp.Value.PlayerObject;
            if (playerObj == null) continue;

            Vector3 targetPos;
            Quaternion targetRot;

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform sp = spawnPoints[index % spawnPoints.Length];
                targetPos = sp.position;
                targetRot = sp.rotation;
            }
            else
            {
                targetPos = new Vector3(index * 2f, 1f, 0f);
                targetRot = Quaternion.identity;
            }

            CharacterController cc = playerObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            playerObj.transform.SetPositionAndRotation(targetPos, targetRot);

            if (cc != null) cc.enabled = true;

            index++;
        }

        EnableGamePlayForAllClientRpc();
    }

    [ClientRpc]
    private void EnableGamePlayForAllClientRpc()
    {
        PlayerStateController.GameHasStarted = true;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SpawnManager != null)
        {
            NetworkObject localPlayer = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject();
            if (localPlayer != null)
            {
                PlayerStateController controller = localPlayer.GetComponent<PlayerStateController>();
                if (controller != null)
                {
                    controller.EnableGameplay();
                }
            }
        }
    }
}