using UnityEngine;

public static class LateJoinNetworking
{
    /// Call on the host immediately after a lobby is created or when a wave starts.
    public static void AllowLateJoin(Unity.Netcode.NetworkManager networkManager)
    {
        if (networkManager == null) return;
        networkManager.EnableSceneManagement = true;

        // NGO NetworkVariables and spawned NetworkObjects are delivered to clients
        // that connect after the match is already running.
        networkManager.ConnectionApproval = true;
    }

    public static bool CanJoin(int connectedPlayerCount)
    {
        return connectedPlayerCount < 4;
    }
}
