
using UnityEngine;
using System.Collections.Generic;

public class EnemyDetection : MonoBehaviour
{
    [Header("Ŀ������")]
    public Transform player;
    public GameObject bulletPrefab;
    public Transform firePoint;
    public GameObject capturedPanel;
    public event System.Action<float> RangedAttackStarted;

    [Header("ս������")]
    public float detectionRange = 5f;
    public float aimTime = 0.8f;
    public float fireCooldown = 1.5f;

    [Header("ץ������")]
    public float captureSpeed = 2f;
    public float captureDistance = 1f;

    [Header("Ѻ������")]
    public float carrySpeed = 1.5f;
    public float carryDuration = 3f;

    [Header("Line Of Sight")]
    public LayerMask lineOfSightMask;
    public bool ignoreTriggersForLineOfSight = true;

    [Header("Noise Investigation")]
    public bool hearNoise = true;
    public float hearingRadiusMultiplier = 1f;
    public float investigateSpeed = 2.5f;
    public float investigateWait = 1.2f;
    public float investigateTimeout = 4f;

    [Header("Lost Sight")]
    public bool investigateLastSeenPosition = true;

    private EnemyPatrol patrol;
    private Rigidbody2D rb;
    private PlayerHealth playerHealth;

    [System.NonSerialized] public Vector2? initialReport;
    private bool isAlert;
    public bool Tracking=>isAlert;
    GuardPursuit pursuit;
    EscapeRules rules;
    EstateMover estate;
    Rigidbody2D playerRb;
    bool InCone(){
        if(!rules||isAlert||!patrol)return true;
        Vector2 d=player.position-transform.position;
        if(estate&&estate.Hidden)return patrol.IsSearching||patrol.IsInvestigating;
        return d.normalized.x*patrol.Facing>=Mathf.Cos(rules.cone*.5f*Mathf.Deg2Rad);
    }
    public void Assist(Vector2 snapshot){
        if(!pursuit||isAlert||captureStarted||!isActiveAndEnabled)return;
        pursuit.Seek(snapshot);
    }
    [Header("Crate Attack")]
    [Min(0.05f)] public float crateAttackInterval = 0.65f;
    [Min(0f)] public float crateAttackReach = 0.35f;
    private float nextCrateHit;
    private Collider2D enemyBody;
    private Collider2D playerBody;
    private readonly ContactPoint2D[] floorContacts = new ContactPoint2D[16];
    private readonly List<Collider2D> ignoredRescueColliders = new List<Collider2D>();
    private WoodCrate trackedSupportCrate;
    private bool trackedSupportCrateSeen;
    private bool crateIdentifiedLogged;
    private bool crateAttackLogged;
    private bool crateDestroyedLogged;
    private bool captureResumedLogged;
    private bool captureStarted;
    private bool captureComplete;
    public bool Captured => captureComplete;
    private bool isCarrying;

    private float nextFireTime;
    private float carryTimer;

    private Vector3 carryOffset;

    private Vector3 lastSeenPosition;
    private bool hasLastSeenPosition;
    private bool noiseSubscribed;

    private void OnEnable()
    {
        if(EscapeRules.Current&&!EscapeRules.Current.guards.Contains(this)) EscapeRules.Current.guards.Add(this);
        if (noiseSubscribed)
            return;

        NoiseSystem.NoiseEmitted += HandleNoise;
        noiseSubscribed = true;
    }

    private void OnDisable()
    {
        if(EscapeRules.Current)EscapeRules.Current.guards.Remove(this);
        RestoreRescueCollisionIgnores();

        if (!noiseSubscribed)
            return;

        NoiseSystem.NoiseEmitted -= HandleNoise;
        noiseSubscribed = false;
    }

