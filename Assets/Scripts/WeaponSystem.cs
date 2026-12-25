using UnityEngine;
using UnityEngine.UI;

public class WeaponSystem : MonoBehaviour
{
    public enum FireMode { Casual, Bouncy }
    public FireMode currentMode = FireMode.Casual;

    [Header("Keys (different for each player)")]
    public KeyCode shootKey = KeyCode.F;
    public KeyCode switchBulletKey = KeyCode.Q;

    [Header("Bullet Prefabs")]
    public GameObject casualPrefab;
    public GameObject bouncyPrefab;

    [Header("Settings")]
    public Transform firePoint;
    public float bulletSpeed = 20f;
    public float fireCooldown = 0.3f;
    private float nextTimeToFire = 0f;

    [Header("Bouncy Bullet Limit")]
    public int bouncyMaxShots = 10;
    public float bouncyReloadTime = 5f;
    public Text bouncyStatusText;

    [Header("Sound")]
    public AudioClip casualShotSound;
    public AudioClip bouncyShotSound;      // optional, uses the casual sound if empty
    [Range(0f, 1f)] public float shotVolume = 0.7f;
    private AudioSource audioSource;

    private int bouncyShotsFired = 0;
    private float bouncyLockedUntil = 0f;

    bool BouncyLocked { get { return Time.time < bouncyLockedUntil; } }

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;   // 2D sound
        audioSource.mute = false;
        audioSource.volume = 1f;
    }

    void Update()
    {
        if (PauseMenu.IsPaused) return;

        if (Input.GetKeyDown(switchBulletKey))
        {
            currentMode = (currentMode == FireMode.Casual) ? FireMode.Bouncy : FireMode.Casual;
        }

        if (bouncyShotsFired >= bouncyMaxShots && !BouncyLocked)
        {
            bouncyShotsFired = 0;
        }

        if (Input.GetKeyDown(shootKey) && Time.time >= nextTimeToFire)
        {
            if (currentMode == FireMode.Casual)
            {
                nextTimeToFire = Time.time + fireCooldown;
                Shoot(casualPrefab);
            }
            else if (!BouncyLocked)
            {
                nextTimeToFire = Time.time + fireCooldown;
                Shoot(bouncyPrefab);

                bouncyShotsFired++;
                if (bouncyShotsFired >= bouncyMaxShots)
                {
                    bouncyLockedUntil = Time.time + bouncyReloadTime;
                }
            }
        }

        UpdateStatusText();
    }

    void UpdateStatusText()
    {
        if (bouncyStatusText == null) return;

        string modeName = (currentMode == FireMode.Bouncy) ? "[Bouncy]" : "[Normal]";

        if (BouncyLocked)
        {
            float remaining = bouncyLockedUntil - Time.time;
            bouncyStatusText.text = modeName + " Reload " + remaining.ToString("0.0") + "s";
        }
        else
        {
            int left = bouncyMaxShots - bouncyShotsFired;
            bouncyStatusText.text = modeName + " Ammo " + left + "/" + bouncyMaxShots;
        }
    }

    void PlayShotSound(GameObject bulletType)
    {
        AudioClip clip = (bulletType == bouncyPrefab && bouncyShotSound != null) ? bouncyShotSound : casualShotSound;

        if (clip == null)
        {
            Debug.LogWarning(gameObject.name + ": no shot sound assigned in the WeaponSystem Inspector!", this);
            return;
        }
        audioSource.PlayOneShot(clip, shotVolume);
    }

    void Shoot(GameObject bulletType)
    {
        PlayShotSound(bulletType);

        GameObject bullet = Instantiate(bulletType, firePoint.position, firePoint.rotation);

        Player1 owner = GetComponentInParent<Player1>();

        Bullet normalBullet = bullet.GetComponent<Bullet>();
        if (normalBullet != null && owner != null) normalBullet.shooter = owner.gameObject;

        ReturnBullet bouncyBullet = bullet.GetComponent<ReturnBullet>();
        if (bouncyBullet != null && owner != null) bouncyBullet.shooter = owner.gameObject;

        Collider bulletCollider = bullet.GetComponent<Collider>();
        if (bulletCollider != null && owner != null)
        {
            foreach (Collider c in owner.GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(bulletCollider, c);
            }
        }

        Rigidbody rb = bullet.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.mass = 0.01f;
            rb.useGravity = false;
            rb.velocity = firePoint.forward * bulletSpeed;
        }
    }
}