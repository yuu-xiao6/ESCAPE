using UnityEngine;

[DisallowMultipleComponent]
public sealed class ProtagonistSpriteSequence : MonoBehaviour
{
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite[] jumpFrames;
    [SerializeField] private Sprite[] crouchFrames;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private float idleFramesPerSecond = 3.57f;
    [SerializeField] private float walkFramesPerSecond = 7.69f;
    [SerializeField] private float runFramesPerSecond = 10.53f;
    [SerializeField] private float jumpFramesPerSecond = 5f;
    [SerializeField] private float crouchFramesPerSecond = 4.55f;
    [SerializeField] private float attackFramesPerSecond = 9.09f;

    private enum Motion { None, Idle, Walk, Run, Jump, Crouch }

    private Rigidbody2D body;
    private Collider2D bodyCollider;
    private BoxCollider2D boxCollider;
    private PlayerController playerController;
    private GrayboxTraversal grayboxTraversal;
    private EscapeRun escapeRun;
    private PlayerAttack playerAttack;
    private bool attackPlaying;
    private int attackFrameIndex;
    private float attackFrameTimer;
    private Vector2 standingColliderSize;
    private Vector2 standingColliderOffset;
    private readonly ContactPoint2D[] contacts = new ContactPoint2D[16];
    private Motion motion;
    private float frameTimer;
    private float airborneTime;
    private int frameIndex;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();

        body = GetComponentInParent<Rigidbody2D>();
        bodyCollider = body != null ? body.GetComponent<Collider2D>() : null;
        boxCollider = bodyCollider as BoxCollider2D;
        playerController = body != null ? body.GetComponent<PlayerController>() : null;
        grayboxTraversal = body != null ? body.GetComponent<GrayboxTraversal>() : null;
        escapeRun = body != null ? body.GetComponent<EscapeRun>() : null;
        playerAttack = body != null ? body.GetComponent<PlayerAttack>() : null;
        if (playerAttack != null)
            playerAttack.MeleeAttackStarted += BeginKnifeAttack;

        if (boxCollider != null)
        {
            standingColliderSize = boxCollider.size;
            standingColliderOffset = boxCollider.offset;
        }
    }

    private void OnDestroy()
    {
        if (playerAttack != null)
            playerAttack.MeleeAttackStarted -= BeginKnifeAttack;
    }

    private void BeginKnifeAttack(float facingDirection)
    {
        if (targetRenderer == null || escapeRun == null || !escapeRun.Knife ||
            attackFrames == null || attackFrames.Length == 0)
            return;

        targetRenderer.flipX = facingDirection < 0f;
        attackPlaying = true;
        attackFrameIndex = 0;
        attackFrameTimer = 0f;
        targetRenderer.sprite = attackFrames[0];
    }

    private void Update()
    {
        if (targetRenderer == null || body == null)
            return;

        float horizontalSpeed = Mathf.Abs(body.velocity.x);
        if (!attackPlaying && horizontalSpeed > 0.05f)
            targetRenderer.flipX = body.velocity.x < 0f;

        bool onStairs = grayboxTraversal != null && grayboxTraversal.OnStairs;
        bool grounded = IsGrounded();
        bool crouching = !onStairs && grounded && Input.GetKey(KeyCode.LeftControl);
        UpdateColliderForCrouch(crouching);
        if (attackPlaying)
        {
            if (attackFrames == null || attackFrames.Length == 0)
            {
                attackPlaying = false;
            }
            else
            {
                float attackFrameDuration = 1f / Mathf.Max(0.01f, attackFramesPerSecond);
                attackFrameTimer += Time.deltaTime;
                while (attackFrameTimer >= attackFrameDuration && attackPlaying)
                {
                    attackFrameTimer -= attackFrameDuration;
                    attackFrameIndex++;
                    if (attackFrameIndex >= attackFrames.Length)
                        attackPlaying = false;
                }
                if (attackPlaying)
                {
                    targetRenderer.sprite = attackFrames[attackFrameIndex];
                    return;
                }
            }
        }


        Motion nextMotion;
        if (!grounded)
        {
            nextMotion = Motion.Jump;
            airborneTime += Time.deltaTime;
        }
        else
        {
            airborneTime = 0f;
            if (crouching)
                nextMotion = Motion.Crouch;
            else if (horizontalSpeed > 0.1f)
                nextMotion = horizontalSpeed >= 4.5f ? Motion.Run : Motion.Walk;
            else
                nextMotion = Motion.Idle;
        }

        if (nextMotion != motion)
        {
            motion = nextMotion;
            frameIndex = 0;
            frameTimer = 0f;
        }

        Sprite[] frames = GetFrames(motion);
        if (frames == null || frames.Length == 0)
            return;

        frameTimer += Time.deltaTime;
        float fps = GetFramesPerSecond(motion);
        float frameDuration = 1f / Mathf.Max(0.01f, fps);

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            if (motion == Motion.Jump)
                frameIndex = Mathf.Min(frameIndex + 1, frames.Length - 1);
            else
                frameIndex++;
        }

        int selectedFrame = motion == Motion.Idle || motion == Motion.Crouch
            ? PingPongIndex(frameIndex, frames.Length)
            : motion == Motion.Jump
                ? Mathf.Min(frameIndex, frames.Length - 1)
                : frameIndex % frames.Length;

        targetRenderer.sprite = frames[selectedFrame];
    }

    private bool IsGrounded()
    {
        if (bodyCollider == null)
            return body.velocity.y <= 0.05f;

        int count = bodyCollider.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            if (contacts[i].normal.y > 0.5f)
                return true;
        }

        return false;
    }

    private void UpdateColliderForCrouch(bool crouching)
    {
        if (boxCollider == null || standingColliderSize.y <= 0f)
            return;

        if (crouching)
        {
            float crouchedHeight = Mathf.Min(0.85f, standingColliderSize.y);
            boxCollider.size = new Vector2(standingColliderSize.x, crouchedHeight);
            boxCollider.offset = new Vector2(
                standingColliderOffset.x,
                standingColliderOffset.y - (standingColliderSize.y - crouchedHeight) * 0.5f);
        }
        else
        {
            boxCollider.size = standingColliderSize;
            boxCollider.offset = standingColliderOffset;
        }
    }

    private Sprite[] GetFrames(Motion state)
    {
        switch (state)
        {
            case Motion.Walk: return walkFrames;
            case Motion.Run: return runFrames;
            case Motion.Jump: return jumpFrames;
            case Motion.Crouch: return crouchFrames;
            default: return idleFrames;
        }
    }

    private float GetFramesPerSecond(Motion state)
    {
        switch (state)
        {
            case Motion.Walk: return walkFramesPerSecond;
            case Motion.Run: return runFramesPerSecond;
            case Motion.Jump: return jumpFramesPerSecond;
            case Motion.Crouch: return crouchFramesPerSecond;
            default: return idleFramesPerSecond;
        }
    }

    private static int PingPongIndex(int index, int length)
    {
        if (length < 2)
            return 0;

        int cycleLength = length * 2 - 2;
        int position = index % cycleLength;
        return position < length ? position : cycleLength - position;
    }
}
