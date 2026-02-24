using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class SonarPingTrigger : MonoBehaviour
{
    private void Awake()
    {
        SphereCollider c = GetComponent<SphereCollider>();
        if (c != null)
            c.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy")) return;

        var enemy = other.GetComponent<PSG1_EnemyAI>();
        if (enemy != null)
            enemy.Reveal();
    }
}
