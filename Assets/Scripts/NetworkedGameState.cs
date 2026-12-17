using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Authoritative shared state for a multiplayer tower-defense match.
/// Add this component to a NetworkObject in the starting scene.
/// </summary>
public class NetworkedGameState : NetworkBehaviour
{
    public static NetworkedGameState Instance { get; private set; }

    public NetworkVariable<int> Coins = new NetworkVariable<int>(150,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> Lives = new NetworkVariable<int>(10,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> Wave = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> EnemiesAlive = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> WaveActive = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> Victory = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> GameOver = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private void Awake()
    {
        Instance = this;
    }

    public override void OnDestroy()
    {
        if (Instance == this) Instance = null;
        base.OnDestroy();
    }

    [ServerRpc(RequireOwnership = false)]
    public void StartWaveServerRpc()
    {
        if (GameOver.Value || Victory.Value || WaveActive.Value) return;
        Wave.Value++;
        WaveActive.Value = true;
    }

    [ServerRpc(RequireOwnership = false)]
    public void BuyTowerServerRpc(Vector3 position)
    {
        if (Coins.Value < 50) return;
        Coins.Value -= 50;
        BroadcastToastClientRpc("Player built a turret");
    }

    [ServerRpc(RequireOwnership = false)]
    public void EnemyKilledServerRpc(int reward)
    {
        reward = Mathf.Clamp(reward, 0, 100);
        Coins.Value += reward;
    }

    [ServerRpc(RequireOwnership = false)]
    public void EnemyEscapedServerRpc()
    {
        if (Lives.Value <= 0) return;
        Lives.Value--;
        if (Lives.Value <= 0) GameOver.Value = true;
    }

    [ServerRpc(RequireOwnership = false)]
    public void CompleteWaveServerRpc()
    {
        if (!WaveActive.Value) return;
        WaveActive.Value = false;
        Coins.Value += 25;
        if (Wave.Value >= 7) Victory.Value = true;
    }

    [ServerRpc(RequireOwnership = false)]
    public void SetEnemiesAliveServerRpc(int count)
    {
        EnemiesAlive.Value = Mathf.Max(0, count);
    }

    [ClientRpc]
    private void BroadcastToastClientRpc(string message)
    {
        Debug.Log(message);
    }
}
