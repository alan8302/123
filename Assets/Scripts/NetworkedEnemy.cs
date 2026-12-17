using System;
using Unity.Netcode;
using UnityEngine;

public class NetworkedEnemy : NetworkBehaviour
{
    public event Action Escaped;
    public event Action<int> Killed;

    public NetworkVariable<int> Health = new NetworkVariable<int>(4,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<Vector3> Position = new NetworkVariable<Vector3>(Vector3.zero,
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private float speed = 1.2f;
    private int reward = 10;

    public void Initialize(int currentWave)
    {
        int health = 4 + currentWave;
        Health.Value = health;
        speed = 1.15f + currentWave * 0.1f;
    }

    public override void OnNetworkSpawn()
    {
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Enemy";
        body.transform.SetParent(transform, false);
        body.transform.localScale = Vector3.one * 0.65f;
        body.GetComponent<Renderer>().material.color = new Color(0.85f, 0.28f, 0.22f);
        Position.OnValueChanged += (_, value) => transform.position = value;
    }

    private void Update()
    {
        if (!IsServer) { transform.position = Position.Value; return; }

        Vector3 next = transform.position + Vector3.right * speed * Time.deltaTime;
        transform.position = next;
        Position.Value = next;

        if (transform.position.x >= 9f)
        {
            Escaped?.Invoke();
            NetworkObject.Despawn(true);
        }
    }

    public void ApplyDamage(int damage)
    {
        if (!IsServer) return;
        Health.Value -= damage;
        if (Health.Value <= 0)
        {
            Killed?.Invoke(reward);
            NetworkObject.Despawn(true);
        }
    }
}