    void Start()
    {
        if (capturedPanel != null)
        {
            capturedPanel.SetActive(false);
        }
        rules=EscapeRules.Current;
        if(rules&&player){
            estate=player.GetComponent<EstateMover>();playerRb=player.GetComponent<Rigidbody2D>();
            detectionRange=rules.sight;aimTime=rules.aim;fireCooldown=rules.interval;
            pursuit=GetComponent<GuardPursuit>();
            if(!pursuit)pursuit=gameObject.AddComponent<GuardPursuit>();
        }
        enemyBody = GetComponent<Collider2D>();
        if (player != null) playerBody = player.GetComponent<Collider2D>();
        patrol = GetComponent<EnemyPatrol>();
        rb = GetComponent<Rigidbody2D>();

        if (player != null)
        {
            playerHealth =
                player.GetComponent<PlayerHealth>();
        }

        if(initialReport.HasValue)Assist(initialReport.Value);
        if (rb == null)
        {
            Debug.LogError("����ȱ�� Rigidbody2D��");
        }

        if (playerHealth == null)
        {
            Debug.LogError("û���ҵ����ǵ� PlayerHealth��");
        }
    }

    void Update()
    {
        if(pursuit&&pursuit.InCabin)return;
        if (player == null || playerHealth == null || rb == null)
            return;

        // ��������
        if (playerHealth.IsDead)
        {
            if(pursuit)pursuit.Cancel();
            RestoreRescueCollisionIgnores();
            ClearTrackedSupportCrate();
            StopEnemy();
            return;
        }

        // ���ǵ��أ���ʼץ��
        if (isCarrying || captureComplete)
        {
            HandleCapture();
            return;
        }

        CheckTrackedSupportCrate();

        if (!playerHealth.IsDown)
        {
            RestoreRescueCollisionIgnores();
            ClearTrackedSupportCrate();
        }

        if (playerHealth.IsDown)
        {
            if(pursuit){
                if(pursuit.Traversing)return;
                if(!isAlert&&!InCone()&&!captureStarted)return;
                pursuit.Cancel();
            }
            HandleDownedPlayer();
            return;
        }

        if (captureStarted)
        {
            captureStarted = false;
            if (patrol != null) patrol.enabled = true;
        }

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        bool canSeePlayer = distance <= detectionRange && InCone() &&
            HasLineOfSightToPlayer();

        if (canSeePlayer)
        {
            lastSeenPosition = player.position;
            if(rules)rules.alarm?.Confirm(this,lastSeenPosition);
            hasLastSeenPosition = true;

            if (!isAlert)
            {
                isAlert = true;

                if (patrol != null)
                {
                    patrol.CancelInvestigation();
                    patrol.enabled = false;
                }

                nextFireTime = Time.time + aimTime;

                Debug.Log("���˷������ǣ�");
            }

            if(pursuit){
                patrol.Face(player.position.x-transform.position.x);
                pursuit.Seek(lastSeenPosition);
            }else rb.velocity=new Vector2(0,rb.velocity.y);

            if (Time.time >= nextFireTime && (!rules||distance<=rules.range))
            {
                Shoot();
                nextFireTime = Time.time + fireCooldown;
            }
        }
        else if (isAlert)
        {
            isAlert = false;

            if(pursuit){pursuit.Seek(lastSeenPosition);return;}
            if (patrol != null)
            {
                patrol.enabled = true;

                if (investigateLastSeenPosition &&
                    hasLastSeenPosition)
                {
                    patrol.BeginSearch(lastSeenPosition);
                }
            }

            
        }
    }

