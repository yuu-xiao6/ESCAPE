using UnityEngine;

/// <summary>
/// A thrown lighter. It burns independently, keeps checking nearby gas
/// rooms during flight and after landing, and recovers through the
/// existing LighterPickup once it lands.
/// </summary>
[DisallowMultipleComponent]
public class ThrownLighter : MonoBehaviour
{
    [Header("Gas Check")]
    public float gasCheckRadius = 3f;
    public float gasCheckInterval = 0.3f;

    [Header("Landing")]
    [Range(0f, 1f)] public float landingHorizontalDamping = 0.2f;
    [Range(0f, 1f)] public float landingAngularDamping = 0f;

    [Header("Visual")]
    public GameObject flameVisual;

    private Rigidbody2D body;
    private LighterPickup pickup;
    private bool launched;
    private bool landed;
    private bool burning;
    private bool pickupEnabled;
    private int pickupEnableFrame = -1;
    private float nextGasCheckTime;
    private string lastGasStatus;
    private GasRoom attemptedRoom;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        pickup = GetComponent<LighterPickup>();

        if (flameVisual != null && flameVisual != gameObject)
            flameVisual.SetActive(false);
    }

    public void Launch(
        GameObject owner,
        float direction,
        float horizontalImpulse,
        float upwardImpulse)
    {
        if (launched)
            return;

        launched = true;
        burning = true;

        if (body == null)
            body = GetComponent<Rigidbody2D>();

        if (body != null)
        {
            body.bodyType = RigidbodyType2D.Dynamic;
            body.simulated = true;
            body.gravityScale = Mathf.Max(0.01f, body.gravityScale);
            body.velocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.AddForce(
                new Vector2(
                    Mathf.Sign(direction) * Mathf.Abs(horizontalImpulse),
                    Mathf.Abs(upwardImpulse)
                ),
                ForceMode2D.Impulse
            );
        }

        IgnoreOwnerColliders(owner);
        SetPickupEnabled(false);

        if (flameVisual != null && flameVisual != gameObject)
            flameVisual.SetActive(true);

        nextGasCheckTime = Time.time;
        pickupEnableFrame = Time.frameCount + 1;

        Debug.Log("[Lighter] 投掷出的打火机开始独立燃烧。");
    }

    private void Update()
    {
        if (!launched)
            return;

        if (landed &&
            !pickupEnabled &&
            Time.frameCount >= pickupEnableFrame)
        {
            SetPickupEnabled(true);
        }

        if (!burning || Time.time < nextGasCheckTime)
            return;

        nextGasCheckTime =
            Time.time + Mathf.Max(0.05f, gasCheckInterval);

        CheckGasRooms();
    }

    private void CheckGasRooms()
    {
        GasRoom[] rooms = FindObjectsOfType<GasRoom>();
        Vector2 position = transform.position;
        float radius = Mathf.Max(0.01f, gasCheckRadius);

        GasRoom nearest = null;
        float nearestDistance = float.PositiveInfinity;
        GasRoom nearestEligible = null;
        float nearestEligibleDistance = float.PositiveInfinity;

        for (int i = 0; i < rooms.Length; i++)
        {
            GasRoom room = rooms[i];

            if (room == null || !room.isActiveAndEnabled)
                continue;

            Bounds bounds = room.RoomBounds;
            Vector3 closest = bounds.ClosestPoint(position);
            float distance = Vector2.Distance(
                position,
                new Vector2(closest.x, closest.y)
            );

            if (distance > radius)
                continue;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = room;
            }

            if (room.CanIgnite() &&
                distance < nearestEligibleDistance)
            {
                nearestEligibleDistance = distance;
                nearestEligible = room;
            }
        }

        if (nearestEligible != null)
        {
            string readyKey =
                "ready:" + nearestEligible.GetInstanceID();

            if (lastGasStatus != readyKey)
            {
                lastGasStatus = readyKey;
                attemptedRoom = null;

                Debug.Log(
                    "[Lighter] 进入煤气房 " + nearestEligible.name +
                    " 范围，浓度 " + nearestEligible.gasLevel +
                    "%，阈值 " + nearestEligible.ignitionThreshold +
                    "%。"
                );
            }

            if (attemptedRoom != nearestEligible)
            {
                attemptedRoom = nearestEligible;
                bool ignited = nearestEligible.TryIgnite();

                if (ignited)
                {
                    burning = false;
                    SetPickupEnabled(false);

                    if (flameVisual != null &&
                        flameVisual != gameObject)
                    {
                        flameVisual.SetActive(false);
                    }

                    Debug.Log(
                        "[Lighter] 已点燃煤气房 " +
                        nearestEligible.name +
                        "，抛出的打火机销毁。"
                    );

                    Destroy(gameObject);
                    return;
                }

                Debug.LogWarning(
                    "[Lighter] 煤气房 " + nearestEligible.name +
                    " 点燃失败。" +
                    "gasLevel=" + nearestEligible.gasLevel +
                    "%, threshold=" + nearestEligible.ignitionThreshold + "%."
                );
            }

            return;
        }

        attemptedRoom = null;

        if (nearest != null)
        {
            string lowKey = "low:" + nearest.GetInstanceID();

            if (lastGasStatus != lowKey)
            {
                lastGasStatus = lowKey;

                Debug.LogWarning(
                    "[Lighter] 煤气房 " + nearest.name + " 浓度 " +
                    nearest.gasLevel + "% 低于阈值 " +
                    nearest.ignitionThreshold + "%，无法点燃。"
                );
            }

            return;
        }

        if (lastGasStatus != "none")
        {
            lastGasStatus = "none";

            Debug.Log(
                "[Lighter] 投掷物附近没有可点燃的煤气房。"
            );
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!launched || landed)
            return;

        ContactPoint2D[] contacts = collision.contacts;

        for (int i = 0; i < contacts.Length; i++)
        {
            if (contacts[i].normal.y <= 0.5f)
                continue;

            Land();
            return;
        }
    }

    private void Land()
    {
        landed = true;

        if (body == null)
            body = GetComponent<Rigidbody2D>();

        if (body != null)
        {
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = Mathf.Max(0.01f, body.gravityScale);
            body.velocity = new Vector2(
                body.velocity.x *
                Mathf.Clamp01(landingHorizontalDamping),
                body.velocity.y
            );
            body.angularVelocity *=
                Mathf.Clamp01(landingAngularDamping);
        }

        pickupEnableFrame = Mathf.Max(
            pickupEnableFrame,
            Time.frameCount + 1
        );

        Debug.Log(
            "[Lighter] 打火机首次落地（向上法线），" +
            "水平速度与角速度已降低，保持动态重力。"
        );
    }

    private void SetPickupEnabled(bool enable)
    {
        if (pickup == null)
            pickup = GetComponent<LighterPickup>();

        if (pickup != null)
            pickup.enabled = enable;

        pickupEnabled = pickup != null && enable;
    }

    private void IgnoreOwnerColliders(GameObject owner)
    {
        if (owner == null)
            return;

        Collider2D[] ownColliders =
            GetComponentsInChildren<Collider2D>(true);
        Collider2D[] ownerColliders =
            owner.GetComponentsInChildren<Collider2D>(true);

        for (int i = 0; i < ownColliders.Length; i++)
        {
            for (int j = 0; j < ownerColliders.Length; j++)
            {
                if (ownColliders[i] == null ||
                    ownerColliders[j] == null)
                {
                    continue;
                }

                Physics2D.IgnoreCollision(
                    ownColliders[i],
                    ownerColliders[j],
                    true
                );
            }
        }
    }
}
