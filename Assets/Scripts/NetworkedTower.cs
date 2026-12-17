using Unity.Netcode;
using UnityEngine;

public class NetworkedTower : NetworkBehaviour
{
    public NetworkVariable<int> Level = new NetworkVariable<int>(1,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Tower";
        body.transform.SetParent(transform, false);
        body.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);
        body.transform.localPosition = Vector3.up * 0.45f;
        body.GetComponent<Renderer>().material.color = new Color(0.2f, 0.75f, 0.92f);
    }

    [ServerRpc(RequireOwnership = false)]
    public void UpgradeServerRpc()
    {
        if (Level.Value >= 3) return;
        Level.Value++;
    }
}