    // ץ����Ѻ��
    private void HandleDownedPlayer()
    {
        bool nearby = Vector2.Distance(transform.position, player.position) <= detectionRange;
        bool visible = nearby && HasLineOfSightToPlayer(true);
        if (nearby && enemyBody != null && playerBody != null)
        {
            Bounds a = enemyBody.bounds;
            Bounds b = playerBody.bounds;
            // A crate can hide the player's center while the upper body is visible.
            Vector2 eyes = new Vector2(a.center.x, a.max.y - 0.05f);
            Vector2 top = new Vector2(b.center.x, b.max.y - 0.05f);
            if (visible || HasLineOfSight(eyes, top, true))
            {
                int count = playerBody.GetContacts(floorContacts);
                bool grounded = false;
                for (int i = 0; i < count; i++)
                {
                    var contact = floorContacts[i];
                    if (contact.normal.y <= 0.5f) continue;
                    grounded = true;
                    var support = contact.collider == playerBody ? contact.otherCollider : contact.collider;
                    if (b.min.y > a.min.y + 0.35f && TryBreakSupport(support)) return;
                }

                if (!grounded || Mathf.Abs(b.min.y - a.min.y) > 0.35f || !visible)
                {
                    StopEnemy();
                    return;
                }
            }
        }

        if (visible)
        {
            if (crateDestroyedLogged && !captureResumedLogged)
            {
                captureResumedLogged = true;
                Debug.Log("[EnemyAI] Recheck passed; capture resumed once grounded and safe.");
            }

            HandleCapture();
            return;
        }

        // Keep a started capture latched across brief occlusion.
        isAlert = false;
        if (patrol != null) patrol.enabled = true;
    }

    private bool TryBreakSupport(Collider2D support)
    {
        if (support == null) return false;
        var crate = support.GetComponentInParent<WoodCrate>();
        if (crate == null || DamageRules.IsIndestructible(crate)) return false;

        Vector2 origin = enemyBody.bounds.center;
        Vector2 edge = support.ClosestPoint(origin);
        Vector2 ray = edge - origin;
        foreach (var hit in Physics2D.RaycastAll(origin, ray.normalized, ray.magnitude + 0.04f))
        {
            Collider2D hitCollider = hit.collider;
            if (hitCollider == null || hitCollider.isTrigger || hitCollider.transform == transform ||
                hitCollider.transform.IsChildOf(transform)) continue;

            // The movable lighter is not a real barrier while rescuing a downed player.
            if (IsThrownLighter(hitCollider))
            {
                IgnoreRescueCollision(hitCollider);
                continue;
            }

            if (hitCollider.GetComponentInParent<WoodCrate>() != crate) return false;
            break;
        }

        if (!crateIdentifiedLogged)
        {
            crateIdentifiedLogged = true;
            Debug.Log("[EnemyAI] Crate identified as downed support.");
        }
        TrackSupportCrate(crate);

        StopEnemy();
        if (enemyBody.Distance(support).distance > crateAttackReach)
        {
            rb.velocity = new Vector2(Mathf.Sign(ray.x) * captureSpeed, rb.velocity.y);
        }
        else if (Time.time >= nextCrateHit)
        {
            if (!crateAttackLogged)
            {
                crateAttackLogged = true;
                Debug.Log("[EnemyAI] Crate attack begins.");
            }

            nextCrateHit = Time.time + Mathf.Max(0.05f, crateAttackInterval);
            crate.TakeDamage(1);

            if (crate == null && !crateDestroyedLogged)
            {
                crateDestroyedLogged = true;
                Debug.Log("[EnemyAI] Support crate destroyed; rechecking current player.");
            }
        }
        return true;
    }

    private static bool IsThrownLighter(Collider2D collider)
    {
        return collider != null &&
            collider.GetComponent("ThrownLighter") != null;
    }

    private void TrackSupportCrate(WoodCrate crate)
    {
        trackedSupportCrate = crate;
        trackedSupportCrateSeen = true;
    }

    private void CheckTrackedSupportCrate()
    {
        if (trackedSupportCrate != null || !trackedSupportCrateSeen)
            return;

        trackedSupportCrate = null;
        trackedSupportCrateSeen = false;

        if (crateDestroyedLogged)
            return;

        crateDestroyedLogged = true;
        Debug.Log("[EnemyAI] Support crate destroyed; rechecking current player.");
    }

    private void ClearTrackedSupportCrate()
    {
        trackedSupportCrate = null;
        trackedSupportCrateSeen = false;
    }

