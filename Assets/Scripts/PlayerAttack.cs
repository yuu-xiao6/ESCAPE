using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    // 攻击判定点
    public Transform attackPoint;

    // 攻击范围
    public float attackRange = 0.7f;

    // 攻击伤害
    public int attackDamage = 1;

    // 攻击冷却时间
    public float attackCooldown = 0.4f;

    // 敌人所在图层
    public LayerMask enemyLayers;

    // 新增：可破坏物体所在图层
    public LayerMask destructibleLayers;

    private float nextAttackTime;
    private float facingDirection = 1f;

    private PlayerWeapon weapon;

    void Start()
    {
        var prefab = Resources.Load<PlayerWeapon>("EscapeWeapons/Sidearm");
        if (prefab) weapon = Instantiate(prefab, transform);
        else Debug.LogError("[Weapon] Sidearm prefab missing.");
    }

    void Update()
    {
        if (attackPoint == null)
            return;

        float move = Input.GetAxisRaw("Horizontal");

        if (move != 0)
        {
            facingDirection = Mathf.Sign(move);

            attackPoint.localPosition =
                new Vector3(facingDirection, 0, 0);
        }

        bool armed = weapon && weapon.Equipped;
        if (weapon) weapon.ReadInput(facingDirection);
        if (Input.GetMouseButtonDown(armed ? 1 : 0)
            && Time.time >= nextAttackTime)
        {
            Attack();
            nextAttackTime = Time.time + attackCooldown;
        }
    }

    void Attack()
    {
        if (attackPoint == null)
            return;

        // 检测敌人
        Collider2D[] hitEnemies =
            Physics2D.OverlapCircleAll(
                attackPoint.position,
                attackRange,
                enemyLayers
            );

        HashSet<EnemyHealth> damagedEnemies =
            new HashSet<EnemyHealth>();

        foreach (Collider2D enemy in hitEnemies)
        {
            EnemyHealth enemyHealth =
                enemy.GetComponentInParent<EnemyHealth>();

            if (enemyHealth != null)
                damagedEnemies.Add(enemyHealth);
        }

        foreach (EnemyHealth enemyHealth in damagedEnemies)
        {
            if (!DamageRules.IsIndestructible(enemyHealth.gameObject))
                enemyHealth.TakeDamage(attackDamage);
        }

        // 新增：检测可破坏物体
        int destructibleMask = destructibleLayers.value != 0
            ? destructibleLayers.value
            : Physics2D.AllLayers;

        Collider2D[] hitObjects =
            Physics2D.OverlapCircleAll(
                attackPoint.position,
                attackRange,
                destructibleMask
            );

        HashSet<WoodCrate> damagedCrates =
            new HashSet<WoodCrate>();

        foreach (Collider2D obj in hitObjects)
        {
            WoodCrate crate =
                obj.GetComponentInParent<WoodCrate>();

            if (crate != null)
                damagedCrates.Add(crate);
        }

        foreach (WoodCrate crate in damagedCrates)
        {
            if (!DamageRules.IsIndestructible(crate.gameObject))
                crate.TakeDamage(attackDamage);
        }

        Debug.Log("小刀攻击！");
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null)
            return;

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            attackPoint.position,
            attackRange
        );
    }
}