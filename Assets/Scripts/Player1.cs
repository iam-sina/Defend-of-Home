using UnityEngine;

public class Player1 : MonoBehaviour
{
    [Header("Controls (different for each player)")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode jumpKey = KeyCode.W;
    public KeyCode aimSwitchKey = KeyCode.E;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float jumpHeight = 5f;
    [SerializeField] private float secondjumpHeight = 5f;
    [SerializeField] private Transform groundCheck;
    public LayerMask groundMask;

    [Header("Aiming")]
    public Transform enemyTarget;       // the other player
    public Transform enemyHomeTarget;   // the other player's home
    public Transform gunTransform;      // your gun object
    public float aimHeightOffset = 1f;  // aim at the chest instead of the feet

    private Rigidbody rb;
    private Animator anim;
    private float moveInput = 0;
    private float groundDistance = 0.1f;
    private bool isGrounded;
    private int jumpCount = 0;          // 0 = ground, 1 = first jump, 2 = second jump
    private bool aimAtHome = false;
    private float facingDir = 1f;   // 1 = facing right, -1 = facing left

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        anim = GetComponent<Animator>();
    }

    void OnEnable()
    {
        // Called again after respawn, so we start fresh
        jumpCount = 0;
        moveInput = 0;
    }

    void Update()
    {
        // ---- Ground check ----
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        if (isGrounded && rb.velocity.y <= 0) jumpCount = 0;

        // ---- Jump ----
        if (Input.GetKeyDown(jumpKey))
        {
            if (isGrounded)
            {
                PerformJump(jumpHeight);
                jumpCount = 1;
                anim.SetTrigger("JumpTrigger");
            }
            else if (jumpCount == 1)
            {
                PerformJump(secondjumpHeight);
                jumpCount = 2;
            }
        }

        // ---- Move input (uses this player's own keys) ----
        moveInput = 0;
        if (Input.GetKey(rightKey)) moveInput += 1;
        if (Input.GetKey(leftKey)) moveInput -= 1;

        // ---- Animator ----
        anim.SetFloat("Speed", Mathf.Abs(moveInput));
        anim.SetFloat("InputX", moveInput * facingDir);
        anim.SetBool("isGrounded", isGrounded);

        // ---- Switch aim between enemy player and enemy home ----
        if (Input.GetKeyDown(aimSwitchKey))
        {
            aimAtHome = !aimAtHome;
            Debug.Log(gameObject.name + " now aiming at " + (aimAtHome ? "HOME" : "ENEMY"));
        }

        Transform target = aimAtHome ? enemyHomeTarget : enemyTarget;
        if (target != null) AimAt(target);
    }

    void AimAt(Transform target)
    {
        // Body faces left or right
       float xDifference = target.position.x - transform.position.x;
            if (xDifference > 0.1f)
            {
                facingDir = 1f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, 90f, 0f), Time.deltaTime * 15f);
            }
            else if (xDifference < -0.1f)
            {
                facingDir = -1f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, -90f, 0f), Time.deltaTime * 15f);
            }
        // Gun points up/down at the target
        if (gunTransform != null)
        {
            Vector3 aimPoint = target.position;
            if (!aimAtHome) aimPoint += Vector3.up * aimHeightOffset;
            gunTransform.LookAt(aimPoint);
        }
    }

    void FixedUpdate()
    {
        rb.velocity = new Vector3(moveInput * moveSpeed, rb.velocity.y, 0f);
    }

    void PerformJump(float force)
    {
        rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        rb.AddForce(Vector3.up * force, ForceMode.Impulse);
    }
}