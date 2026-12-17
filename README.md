# Tiny Tower Defense (Unity)

A small 3D tower-defense prototype built for iOS, Android, and Unity Play Mode.

## Online multiplayer

- Unity Lobby + Relay over iOS/Android internet connections
- Public lobby discovery and join-by-code fallback
- Ready state stored in Lobby player data
- Heartbeats every 12 seconds and lobby refresh every 10 seconds
- Maximum of four connected clients
- Disconnect and explicit lobby removal
- Shared `NetworkVariable` state for coins, lives, waves, and victory
- Mobile touch focus and screen-sleep prevention

## Lobby setup

1. Open Unity 2022.3 LTS or newer and import packages in `Packages/manifest.json`.
2. Link the project in Unity Dashboard and enable Authentication, Lobby, and Relay.
3. Enter the project ID in **Project Settings > Services**.
4. Add `MultiplayerBootstrap`, `MobileControls`, and `NetworkedGameState` to the starting scene.
5. Add a `NetworkObject` to the same root object as `NetworkedGameState`.
6. Press Play or build to Android/iOS, create a room, share the Relay code, or join a public lobby.

Every player can mark Ready, and lobby host clients can disconnect through the online panel. Lobby refreshes do not automatically move Relay hosts or enemies; the scene must start the shared gameplay after room readiness.

## Authoritative network state

`NetworkedGameState` provides Server RPCs for wave start, turret purchase, enemy kills, escapes, and wave completion. Runtime gameplay objects should call these RPCs and run spawning/movement only on `IsServer`.

This remains an integration foundation rather than a drop-in replacement for the existing local-only gameplay loop.

## Mobile builds

- Android: Application Identifier, ARM64, Internet permission, IL2CPP
- iOS: Bundle Identifier, portrait/landscape orientation, HTTPS Unity service endpoints
- Test with a host and up to three separate devices
- Keep devices awake while testing Relay rooms

## Tower-defense setup

1. Press Play and start a room.
2. Use the lobby Refresh button or enter a Relay code.
3. Mark Ready.
4. Start a wave as the host.
5. Tap blue-green pads to buy turrets and tap existing turrets to upgrade or sell.
