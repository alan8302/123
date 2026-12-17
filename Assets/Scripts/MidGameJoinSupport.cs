using Unity.Netcode;
using UnityEngine;

/// Configures Netcode to accept clients who connect after the match has started.
[DisallowMultipleComponent]
public class MidGameJoinSupport : NetworkBehaviour
{
    private const int MaxPlayers = 4;

    public NetworkVariable<bool> MatchStarted = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateSupport()
    {
        if (FindObjectOfType<MidGameJoinSupport>() != null) return;
        var go = new GameObject("Mid-Game Join Support");
        go.AddComponent<NetworkObject>();
        go.AddComponent<MidGameJoinSupport>();
        DontDestroyOnLoad(go);
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        NetworkManager.ConnectionApproval = true;
        NetworkManager.ConnectionApprovalCallback = ApprovalCallback;
        NetworkManager.OnClientConnectedCallback += OnClientConnected;
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager != null)
        {
            NetworkManager.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.ConnectionApprovalCallback = null;
        }
    }

    private void ApprovalCallback(ConnectionApprovalRequest request, ConnectionApprovalResponse response)
    {
        bool hasCapacity = NetworkManager.ConnectedClients.Count < MaxPlayers;
        response.Approved = hasCapacity;
        response.CreatePlayerObject = true;
        response.Pending = false;
        response.Reason = hasCapacity ? string.Empty : "The match already has four players.";

        // Rejected/late-connecting player objects are avoided when the room is full.
        if (response.Approved)
            response.Position = Vector3.zero;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!IsServer) return;
        SyncCurrentMatchClientRpc(clientId);
    }

    [ClientRpc]
    private void SyncCurrentMatchClientRpc(ulong targetClientId)
    {
        if (NetworkManager.Singleton.LocalClientId != targetClientId) return;

        NetworkedTowerDefenseGame game = FindObjectOfType<NetworkedTowerDefenseGame>();
        if (game == null)
        {
            Debug.Log("Late join accepted. Waiting for match state objects.");
            return;
        }

        Debug.Log("Late join synchronized: coins=" + game.coins.Value
            + ", lives=" + game.lives.Value
            + ", wave=" + game.wave.Value
            + ", inProgress=" + game.started.Value);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SetMatchStartedServerRpc(bool value)
    {
        MatchStarted.Value = value;
    }
}
