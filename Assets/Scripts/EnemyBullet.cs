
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

        rb.velocity = direction * bulletSpeed;

        float angle = Mathf.Atan2(
            direction.y, direction.x
        ) * Mathf.Rad2Deg;

        transform.rotation =
            Quaternion.Euler(0, 0, angle);
    }

    // 子弹命中检测
    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit)
            return;

        // 忽略发射者
        if (owner != null &&
            (other.transform == owner ||
            other.transform.IsChildOf(owner)))
            return;

        // 忽略其他敌人和触发器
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
            crate.TakeDamage(damage);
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
