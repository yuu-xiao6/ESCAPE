
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    // 最大生命值
    public int maxHealth = 1;
    public bool dropWeapon = true;
    [Range(0f,1f)] public float weaponDropChance = 1f;

    // 当前生命值
    private int currentHealth;

    // Current state exposed for damage systems and AI.
    public bool IsDead { get { return currentHealth <= 0; } }
    public int CurrentHealth { get { return currentHealth; } }

    void Awake()
    {
        currentHealth = maxHealth;
    }

    // 受到伤害
    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0 || damage <= 0)
            return;

        currentHealth -= damage;

        Debug.Log("敌人受到伤害，剩余生命值：" + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // 敌人死亡
    void Die()
    {
        Debug.Log("敌人已死亡！");
        Debug.Log("[Weapon] Enemy died: " + name);
        if (dropWeapon && weaponDropChance > 0f &&
            (weaponDropChance >= 1f || Random.value < weaponDropChance))
            WeaponPickup.Spawn(transform.position, Vector2.right, null);
        else Debug.Log("[Weapon] Death drop skipped by configuration or roll.");
        Destroy(gameObject);
    }
}
