
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // 移动速度
    public float moveSpeed = 6f;

    // 跳跃力度
    public float jumpForce = 10f;

    [Header("Movement Noise")]
    public bool enableMovementNoise = true;

    private Rigidbody2D rb;
    private readonly ContactPoint2D[] movementContacts = new ContactPoint2D[16];
    private PhysicsMaterial2D slideMaterial;
    private float moveInput;
    private bool isGrounded;

    private float nextStepNoiseTime;
    private bool wasGrounded;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        wasGrounded = true;
        var body = GetComponent<Collider2D>();
        if (body != null && body.sharedMaterial == null && rb != null && rb.sharedMaterial == null)
        {
            slideMaterial = new PhysicsMaterial2D("Player Slide") { friction = 0f, bounciness = 0f };
            body.sharedMaterial = slideMaterial;
        }
    }

    void OnDestroy()
    {
        if (slideMaterial != null) Destroy(slideMaterial);
    }

    internal static bool JumpPressed => Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space);

    void Update()
    {
        // 获取左右移动输入
        moveInput = Input.GetAxisRaw("Horizontal");

        // 跳跃
        if (JumpPressed) TryJump();
        MovementNoise();
    }
    void TryJump(){
        if(isGrounded && rb != null && rb.velocity.y <= 0.1f)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
            Debug.Log("[Player] Ground jump");
            isGrounded = false;
        }

        }
    void MovementNoise(){
        if (enableMovementNoise && rb != null)
        {
            if (isGrounded && !wasGrounded)
            {
                NoiseSystem.EmitLanding(
                    transform.position,
                    gameObject
                );
            }

            if (isGrounded &&
                Mathf.Abs(rb.velocity.x) >= NoiseSystem.FootstepSpeedThreshold &&
                Time.time >= nextStepNoiseTime)
            {
                NoiseSystem.EmitFootstep(
                    transform.position,
                    gameObject
                );

                nextStepNoiseTime =
                    Time.time + NoiseSystem.FootstepInterval;
            }
        }

        wasGrounded = isGrounded;
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        // 左右移动
        rb.velocity = new Vector2(
            HorizontalVelocity(),
            rb.velocity.y
        );
    }

    private float HorizontalVelocity()
    {
        float desired = moveInput * moveSpeed;
        if(EscapeRules.Current&&Input.GetKey(KeyCode.LeftControl))desired*=.35f;
        if (desired == 0f) return 0f;
        // Avoid pushing into vertical surfaces and generating friction against gravity.
        int count = rb.GetContacts(movementContacts);
        for (int i = 0; i < count; i++)
        {
            Vector2 normal = movementContacts[i].normal;
            if (Mathf.Abs(normal.x) > 0.9f && normal.x * desired < 0f)
                return 0f;
        }
        return desired;
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                break;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        isGrounded = false;
        if(EscapeRules.Current&&rb){
            int n=rb.GetContacts(movementContacts);
            for(int i=0;i<n;i++)if(movementContacts[i].normal.y>.5f){isGrounded=true;break;}
        }
    }
}