    private void IgnoreRescueCollision(Collider2D lighter)
    {
        if (enemyBody == null || lighter == null)
            return;

        if (Physics2D.GetIgnoreCollision(enemyBody, lighter))
            return;

        Physics2D.IgnoreCollision(enemyBody, lighter, true);
        ignoredRescueColliders.Add(lighter);
    }

    private void RestoreRescueCollisionIgnores()
    {
        for (int i = 0; i < ignoredRescueColliders.Count; i++)
        {
            Collider2D lighter = ignoredRescueColliders[i];
            if (enemyBody == null || lighter == null)
                continue;

            Physics2D.IgnoreCollision(enemyBody, lighter, false);
        }

        ignoredRescueColliders.Clear();
    }

    void HandleCapture()
    {
        if (patrol != null) patrol.enabled = false;
        // ��һ�ν���ץ��״̬
        if (!captureStarted)
        {
            captureStarted = true;
            isAlert = false;

            if (patrol != null)
                patrol.enabled = false;

            // ��������еĵ����ӵ�
            int removed = 0, preserved = 0;
            foreach (EnemyBullet bullet in FindObjectsOfType<EnemyBullet>())
            {
                if (bullet.IsPlayerShot)
                {
                    preserved++;
                    continue;
                }
                Destroy(bullet.gameObject);
                removed++;
            }
            Debug.Log($"[EnemyAI] Capture started: cleared enemy shots={removed}, kept player shots={preserved}.");

            Debug.Log("���ǵ��أ����˿�ʼץ����");
        }

        if (!isCarrying && !captureComplete &&
            !HasLineOfSightToPlayer(true))
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        // �Ѿ�ץס���ǣ���ʼѺ��
        if (isCarrying)
        {
            rb.velocity = new Vector2(
                carrySpeed,
                rb.velocity.y
            );

            player.position =
                transform.position + carryOffset;

            carryTimer += Time.deltaTime;

            if (carryTimer >= carryDuration)
            {
                // ֹͣ�����ƶ�
                StopEnemy();

                // ����Ѻ��״̬
                isCarrying = false;

                // ��ʾ����������
                if (capturedPanel != null)
                {
                    capturedPanel.SetActive(true);
                }

                Debug.Log("�����ѱ����ߣ����������ʾ��");
            }

            return;
        }

        // �Ѿ����ץ��
        if (captureComplete)
            return;

        // ������������ǵľ���
        float distanceX =
            player.position.x - transform.position.x;

        // ������������
        if (Mathf.Abs(distanceX) <= captureDistance)
        {
            rb.velocity = new Vector2(
                0,
                rb.velocity.y
            );

            captureComplete = true;
            RestoreRescueCollisionIgnores();

            // ����������Ե��˵�λ��
            carryOffset =
                player.position - transform.position;

            isCarrying = true;
            carryTimer = 0f;

            Debug.Log("����ץס���ǣ���ʼѺ�ͣ�");

            return;
        }

        // �������ƶ�
        float direction = Mathf.Sign(distanceX);

        rb.velocity = new Vector2(
            direction * captureSpeed,
            rb.velocity.y
        );
    }

    private void HandleNoise(NoiseEvent noise)
    {
        if (!hearNoise || player == null ||
            playerHealth == null || rb == null)
        {
            return;
        }

        if (playerHealth.IsDead)
            return;

        if (isAlert || captureStarted || isCarrying || (rules && playerHealth.IsDown))
            return;

        if (noise.radius <= 0f || noise.strength <= 0f)
            return;

        if (noise.source != null &&
            (noise.source.transform == transform ||
             noise.source.transform.IsChildOf(transform)))
        {
            return;
        }

        float hearingRadius = noise.radius *
            Mathf.Max(0f, hearingRadiusMultiplier) * Mathf.Sqrt(noise.strength);

        float distance = Vector2.Distance(
            transform.position,
            noise.position
        );

        if (distance > hearingRadius)
            return;

        if (patrol == null)
            patrol = GetComponent<EnemyPatrol>();

        if (patrol == null)
            return;

        if (patrol.IsSearching) return;
        if(pursuit){
            rules.alarm?.Heard();
            if(!pursuit.Active) pursuit.Seek(noise.position);
            return;
        }

        patrol.enabled = true;
        patrol.Investigate(
            noise.position,
            investigateSpeed,
            investigateWait,
            investigateTimeout
        );
    }

