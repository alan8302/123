# Tiny Tower Defense (Unity)

A small 3D tower-defense prototype built entirely from Unity primitives.

## Online multiplayer

The project now includes a Unity Lobby + Relay multiplayer bootstrap for iOS and Android.

- Supports up to four players
- Uses Unity Netcode for GameObjects
- Creates cloud rooms with shareable Relay join codes
- Uses anonymous Unity Authentication

### Unity setup

1. Open Unity 2022.3 LTS or newer.
2. In **Unity Dashboard**, link this project and enable **Authentication**, **Lobby**, and **Relay**.
3. Open or create a scene, then press Play.
4. On the host device, press **Create 4-player room** and copy the join code.
5. On other iOS or Android devices, enter the code and press **Join**.

The multiplayer bootstrap creates a `NetworkManager` and configures `UnityTransport` with Relay automatically. It requires a valid Unity project ID and cloud service configuration before public release.

## Tower-defense setup

1. Press Play in Unity.
2. Press **Start Wave**.
3. Click blue-green pads to buy a 50-coin turret.
4. Click a turret to upgrade or sell it.
5. Defend the base through seven waves.

## Mobile build notes

- Set **Platform > Android** or **iOS** in Build Settings.
- For Android, set a unique Application Identifier and 64-bit architecture.
- For iOS, set a Bundle Identifier and configure Sign in with Apple only if account linking is added later.
- Test with one host and up to three additional clients before release.
