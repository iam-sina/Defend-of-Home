using UnityEngine;

public class ReturnBullet : MonoBehaviour
{
    public int maxBounces = 4;
    public float damage = 10f;
    public float lifetime = 6f;      // bouncy bullets live a bit longer
    [HideInInspector] public GameObject shooter;
    private int currentBounces = 0;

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
            Destroy(gameObject);
            return;
        }

        HomeHealth home = collision.gameObject.GetComponentInParent<HomeHealth>();
        if (home != null)
        {
            if (home.owner != shooter) home.TakeDamage(damage, shooter);
            Destroy(gameObject);
            return;
        }

        currentBounces++;
        if (currentBounces >= maxBounces)
        {
            Destroy(gameObject);
        }
    }
}