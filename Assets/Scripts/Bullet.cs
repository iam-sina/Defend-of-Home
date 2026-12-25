using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float damage = 10f;
    public float lifetime = 3f;      // seconds before the bullet disappears by itself
    [HideInInspector] public GameObject shooter;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        PlayerHealth playerHealth = collision.gameObject.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage, shooter);
        }

        HomeHealth home = collision.gameObject.GetComponentInParent<HomeHealth>();
        if (home != null && home.owner != shooter)
        {
            home.TakeDamage(damage, shooter);
        }

        Destroy(gameObject);
    }
}