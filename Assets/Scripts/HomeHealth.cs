using UnityEngine;
using UnityEngine.UI;

public class HomeHealth : MonoBehaviour
{
    [Tooltip("The player who DEFENDS this home")]
    public GameObject owner;

    public float maxHealth = 200f;
    public float currentHealth;
    public Image healthBarImage;

    private bool isDestroyed = false;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    public void TakeDamage(float damageAmount, GameObject attacker = null)
    {
        if (isDestroyed) return;

        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        UpdateHealthUI();

        if (attacker != null && GameManager.Instance != null)
            GameManager.Instance.HomeHit(attacker);

        if (currentHealth <= 0) DestroyHome();
    }

    void UpdateHealthUI()
    {
        if (healthBarImage != null)
        {
            healthBarImage.fillAmount = currentHealth / maxHealth;
            healthBarImage.color = Color.Lerp(Color.red, Color.green, currentHealth / maxHealth);
        }
    }

    void DestroyHome()
    {
        isDestroyed = true;

        if (GameManager.Instance != null)
            GameManager.Instance.HomeDestroyed(owner);

        gameObject.SetActive(false);
    }
}