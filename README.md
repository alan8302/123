# Tiny Tower Defense (Unity)

A multiplayer tower-defense foundation for Unity, iOS, and Android.

## Mid-match joining

The project now includes `MidGameJoinSupport` for joining an in-progress match:

- Accepts connections after a wave has started
- Stops approval once the room reaches four players
- Uses `NetworkVariable` and spawned `NetworkObject` synchronization for existing state
- Delivers current coins, lives, wave, and match status to a newly approved client
- Keeps Lobby and Relay room discovery available while a match is active

To enable it:

1. Add `MidGameJoinSupport` and `NetworkedTowerDefenseGame` to the starting scene.
2. Attach both components to a `NetworkObject` or persist their support object between host/client starts.
3. Call `LateJoinNetworking.AllowLateJoin(NetworkManager.Singleton)` before opening Relay hosting.
4. Do not disconnect the host; NGO currently has no host-migration implementation.
5. Build iOS/Android and test joining with a second device after wave 2 or 3.

## Multiplayer

- Lobby and Relay room creation and join-by-code
- Public lobby discovery while matches are running
- Ready state and heartbeats
- Maximum of four players
- Host-authoritative waves, enemies, towers, and shared economy
- Mobile touch support and pinch camera zoom

## Build configuration

Open **Tower Defense > Configure Android and iOS** to set Android ARM64/IL2CPP and iOS iPhone/iPad targets. Replace the default Bundle/Application Identifier before publishing.

A newly joining client must receive spawned NetworkObjects and NetworkVariables. Non-networked local-only game objects will not become multiplayer automatically.
