# Tiny Tower Defense (Unity)

A small 3D tower-defense prototype built entirely from Unity primitives.

## Completed multiplayer foundation

- Unity Lobby + Relay internet rooms for iOS and Android
- Up to four players
- Shareable Relay join codes
- Lobby browser, room refresh, and leave/disconnect controls
- Lobby heartbeat and automatic lobby cleanup through explicit leave/disconnect
- Mobile touch controls and screen-sleep prevention
- Shared network variables for coins, lives, waves, enemies, victory, and game-over
- Host-authoritative wave and purchase RPC design
- Android and iOS build targets

## Lobby and Relay setup

1. Open the project in Unity 2022.3 LTS or newer.
2. Enable **Authentication**, **Lobby**, and **Relay** in Unity Dashboard.
3. Link the project and enter the project ID in **Project Settings > Services**.
4. Import the packages in `Packages/manifest.json` through Unity Package Manager.
5. On the host device, create a room and share the displayed Relay code.
6. On other devices, enter the code or refresh the lobby browser and join a room.

Lobby browse, join-code, relay connect, and disconnect buttons are part of the multiplayer UI. Public Lobby API polling requires cloud configuration and may be subject to Unity service quotas.

## Multiplayer state

`NetworkedGameState` is a host-authoritative `NetworkBehaviour` with synchronized `NetworkVariable` values. It exposes ServerRpcs for wave start, purchases, enemy rewards, enemies escaping, and wave completion.

The existing runtime prototype remains usable for local play. Network synchronization must be activated in an actual scene by adding `NetworkManager`, `NetworkObject`, and `NetworkedGameState` to a persisted root object.

## Mobile builds

- Android: unique Application Identifier, ARM64, Internet permission, and `Scripting Backend = IL2CPP`.
- iOS: unique Bundle Identifier, Device Family = iPhone+ iPad, and supported orientation portrait/landscape.
- iOS App Transport Security must allow HTTPS cloud endpoints; Unity services use HTTPS.
- Test with one host and up to three clients over separate networks.

## Tower-defense setup

1. Press Play in Unity.
2. Press **Start Wave**.
3. Click or tap a blue-green pad to buy a 50-coin turret.
4. Tap a turret to upgrade or sell it.
5. Defend through seven waves.
