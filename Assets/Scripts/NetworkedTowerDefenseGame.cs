using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// Host-authoritative multiplayer match. Create this component with a NetworkObject.
public class NetworkedTowerDefenseGame : NetworkBehaviour
{
    private readonly List<NetworkedEnemy> enemies = new List<NetworkedEnemy>();
    private readonly List<NetworkedTower> towers = new List<NetworkedTower>();

    private float spawnTimer;
    private int spawned;
    private int enemyCount;
    private bool matchStarted;

    public NetworkVariable<int> coins = new NetworkVariable<int>(150,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> lives = new NetworkVariable<int>(10,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> wave = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> started = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> gameOver = new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        BuildBoard();
    }

    private void Update()
    {
        if (!IsServer || !matchStarted || gameOver.Value) return;

        spawnTimer -= Time.deltaTime;
        if (spawned < enemyCount && spawnTimer <= 0f)
        {
            SpawnEnemy();
            spawned++;
            spawnTimer = Mathf.Max(0.35f, 0.9f - wave.Value * 0.06f);
        }

        for (int i = enemies.Count - 1; i >= 0; i--)
            if (enemies[i] == null) enemies.RemoveAt(i);

        if (spawned >= enemyCount && enemies.Count == 0)
        {
            matchStarted = false;
            started.Value = false;
            coins.Value += 25;
            if (wave.Value >= 7) gameOver.Value = true;
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void StartMatchServerRpc()
    {
        if (gameOver.Value || matchStarted) return;
        wave.Value++;
        enemyCount = 5 + wave.Value * 3;
        spawned = 0;
        spawnTimer = 0.2f;
        matchStarted = true;
        started.Value = true;
    }

    [ServerRpc(RequireOwnership = false)]
    public void BuyTowerServerRpc(Vector3 position)
    {
        if (coins.Value < 50) return;
        coins.Value -= 50;

        var go = new GameObject("Network Tower");
        go.transform.position = position;
        go.AddComponent<NetworkObject>();
        var tower = go.AddComponent<NetworkedTower>();
        go.GetComponent<NetworkObject>().Spawn();
        towers.Add(tower);
    }

    [ServerRpc(RequireOwnership = false)]
    public void SellTowerServerRpc(ulong towerId)
    {
        foreach (NetworkedTower tower in towers)
        {
            if (tower.NetworkObjectId != towerId) continue;
            coins.Value += 25 * tower.Level.Value;
            tower.NetworkObject.Despawn(true);
            towers.Remove(tower);
            return;
        }
    }

    private void SpawnEnemy()
    {
        var go = new GameObject("Network Enemy");
        go.transform.position = new Vector3(-9f, 0.45f, 0f);
        go.AddComponent<NetworkObject>();
        var enemy = go.AddComponent<NetworkedEnemy>();
        enemy.Initialize(wave.Value);
        go.GetComponent<NetworkObject>().Spawn();
        enemies.Add(enemy);
        enemy.Escaped += () =>
        {
            lives.Value--;
            if (lives.Value <= 0) gameOver.Value = true;
        };
        enemy.Killed += reward => coins.Value += reward;
    }

    private void BuildBoard()
    {
        CreatePrimitive("Grass", Vector3.zero, new Vector3(20f, 0.5f, 11f), new Color(0.22f, 0.43f, 0.28f));
        CreatePrimitive("Lane", Vector3.zero, new Vector3(20f, 0.15f, 1.5f), new Color(0.58f, 0.48f, 0.30f));
        for (int x = -6; x <= 6; x += 3)
        {
            CreatePrimitive("Build pad", new Vector3(x, 0.05f, -2.5f), new Vector3(1.5f, 0.2f, 1.5f), new Color(0.36f, 0.53f, 0.58f));
            CreatePrimitive("Build pad", new Vector3(x, 0.05f, 2.5f), new Vector3(1.5f, 0.2f, 1.5f), new Color(0.36f, 0.53f, 0.58f));
        }
        CameraSetup();
    }

    private void CreatePrimitive(string name, Vector3 position, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
    }

    private void CameraSetup()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            camera = go.AddComponent<Camera>();
        }
        camera.orthographic = true;
        camera.orthographicSize = 8.5f;
        camera.transform.position = new Vector3(0f, 15f, -10f);
        camera.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
        camera.backgroundColor = new Color(0.10f, 0.14f, 0.18f);
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(12, 12, 280, 72), "MATCH");
        GUI.Label(new Rect(25, 38, 250, 22), "Coins: " + coins.Value + "  Lives: " + lives.Value);
        GUI.Label(new Rect(25, 60, 250, 22), "Wave: " + wave.Value + "  / 7");

        if (IsServer && !started.Value && !gameOver.Value)
        {
            if (GUI.Button(new Rect(12, 92, 280, 40), "Host: Start Wave")) StartMatchServerRpc();
        }

        if (gameOver.Value)
            GUI.Box(new Rect(Screen.width / 2 - 150, 30, 300, 65), "MATCH OVER");
    }
}
