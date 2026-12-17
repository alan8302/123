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

/// <summary>
/// Unity Lobby + Relay bootstrap for a four-player internet match.
/// Add a NetworkManager component to a scene or let this script create one at runtime.
/// </summary>
public class MultiplayerBootstrap : MonoBehaviour
{
    private const int MaxPlayers = 4;

    private string joinCode = "";
    private string status = "Sign in to create or join a game";
    private bool busy;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateBootstrap()
    {
        if (FindObjectOfType<MultiplayerBootstrap>() != null) return;
        var go = new GameObject("Multiplayer Bootstrap");
        go.AddComponent<MultiplayerBootstrap>();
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
            status = "Ready — create or join a 4-player room";
        }
        catch (System.Exception error)
        {
            status = "Cloud sign-in failed: " + error.Message;
        }
    }

    private void EnsureNetworkManager()
    {
        if (NetworkManager.Singleton != null) return;

        var go = new GameObject("Network Manager");
        var manager = go.AddComponent<NetworkManager>();
        go.AddComponent<UnityTransport>();
        DontDestroyOnLoad(go);
    }

    private async void CreateRoom()
    {
        if (busy || !initialized) return;
        busy = true;
        status = "Creating Relay allocation...";

        try
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            var data = new Dictionary<string, DataObject>
            {
                { "RelayJoinCode", new DataObject(DataObject.VisibilityOptions.Member, code) }
            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(
                "Tower Defense " + Random.Range(100, 999),
                MaxPlayers,
                new CreateLobbyOptions
                {
                    IsPrivate = false,
                    Data = data
                });

            ConfigureHostTransport(allocation);
            NetworkManager.Singleton.StartHost();

            joinCode = code;
            status = "Room ready — share code: " + code;
        }
        catch (System.Exception error)
        {
            status = "Could not create room: " + error.Message;
        }
        finally
        {
            busy = false;
        }
    }

    private async void JoinRoom()
    {
        if (busy || !initialized) return;
        string code = joinCode.Trim().ToUpperInvariant();
        if (code.Length < 4)
        {
            status = "Enter a Relay join code";
            return;
        }

        busy = true;
        status = "Joining room...";

        try
        {
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));

            if (!NetworkManager.Singleton.StartClient())
                throw new System.Exception("The Netcode client could not start.");

            status = "Connected to room " + code;
        }
        catch (System.Exception error)
        {
            status = "Could not join room: " + error.Message;
        }
        finally
        {
            busy = false;
        }
    }

    private static void ConfigureHostTransport(Allocation allocation)
    {
        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));
    }

    private void OnGUI()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient)
        {
            GUI.Box(new Rect(12, 280, 280, 38), "Online: " + NetworkManager.Singleton.ConnectedClients.Count + " / " + MaxPlayers);
            if (GUI.Button(new Rect(12, 324, 280, 42), "Disconnect"))
            {
                NetworkManager.Singleton.Shutdown();
                status = "Disconnected";
            }
            return;
        }

        GUI.Box(new Rect(12, 280, 280, 128), "ONLINE MULTIPLAYER");
        GUI.Label(new Rect(25, 306, 254, 34), status);

        GUI.SetNextControlName("JoinCode");
        joinCode = GUI.TextField(new Rect(25, 345, 145, 28), joinCode, 16);

        GUI.enabled = !busy && initialized;
        if (GUI.Button(new Rect(177, 345, 102, 28), "Join")) JoinRoom();
        if (GUI.Button(new Rect(25, 378, 254, 22), "Create 4-player room")) CreateRoom();
        GUI.enabled = true;
    }
}
