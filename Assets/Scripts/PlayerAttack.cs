using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    // �����ж���
    public Transform attackPoint;

    // ������Χ
    public float attackRange = 0.7f;

    // �����˺�
    public int attackDamage = 1;

    // ������ȴʱ��
    public float attackCooldown = 0.4f;

    // ��������ͼ��
    public LayerMask enemyLayers;

    // ���������ƻ���������ͼ��
    public LayerMask destructibleLayers;

    private float nextAttackTime;
    private float facingDirection = 1f;

    private PlayerWeapon weapon;
    public event Action<float> MeleeAttackStarted;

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

    bool Clear(Vector2 destination)
    {
        if(!EscapeRules.Current)return true;
        foreach(var hit in Physics2D.LinecastAll(transform.position,destination))
            if(!hit.collider.isTrigger && (hit.collider.GetComponent<TerrainBlock>() ||
                hit.collider.GetComponentInParent<BuildingPanel>()))return false;
        return true;
    }
    public static Vector2 Aim(Vector2 from,float facing)
    {
        if(EscapeRules.Current){
            if(Input.GetKey(KeyCode.LeftShift)&&Camera.main){
                Vector2 v=(Vector2)Camera.main.ScreenToWorldPoint(Input.mousePosition)-from;
                if(v.sqrMagnitude>.01f)return v.normalized;
            }
            if(Input.GetKey(KeyCode.S))return Vector2.down;
        }
        return Vector2.right*facing;
    }
    void Attack()
    {
        if (attackPoint == null)
            return;

MeleeAttackStarted?.Invoke(facingDirection);
Vector2 aim = Aim(transform.position, facingDirection);
if (EscapeRules.Current) attackPoint.position = transform.position + (Vector3)aim;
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

            if (enemyHealth != null && Clear(enemy.bounds.center))
                damagedEnemies.Add(enemyHealth);
        }

        foreach (EnemyHealth enemyHealth in damagedEnemies)
        {
            if (!DamageRules.IsIndestructible(enemyHealth.gameObject))
                enemyHealth.TakeDamage(attackDamage);
        }

        // �����������ƻ�����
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

            if (crate != null && Clear(obj.bounds.center))
                damagedCrates.Add(crate);
        }

        foreach (WoodCrate crate in damagedCrates)
        {
            if (!DamageRules.IsIndestructible(crate.gameObject))
                crate.Hit(TerrainBlock.Impact.Blade,attackDamage);
        }
        if(EscapeRules.Current){
            var run=GetComponent<EscapeRun>();
            if(run&&!run.Knife)return;
            foreach(var h in Physics2D.RaycastAll(transform.position,aim,1+attackRange)){
                if((h.collider.isTrigger&&!h.collider.GetComponent<TerrainBlock>())||h.transform==transform||h.transform.IsChildOf(transform))continue;
                if(TerrainBlock.TryCell(h.collider,out var tile))
                    {
                    tile.Hit(TerrainBlock.Impact.Blade,attackDamage);
                    if(!tile.Broken)tile.push?.Invoke(aim);
                }
                break;
            }
        }

        Debug.Log("С��������");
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