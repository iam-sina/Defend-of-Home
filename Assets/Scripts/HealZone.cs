using System.Collections.Generic;
using UnityEngine;

public class HealZone : MonoBehaviour
{
    public float healAmount = 5f;     // health given each tick
    public float healInterval = 1f;    // seconds between ticks

    private Dictionary<PlayerHealth, float> nextHealTime = new Dictionary<PlayerHealth, float>();

    void OnTriggerStay(Collider other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;   // bullets etc. are ignored

        float next;
        if (!nextHealTime.TryGetValue(health, out next)) next = 0f;

        if (Time.time >= next)
        {
            health.Heal(healAmount);
            nextHealTime[health] = Time.time + healInterval;
        }
    }
}