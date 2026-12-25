using UnityEngine;

public class Arena : MonoBehaviour
{
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Bullet"))
        {
            Destroy(other.gameObject);
            return;
        }

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health != null)
        {
            Debug.Log(other.name + " left the Arena!");
            health.TakeDamage(9999f);   // kills the player, so they respawn at their spawn point
        }
    }
}