    public bool HasLineOfSightToPlayer(bool ignoreThrownLighter = false)
    {
        if (player == null) return false;

        if (player.TryGetComponent<EstateMover>(out var mover) && mover.Hidden)
        {
            // A search is local, never route guards to an unseen hiding spot.
            if (!patrol || !(patrol.IsSearching || patrol.IsInvestigating) ||
                Vector2.Distance(transform.position, mover.active.transform.position) > 1.7f ||
                !HasLineOfSight(transform.position, player.position)) return false;
            Debug.Log("[Estate] Search discovered " + mover.active.name);
            mover.Release();
        }
        return HasLineOfSight(
            transform.position,
            player.position,
            ignoreThrownLighter
        );
    }

    public bool HasLineOfSight(Vector2 from, Vector2 to, bool ignoreThrownLighter = false)
    {
        Vector2 delta = to - from;
        float distance = delta.magnitude;

        if (distance <= 0.001f)
            return true;

        int mask = lineOfSightMask.value != 0
            ? lineOfSightMask.value
            : Physics2D.AllLayers;

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            from,
            delta / distance,
            distance,
            mask
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i].collider;

            if (hit == null)
                continue;

            if (rules && hit is EdgeCollider2D && hit.name=="Active stair collision") continue;
            if (ignoreTriggersForLineOfSight && hit.isTrigger)
                continue;

            if (ignoreThrownLighter && IsThrownLighter(hit))
                continue;

            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                continue;
            }

            if (player != null &&
                (hit.transform == player ||
                 hit.transform.IsChildOf(player)))
            {
                continue;
            }

            if (hit.GetComponentInParent<EnemyHealth>() != null)
                continue;

            if (hit.GetComponentInParent<WoodFragmentEffect>() != null)
                continue;

            return false;
        }

        return true;
    }

    // ֹͣ����
    void StopEnemy()
    {
        if (patrol != null)
            patrol.enabled = false;

        rb.velocity = new Vector2(
            0,
            rb.velocity.y
        );
    }

    // �����ӵ�
    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
            return;

        if (!HasLineOfSightToPlayer())
            return;



        float facing =
            player.position.x >= transform.position.x
            ? 1f : -1f;

        firePoint.localPosition = new Vector3(
            Mathf.Abs(firePoint.localPosition.x) * facing,
            firePoint.localPosition.y,
            firePoint.localPosition.z
        );

        Vector2 direction = (player.position - firePoint.position).normalized;
        if(rules){
            if(!HasLineOfSight(transform.position,firePoint.position)||!HasLineOfSight(firePoint.position,player.position))return;
            float distance=Vector2.Distance(player.position,firePoint.position);
            float error=rules.spread+rules.rangeSpread*Mathf.Clamp01(distance/rules.range)+
                (playerRb?rules.movingSpread*Mathf.Clamp01(playerRb.velocity.magnitude/6):0)+
                (rb.velocity.sqrMagnitude>1?rules.walkingSpread:0);
            direction=Quaternion.Euler(0,0,UnityEngine.Random.Range(-error,error))*direction;
        }
        RangedAttackStarted?.Invoke(facing);

        GameObject bullet = Instantiate(
            bulletPrefab,
            firePoint.position,
            Quaternion.identity
        );

        EnemyBullet bulletScript =
            bullet.GetComponent<EnemyBullet>();

        if (bulletScript != null)
        {
            bulletScript.Initialize(direction, transform);
        }

        Debug.Log("���������");
    }
}
