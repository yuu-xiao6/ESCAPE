
using UnityEngine;

public class EnemyPatrol : MonoBehaviour
{
    // 移动速度
    public float moveSpeed = 2f;

    // 单侧巡逻距离
    public float patrolDistance = 3f;

    // 转身等待时间
    public float waitTime = 0.5f;

    [Header("Investigation")]
    public float investigateSpeed = 2.5f;
    public float investigateWait = 1.2f;
    public float investigateTimeout = 4f;
    public float investigateReachDistance = 0.15f;

    [Header("Last Seen Search")]
    [Min(0f)] public float searchDuration = 6f;
    [Min(0f)] public float searchRange = 2f;
    [Min(0.01f)] public float searchSpeed = 2.5f;
    [Min(0f)] public float searchWait = 0.6f;

    private enum SearchPhase { None, Approach, Wait, Sweep }
    private SearchPhase searchPhase;
    private float searchCenterX;
    private float searchRemaining;
    private float searchPause;
    private float bestDistance;
    private float stalledTime;
    public bool IsSearching => searchPhase != SearchPhase.None;

    private Rigidbody2D rb;
    private float startX;
    private int direction = 1;
    private float waitTimer;

    private bool isInvestigating;
    private float investigateTargetX;
    private float investigateWaitTimer;
    private float investigateElapsed;
    private bool investigateReached;

    public bool IsInvestigating { get { return isInvestigating; } }

    public int Facing=>direction;
    public void Face(float dx){if(Mathf.Abs(dx)>.001f)direction=dx>0?1:-1;}
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        startX = transform.position.x;
    }

    void FixedUpdate()
    {
        if (rb == null)
            return;

        if (IsSearching)
        {
            UpdateSearch();
            return;
        }

        if (isInvestigating)
        {
            UpdateInvestigation();
            return;
        }

        // 到达边界后的等待
        if (waitTimer > 0)
        {
            waitTimer -= Time.fixedDeltaTime;
            rb.velocity = new Vector2(0, rb.velocity.y);
            return;
        }

        // 检查巡逻边界
        if (EscapeRules.Current && EscapeRules.Current.routesReady &&
            !EscapeRules.Current.routes.Supported(rb.position+Vector2.right*direction*.55f)){
            TurnAround();return;
        }
        if (direction == 1 &&
            transform.position.x >= startX + patrolDistance)
        {
            TurnAround();
            return;
        }

        if (direction == -1 &&
            transform.position.x <= startX - patrolDistance)
        {
            TurnAround();
            return;
        }

        // 敌人移动
        rb.velocity = new Vector2(
            direction * moveSpeed,
            rb.velocity.y
        );
    }

    public void BeginSearch(Vector3 lastSeen)
    {
        CancelInvestigation();
        waitTimer = 0f;
        searchCenterX = lastSeen.x;
        searchPhase = SearchPhase.Approach;
        searchRemaining = searchDuration;
        bestDistance = float.PositiveInfinity;
        stalledTime = 0f;
    }

    private void UpdateSearch()
    {
        float dt = Time.fixedDeltaTime;
        if (searchPhase != SearchPhase.Approach)
        {
            searchRemaining -= dt;
            if (searchRemaining <= 0f)
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
                ResumePatrol();
                return;
            }
        }

        if (searchPhase == SearchPhase.Wait)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            searchPause -= dt;
            if (searchPause > 0f || searchRange <= 0f) return;
            searchPhase = SearchPhase.Sweep;
            bestDistance = float.PositiveInfinity;
            stalledTime = 0f;
        }

        bool approaching = searchPhase == SearchPhase.Approach;
        float target = approaching ? searchCenterX : searchCenterX + direction * searchRange;
        float delta = target - transform.position.x;
        float distance = Mathf.Abs(delta);
        if (distance < bestDistance - 0.001f)
        {
            bestDistance = distance;
            stalledTime = 0f;
        }
        else stalledTime += dt;

        // When blocked, search from the reachable point or reverse the sweep.
        bool blocked = stalledTime >= 0.75f;
        if (distance <= 0.005f || blocked)
        {
            if (approaching && blocked) searchCenterX = transform.position.x;
            if (!approaching || blocked) direction = -direction;
            searchPhase = SearchPhase.Wait;
            searchPause = searchWait;
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        if (approaching) direction = delta > 0f ? 1 : -1;
        float speed = Mathf.Max(0.01f, searchSpeed);
        rb.velocity = new Vector2(Mathf.Clamp(delta / dt, -speed, speed), rb.velocity.y);
    }

    private void UpdateInvestigation()
    {
        investigateElapsed += Time.fixedDeltaTime;

        if (!investigateReached)
        {
            float distanceX = investigateTargetX - transform.position.x;

            if (Mathf.Abs(distanceX) <= investigateReachDistance)
            {
                investigateReached = true;
                investigateWaitTimer = 0f;
                rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }

            if (investigateElapsed >= investigateTimeout)
            {
                ResumePatrol();
                return;
            }

            direction = distanceX >= 0f ? 1 : -1;
            rb.velocity = new Vector2(
                direction * investigateSpeed,
                rb.velocity.y
            );
            return;
        }

        rb.velocity = new Vector2(0f, rb.velocity.y);
        investigateWaitTimer += Time.fixedDeltaTime;

        if (investigateWaitTimer >= investigateWait)
            ResumePatrol();
    }

    public void Investigate(Vector3 position)
    {
        Investigate(
            position,
            investigateSpeed,
            investigateWait,
            investigateTimeout
        );
    }

    public void Investigate(
        Vector3 position,
        float speed,
        float wait)
    {
        Investigate(
            position,
            speed,
            wait,
            investigateTimeout
        );
    }

    public void Investigate(
        Vector3 position,
        float speed,
        float wait,
        float timeout)
    {
        isInvestigating = true;
        investigateTargetX = position.x;
        investigateSpeed = Mathf.Max(0.01f, speed);
        investigateWait = Mathf.Max(0f, wait);
        investigateTimeout = Mathf.Max(0.01f, timeout);
        investigateWaitTimer = 0f;
        investigateElapsed = 0f;
        investigateReached = false;
        waitTimer = 0f;
    }

    public void CancelInvestigation()
    {
        searchPhase = SearchPhase.None;
        isInvestigating = false;
        investigateWaitTimer = 0f;
        investigateElapsed = 0f;
    }

    public void ResumePatrol()
    {
        searchPhase = SearchPhase.None;
        isInvestigating = false;
        investigateWaitTimer = 0f;
        investigateElapsed = 0f;

        if (transform.position.x > startX + patrolDistance)
            direction = -1;
        else if (transform.position.x < startX - patrolDistance)
            direction = 1;
    }

    void TurnAround()
    {
        direction *= -1;
        waitTimer = waitTime;
        rb.velocity = new Vector2(0, rb.velocity.y);
    }
}
