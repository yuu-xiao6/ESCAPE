
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    // 子弹速度
    public float bulletSpeed = 12f;

    // 子弹伤害
    public int damage = 1;

    // 子弹存在时间
    public float lifeTime = 3f;

    private Rigidbody2D rb;
    private Transform owner;
    private bool hasHit;
    private bool playerShot;
    public bool IsPlayerShot => playerShot;

    public void InitializePlayer(Vector2 direction, Transform shooter, int power)
    {
        playerShot = true;
        damage = power;
        Initialize(direction, shooter);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    // 初始化子弹飞行方向
    public void Initialize(Vector2 direction, Transform shooter)
    {
        owner = shooter;

        direction = direction.normalized;

        if(EscapeRules.Current)bulletSpeed=Mathf.Max(bulletSpeed,EscapeRules.Current.projectileSpeed);
        rb.velocity = direction * bulletSpeed;
        if(EscapeRules.Current && shooter) Sweep(shooter.position, (Vector2)transform.position-(Vector2)shooter.position);

        float angle = Mathf.Atan2(
            direction.y, direction.x
        ) * Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0, 0, angle);
    }

    // 子弹命中检测
    void FixedUpdate()
    {
        if(!hasHit && EscapeRules.Current && rb) Sweep(rb.position,rb.velocity*Time.fixedDeltaTime);
    }
    readonly RaycastHit2D[] buffer=new RaycastHit2D[32];
    void Sweep(Vector2 from, Vector2 delta)
    {
        if(delta.sqrMagnitude<.000001f)return;
        var size=GetComponent<Collider2D>().bounds.extents;
        float radius=Mathf.Max(.01f,Mathf.Min(size.x,size.y));
        int n=Physics2D.CircleCastNonAlloc(from,radius,delta.normalized,buffer,delta.magnitude,Physics2D.AllLayers);
        for(int i=0;i<n&&!hasHit;i++)OnTriggerEnter2D(buffer[i].collider);
    }

    System.Collections.Generic.HashSet<Collider2D> background;
    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit)
            return;

        // 忽略发射者
        if (owner != null &&
            (other.transform == owner ||
            other.transform.IsChildOf(owner)))
            return;

        if(EscapeRules.Current && other is EdgeCollider2D && other.name=="Active stair collision")return;
        if(TerrainBlock.TryCell(other,out var block)){
            if(block.Broken)return;
            if(other.isTrigger){
                if(background==null)background=new System.Collections.Generic.HashSet<Collider2D>();
                if(background.Add(other))block.Hit(TerrainBlock.Impact.Shot,damage);
                return;
            }
            hasHit=true;
            block.Hit(TerrainBlock.Impact.Shot,damage);
            Destroy(gameObject);
            return;
        }
        if (playerShot)
        {
            var target = other.GetComponentInParent<EnemyHealth>();
            var box = other.GetComponentInParent<WoodCrate>();
            if (other.isTrigger && !target && !box) return;
            hasHit = true;
            bool blocked = DamageRules.IsIndestructible(other);
            if (!blocked && target) target.TakeDamage(damage);
            else if (!blocked && box) DamageRules.TryDamageCrate(other, damage);
            Debug.Log("[Weapon] Hit " + other.name + " damage=" +
                (!blocked && (target || box) ? damage : 0));
            Destroy(gameObject);
            return;
        }

        if (other.GetComponentInParent<EnemyHealth>() != null)
            return;

        WoodCrate crate = other.GetComponentInParent<WoodCrate>();
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();

        if (other.isTrigger && crate == null && player == null)
            return;

        hasHit = true;

        if (crate != null &&
            !DamageRules.IsIndestructible(crate.gameObject))
        {
            crate.Hit(TerrainBlock.Impact.Shot,damage);
        }

        // 命中主角
        if (player != null && damage > 0 && !DamageRules.IsIndestructible(player))
        {
            player.TakeDamage(damage);

            Debug.Log("主角被子弹击中！");
        }

        // 命中后销毁子弹
        Destroy(gameObject);
    }
}
