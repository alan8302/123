# Tiny Tower Defense (Unity)

A multiplayer tower-defense foundation for Unity, iOS, and Android.

## Multiplayer

- Lobby and Relay room creation and join-by-code
- Public lobby discovery
- Ready state and heartbeats
- Four-player limit
- Host-authoritative wave, enemy, tower, and shared economy architecture
- Mobile touch support and pinch camera zoom

## Build configuration

In Unity, open **Tower Defense > Configure Android and iOS**. This sets:

- Android ARM64 and IL2CPP
- Android minimum API 23
- iOS iPhone/iPad target and iOS 13 minimum
- A default application/bundle identifier

Replace the identifier before publishing and add the project to Unity Dashboard before cloud multiplayer testing.

## Scene integration

1. Open Unity 2022.3 LTS or newer.
2. Create or open a scene.
3. Add `NetworkManager`, `UnityTransport`, and `NetworkedTowerDefenseGame` to a scene object.
4. Add `NetworkObject` to the same `NetworkedTowerDefenseGame` root and spawn it after starting host/client.
5. Enable Authentication, Lobby, and Relay in Unity Dashboard.
6. Open the multiplayer room panel, create or join a room, then start waves.

Runtime Enemy and Tower objects are server-spawned NetworkObjects. Actual client gameplay Prefabs, lobby readiness-gated host start, and relay lobby player tracking should be integrated before release.
