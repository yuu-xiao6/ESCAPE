using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reusable radius explosion. Damage and impulse are applied once per
/// target (compound colliders are de-duplicated) and every explosion
/// publishes a loud noise snapshot.
/// </summary>
[DefaultExecutionOrder(-900)]
public class ExplosionSystem : MonoBehaviour
{
    private static ExplosionSystem instance;

    public static event Action<Vector2, ExplosionProfile> Exploded;

    public static int TotalExplosions { get; private set; }

    [Header("Defaults")]
    public ExplosionProfile defaultProfile = new ExplosionProfile();

    [Header("Filtering")]
    public LayerMask affectedLayers = ~0;
    public bool pushRigidbodies = true;
    public bool spawnProfileEffect = true;

    public static ExplosionSystem Instance
    {
        get
        {
            if (instance != null)
                return instance;

            instance = UnityEngine.Object.FindObjectOfType<ExplosionSystem>();

            if (instance == null && Application.isPlaying)
            {
                GameObject host = new GameObject("ExplosionSystem");
                instance = host.AddComponent<ExplosionSystem>();
            }

            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            return;
        }

        instance = this;

        if (Application.isPlaying)
            DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static int Explode(Vector2 position)
    {
        return Explode(position, null, null);
    }

    public static int Explode(
        Vector2 position,
        float radius,
        int damage,
        float impulse,
        GameObject source = null)
    {
        ExplosionProfile profile = new ExplosionProfile(
            radius,
            damage,
            impulse,
            18f,
            2.5f
        );

        return Explode(position, profile, source);
    }

    public static int Explode(
        Vector2 position,
        ExplosionProfile profile,
        GameObject source = null)
    {
        ExplosionSystem system = Instance;

        if (profile == null)
        {
            profile = system != null
                ? system.defaultProfile
                : new ExplosionProfile();
        }

        if (profile == null)
            profile = new ExplosionProfile();

        int mask = system != null ? system.affectedLayers.value : ~0;

        HashSet<PlayerHealth> players = new HashSet<PlayerHealth>();
        HashSet<EnemyHealth> enemies = new HashSet<EnemyHealth>();
        HashSet<WoodCrate> crates = new HashSet<WoodCrate>();
        HashSet<Explosive> explosives = new HashSet<Explosive>();
        HashSet<Rigidbody2D> bodies = new HashSet<Rigidbody2D>();

        int blockHits=0;
        if (profile.radius > 0f)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(
                position,
                profile.radius,
                mask
            );

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];

                if (hit == null)
                    continue;

                if (profile.damage>0 && TerrainBlock.TryCell(hit,out var block) &&
                    block.Hit(TerrainBlock.Impact.Blast,profile.damage))blockHits++;
                Rigidbody2D body = hit.attachedRigidbody;

                if (body != null && !body.isKinematic)
                    bodies.Add(body);

                if (profile.damagePlayers)
                {
                    PlayerHealth player =
                        hit.GetComponentInParent<PlayerHealth>();

                    if (player != null)
                        players.Add(player);
                }

                if (profile.damageEnemies)
                {
                    EnemyHealth enemy =
                        hit.GetComponentInParent<EnemyHealth>();

                    if (enemy != null)
                        enemies.Add(enemy);
                }

                if (profile.damageCrates)
                {
                    WoodCrate crate =
                        hit.GetComponentInParent<WoodCrate>();

                    if (crate != null)
                        crates.Add(crate);
                }

                if (profile.damageExplosives)
                {
                    Explosive explosive =
                        hit.GetComponentInParent<Explosive>();

                    if (explosive != null)
                        explosives.Add(explosive);
                }
            }
        }

        if (system == null || system.pushRigidbodies)
            ApplyImpulse(position, profile, bodies);

        if(blockHits>0)Debug.Log("[Blocks] Blast at "+position+" hit "+blockHits);
        int damagedTargets = blockHits;

        foreach (PlayerHealth player in players)
        {
            if (profile.damage <= 0 || player == null || player.IsDead)
                continue;

            if (DamageRules.IsIndestructible(player.gameObject))
                continue;

            player.TakeDamage(profile.damage);
            damagedTargets++;
        }

        foreach (EnemyHealth enemy in enemies)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            if (DamageRules.IsIndestructible(enemy.gameObject))
                continue;

            enemy.TakeDamage(profile.damage);
            damagedTargets++;
        }

        foreach (WoodCrate crate in crates)
        {
            if (crate == null)
                continue;

            if (DamageRules.IsIndestructible(crate.gameObject))
                continue;

            crate.Hit(TerrainBlock.Impact.Blast,profile.damage);
            damagedTargets++;
        }

        foreach (Explosive explosive in explosives)
        {
            if (explosive == null || explosive.HasExploded)
                continue;

            if (DamageRules.IsIndestructible(explosive.gameObject))
                continue;

            explosive.TakeDamage(profile.damage);
            damagedTargets++;
        }

        if (profile.effectPrefab != null &&
            (system == null || system.spawnProfileEffect))
        {
            GameObject effect = UnityEngine.Object.Instantiate(
                profile.effectPrefab,
                position,
                Quaternion.identity
            );

            if (effect != null && profile.effectLifetime > 0f)
                UnityEngine.Object.Destroy(effect, profile.effectLifetime);
        }

        if (profile.noiseRadius > 0f)
        {
            NoiseSystem.Emit(
                position,
                profile.noiseRadius,
                profile.noiseStrength,
                NoiseKind.Explosion,
                source
            );
        }

        TotalExplosions++;

        Action<Vector2, ExplosionProfile> handlers = Exploded;

        if (handlers != null)
            handlers(position, profile);

        return damagedTargets;
    }

    private static void ApplyImpulse(
        Vector2 position,
        ExplosionProfile profile,
        HashSet<Rigidbody2D> bodies)
    {
        if (profile.impulse <= 0f)
            return;

        foreach (Rigidbody2D body in bodies)
        {
            if (body == null || body.bodyType != RigidbodyType2D.Dynamic || DamageRules.IsIndestructible(body))
                continue;

            Vector2 delta = body.worldCenterOfMass - position;

            if (delta.sqrMagnitude < 0.0001f)
                delta = Vector2.up;

            float distance = delta.magnitude;
            float falloff = 1f;

            if (profile.useDistanceFalloff && profile.radius > 0f)
            {
                falloff = Mathf.Clamp01(
                    1f - distance / profile.radius
                );
            }

            Vector2 direction = delta.normalized;
            direction.y += profile.upwardBias;
            direction.Normalize();

            body.AddForce(
                direction * (profile.impulse * falloff),
                ForceMode2D.Impulse
            );
        }
    }

    /// <summary>
    /// Small flame/puff. If a gas room contains the point, the room's
    /// threshold-gated ignition API is used instead.
    /// </summary>
    public static int ExplodeLighter(
        Vector2 position,
        GameObject source = null)
    {
        if (TryIgniteGas(position, source))
            return 1;

        ExplosionProfile profile = new ExplosionProfile();
        profile.radius = 1.2f;
        profile.damage = 0;
        profile.damagePlayers = false;
        profile.damageEnemies = false;
        profile.damageCrates = false;
        profile.damageExplosives = false;
        profile.impulse = 1.5f;
        profile.useDistanceFalloff = true;
        profile.noiseRadius = 5f;
        profile.noiseStrength = 0.5f;

        return Explode(position, profile, source);
    }

    public static int ExplodeBomb(
        Vector2 position,
        GameObject source = null)
    {
        ExplosionProfile profile = new ExplosionProfile();
        profile.radius = 3.5f;
        profile.damage = 3;
        profile.impulse = 9f;
        profile.noiseRadius = 15f;
        profile.noiseStrength = 2.2f;

        return Explode(position, profile, source);
    }

    public static int ExplodeBarrel(
        Vector2 position,
        GameObject source = null)
    {
        ExplosionProfile profile = new ExplosionProfile();
        profile.radius = 4.5f;
        profile.damage = 4;
        profile.impulse = 12f;
        profile.noiseRadius = 20f;
        profile.noiseStrength = 3f;

        return Explode(position, profile, source);
    }

    public static bool TryIgniteGas(
        Vector2 position,
        GameObject source = null)
    {
        GasRoom[] rooms = UnityEngine.Object.FindObjectsOfType<GasRoom>();
        bool ignited = false;

        for (int i = 0; i < rooms.Length; i++)
        {
            GasRoom room = rooms[i];

            if (room == null)
                continue;

            if (!room.ContainsPoint(position))
                continue;

            if (room.TryIgnite())
                ignited = true;
        }

        return ignited;
    }

    public int ExplodeAt(Vector2 position)
    {
        return Explode(position, null, gameObject);
    }

    public int ExplodeAt(Vector2 position, ExplosionProfile profile)
    {
        return Explode(position, profile, gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        Exploded = null;
        TotalExplosions = 0;
    }
}
