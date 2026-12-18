using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemySpriteSequence : MonoBehaviour
{
    [SerializeField] private SpriteRenderer targetRenderer;
    [SerializeField] private Sprite[] walkFrames;
    [SerializeField] private Sprite[] fireFrames;
    [SerializeField] private float walkFramesPerSecond = 7f;
    [SerializeField] private float fireFramesPerSecond = 11f;

    private Rigidbody2D body;
    private EnemyDetection detection;
    private bool firing;
    private int frameIndex;
    private float frameTimer;

    private void Awake()
    {
        if (targetRenderer == null)
            targetRenderer = GetComponent<SpriteRenderer>();

        body = GetComponent<Rigidbody2D>();
        detection = GetComponent<EnemyDetection>();
        if (detection != null)
            detection.RangedAttackStarted += BeginFire;

        if (targetRenderer != null && walkFrames != null && walkFrames.Length > 0)
            targetRenderer.sprite = walkFrames[0];
    }

    private void OnDestroy()
    {
        if (detection != null)
            detection.RangedAttackStarted -= BeginFire;
    }

    private void BeginFire(float facingDirection)
    {
        if (targetRenderer == null || fireFrames == null || fireFrames.Length == 0)
            return;

        if (Mathf.Abs(facingDirection) > 0.01f)
            targetRenderer.flipX = facingDirection < 0f;

        firing = true;
        frameIndex = 0;
        frameTimer = 0f;
        targetRenderer.sprite = fireFrames[0];
    }

    private void Update()
    {
        if (targetRenderer == null)
            return;

        if (firing)
        {
            if (fireFrames == null || fireFrames.Length == 0)
            {
                firing = false;
            }
            else
            {
                float duration = 1f / Mathf.Max(0.01f, fireFramesPerSecond);
                frameTimer += Time.deltaTime;
                while (frameTimer >= duration && firing)
                {
                    frameTimer -= duration;
                    frameIndex++;
                    if (frameIndex >= fireFrames.Length)
                        firing = false;
                }

                if (firing)
                {
                    targetRenderer.sprite = fireFrames[frameIndex];
                    return;
                }
            }
        }

        if (walkFrames == null || walkFrames.Length == 0)
            return;

        float horizontalSpeed = body != null ? body.velocity.x : 0f;
        if (Mathf.Abs(horizontalSpeed) > 0.05f)
        {
            targetRenderer.flipX = horizontalSpeed < 0f;
            float duration = 1f / Mathf.Max(0.01f, walkFramesPerSecond);
            frameTimer += Time.deltaTime;
            while (frameTimer >= duration)
            {
                frameTimer -= duration;
                frameIndex = (frameIndex + 1) % walkFrames.Length;
            }

            targetRenderer.sprite = walkFrames[frameIndex];
        }
        else
        {
            frameIndex = 0;
            frameTimer = 0f;
            targetRenderer.sprite = walkFrames[0];
        }
    }
}