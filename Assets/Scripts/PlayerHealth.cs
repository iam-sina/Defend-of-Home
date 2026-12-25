using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float currentHealth;
    public Image healthBarImage;

    [Header("Death and Respawn")]
    public Transform spawnPoint;
    public float deathAnimTime = 2f;        // how long the body stays visible after dying
    public float respawnTime = 3f;          // total time until respawn (keep >= deathAnimTime)
    public bool hideBodyAfterAnimation = true;

    private bool isDead = false;
    private Vector3 startPosition;
    private Rigidbody rb;
    private Animator anim;
    private Collider[] colliders;
    private Renderer[] renderers;
    private Player1 movement;
    private WeaponSystem weapon;

    void Start()
    {
        currentHealth = maxHealth;
        startPosition = transform.position;

        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
        colliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        movement = GetComponent<Player1>();
        weapon = GetComponentInChildren<WeaponSystem>();

        UpdateHealthUI();
    }

    public void TakeDamage(float damageAmount, GameObject attacker = null)
    {
        if (isDead) return;
        if (GameManager.Instance != null && GameManager.Instance.gameOver) return;

        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        UpdateHealthUI();

        if (attacker != null && GameManager.Instance != null)
            GameManager.Instance.PlayerHit(attacker);

        if (currentHealth <= 0) Die(attacker);
    }

    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        UpdateHealthUI();
    }

    void UpdateHealthUI()
    {
        if (healthBarImage != null)
        {
            healthBarImage.fillAmount = currentHealth / maxHealth;
            healthBarImage.color = Color.Lerp(Color.red, Color.green, currentHealth / maxHealth);
        }
    }

    void Die(GameObject attacker)
    {
        isDead = true;
        Debug.Log(gameObject.name + " has died");

        if (GameManager.Instance != null)
            GameManager.Instance.PlayerKilled(attacker, gameObject);

        // Stop controls and shooting, but keep the body visible so the animation can play
        if (movement != null) movement.enabled = false;
        if (weapon != null) weapon.enabled = false;
        if (rb != null) rb.velocity = new Vector3(0f, rb.velocity.y, 0f);

        if (anim != null) anim.SetTrigger("DeathTrigger");

        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(deathAnimTime);

        if (hideBodyAfterAnimation)
        {
            foreach (Renderer r in renderers) r.enabled = false;
            foreach (Collider c in colliders) c.enabled = false;
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, respawnTime - deathAnimTime));

        Respawn();
    }

    void Respawn()
    {
        transform.position = (spawnPoint != null) ? spawnPoint.position : startPosition;

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.velocity = Vector3.zero;
        }
        foreach (Renderer r in renderers) r.enabled = true;
        foreach (Collider c in colliders) c.enabled = true;

        // Reset the animator so the soldier goes back to idle instead of staying in the death pose
        if (anim != null) anim.Rebind();

        currentHealth = maxHealth;
        UpdateHealthUI();

        if (movement != null) movement.enabled = true;
        if (weapon != null) weapon.enabled = true;

        isDead = false;
    }
}