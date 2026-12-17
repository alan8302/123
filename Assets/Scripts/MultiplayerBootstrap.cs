using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

/// Lobby/Relay bootstrap for a four-player internet tower-defense match.
public class MultiplayerBootstrap : MonoBehaviour
{
    public const int MaxPlayers = 4;

    private string joinCode = "";
    private string status = "Signing in...";
    private bool busy;
    private bool initialized;
    private bool ready;
    private Lobby currentLobby;
    private List<Lobby> lobbyResults = new List<Lobby>();
    private float heartbeatTimer;
    private float lobbyRefreshTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateBootstrap()
    {
        if (FindObjectOfType<MultiplayerBootstrap>() != null) return;
        var go = new GameObject("Multiplayer Bootstrap");
        go.AddComponent<MultiplayerBootstrap>();
        go.AddComponent<MobileControls>();
        DontDestroyOnLoad(go);
    }

    private async void Awake()
    {
        EnsureNetworkManager();
        try
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            initialized = true;
            status = "Ready — create or join a room";
        }
        catch (System.Exception error)
        {
            status = "Sign-in failed: " + error.Message;
        }
    }

    private void Update()
    {
        if (currentLobby == null || NetworkManager.Singleton == null) return;

        heartbeatTimer -= Time.deltaTime;
        if (heartbeatTimer <= 0f)
        {
            heartbeatTimer = 12f;
            SendHeartbeat();
        }

        if (NetworkManager.Singleton.IsConnectedClient)
        {
            lobbyRefreshTimer -= Time.deltaTime;
            if (lobbyRefreshTimer <= 0f)
            {
                lobbyRefreshTimer = 10f;
                RefreshLobbies();
            }
        }
    }

    private void EnsureNetworkManager()
    {
        if (NetworkManager.Singleton != null) return;
        var go = new GameObject("Network Manager");
        go.AddComponent<NetworkManager>();
        go.AddComponent<UnityTransport>();
        DontDestroyOnLoad(go);
    }

    private async void SendHeartbeat()
    {
        if (currentLobby == null) return;
        try { await LobbyService.Instance.SendHeartbeatPingAsync(currentLobby.Id); }
        catch { /* A disconnected lobby will be cleaned up by Unity Lobby TTL. */ }
    }

    private async void CreateRoom()
    {
        if (busy || !initialized) return;
        busy = true;
        status = "Creating room...";
        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            var lobbyData = new Dictionary<string, DataObject>
            {
                { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Member, code) },
                { "Game", new DataObject(DataObject.VisibilityOptions.Public, "TowerDefense") }
            };
            currentLobby = await LobbyService.Instance.CreateLobbyAsync(
                "Tower Defense " + Random.Range(100, 999),
                MaxPlayers,
                new CreateLobbyOptions { IsPrivate = false, Data = lobbyData });

            ConfigureHostTransport(allocation);
            if (!NetworkManager.Singleton.StartHost()) throw new System.Exception("Host could not start.");
            joinCode = code;
            ready = false;
            status = "Room ready — code: " + code;
            heartbeatTimer = 12f;
        }
        catch (System.Exception error) { status = "Could not create room: " + error.Message; }
        finally { busy = false; }
    }

    private async void JoinRoom()
    {
        if (busy || !initialized) return;
        string code = joinCode.Trim().ToUpperInvariant();
        if (code.Length < 4) { status = "Enter a Relay join code"; return; }

        busy = true;
        status = "Joining room...";
        try
        {
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));
            if (!NetworkManager.Singleton.StartClient()) throw new System.Exception("Client could not start.");
            ready = false;
            status = "Connected to room " + code;
        }
        catch (System.Exception error) { status = "Could not join room: " + error.Message; }
        finally { busy = false; }
    }

    private async void JoinLobby(Lobby lobby)
    {
        if (busy || lobby == null) return;
        if (!lobby.Data.TryGetValue("RelayJoinCode", out DataObject relayData))
        {
            status = "Lobby is missing its Relay code";
            return;
        }

        joinCode = relayData.Value;
        try
        {
            busy = true;
            currentLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id);
            JoinRoom();
        }
        catch (System.Exception error) { status = "Could not join lobby: " + error.Message; busy = false; }
    }

    public async void RefreshLobbies()
    {
        if (!initialized || busy) return;
        try
        {
            var query = new QueryLobbiesOptions
            {
                Count = 20,
                Filters = new List<QueryFilter>
                {
                    new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                }
            };
            QueryResponse response = await LobbyService.Instance.QueryLobbiesAsync(query);
            lobbyResults = new List<Lobby>(response.Results);
        }
        catch (System.Exception error) { status = "Lobby refresh failed: " + error.Message; }
    }

    private async void SetReady(bool value)
    {
        ready = value;
        if (currentLobby == null) return;
        try
        {
            var updates = new UpdatePlayerOptions
            {
                Data = new Dictionary<string, PlayerDataObject>
                {
                    { "Ready", new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, ready ? "true" : "false") }
                }
            };
            currentLobby = await LobbyService.Instance.UpdatePlayerAsync(currentLobby.Id,
                AuthenticationService.Instance.PlayerId, updates);
        }
        catch (System.Exception error) { status = "Ready update failed: " + error.Message; }
    }

    private async void Disconnect()
    {
        if (NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown();
        if (currentLobby != null)
        {
            try
            {
                await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationService.Instance.PlayerId);
            }
            catch { /* Lobby TTL handles unreachable clients. */ }
        }
        currentLobby = null;
        lobbyResults.Clear();
        ready = false;
        status = "Disconnected";
    }

    private static void ConfigureHostTransport(Allocation allocation)
    {
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));
    }

    private void OnGUI()
    {
        bool connected = NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient;
        float width = Application.isMobilePlatform ? Mathf.Min(Screen.width - 24f, 360f) : 280f;
        float left = Application.isMobilePlatform ? 12f : 12f;

        if (connected)
        {
            GUI.Box(new Rect(left, 280f, width, 150f), "ONLINE MULTIPLAYER");
            int playerCount = NetworkManager.Singleton.ConnectedClients.Count;
            GUI.Label(new Rect(left + 13f, 306f, width - 26f, 24f), "Players: " + playerCount + " / " + MaxPlayers);
            GUI.Label(new Rect(left + 13f, 330f, width - 26f, 24f), "Relay code: " + joinCode);
            if (GUI.Button(new Rect(left + 13f, 358f, width - 26f, 34f), ready ? "Ready: ON" : "Ready: OFF")) SetReady(!ready);
            if (GUI.Button(new Rect(left + 13f, 398f, width - 26f, 24f), "Disconnect")) Disconnect();
            return;
        }

        GUI.Box(new Rect(left, 280f, width, 190f), "ONLINE MULTIPLAYER");
        GUI.Label(new Rect(left + 13f, 306f, width - 26f, 38f), status);
        joinCode = GUI.TextField(new Rect(left + 13f, 345f, width * 0.55f, 28f), joinCode, 16);

        GUI.enabled = !busy && initialized;
        if (GUI.Button(new Rect(left + width * 0.58f, 345f, width * 0.38f, 28f), "Join code")) JoinRoom();
        if (GUI.Button(new Rect(left + 13f, 378f, width - 26f, 34f), "Create 4-player room")) CreateRoom();
        if (GUI.Button(new Rect(left + 13f, 418f, width - 26f, 28f), "Refresh public rooms")) RefreshLobbies();
        GUI.enabled = true;

        float listTop = 476f;
        for (int i = 0; i < Mathf.Min(lobbyResults.Count, 4); i++)
        {
            Lobby lobby = lobbyResults[i];
            Rect rect = new Rect(left + 13f, listTop + i * 34f, width - 26f, 28f);
            if (GUI.Button(rect, lobby.Name + " (" + lobby.Players.Count + "/" + lobby.MaxPlayers + ")")) JoinLobby(lobby);
        }
    }
}
