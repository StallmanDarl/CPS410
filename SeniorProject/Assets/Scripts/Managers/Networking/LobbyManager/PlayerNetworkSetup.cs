using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using TMPro;

public class PlayerNetworkSetup : NetworkBehaviour
{
    public NetworkVariable<FixedString64Bytes> syncedUsername = new NetworkVariable<FixedString64Bytes>(
        "Unassigned",
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    [SerializeField] private TextMeshProUGUI nameTagText;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsOwner)
        {
            syncedUsername.Value = UserManager.LocalUsername;
        }

        UpdateNameTag(syncedUsername.Value.ToString());

        syncedUsername.OnValueChanged += (oldName, newName) =>
        {
            UpdateNameTag(newName.ToString());
        };
    }

    private void UpdateNameTag(string playerName)
    {
        if (nameTagText != null)
        {
            nameTagText.text = playerName;
        }
        UnityEngine.Debug.Log($"Player connected with name: {playerName}");
    }
}
