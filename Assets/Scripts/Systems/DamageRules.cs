using UnityEngine;

/// <summary>
/// Shared damage filters so melee, bullets and explosions all agree on
/// which objects may be hurt. Indestructible props always win.
/// </summary>
public static class DamageRules
{
    public static bool IsIndestructible(GameObject target)
    {
        if (target == null)
            return false;

        if (target.tag == "Indestructible")
            return true;

        if (target.GetComponentInParent<Indestructible>() != null)
            return true;

        WoodCrate crate = target.GetComponentInParent<WoodCrate>();

        if (crate != null && crate.IsIndestructible)
            return true;

        return false;
    }

    public static bool IsIndestructible(Component target)
    {
        if (target == null)
            return false;

        return IsIndestructible(target.gameObject);
    }

    public static bool TryDamageCrate(
        Collider2D collider,
        int damage,
        GameObject source = null)
    {
        if (collider == null || damage <= 0)
            return false;

        WoodCrate crate = collider.GetComponentInParent<WoodCrate>();

        if (crate == null)
            return false;

        if (IsIndestructible(crate.gameObject))
            return false;

        return crate.Hit(TerrainBlock.Impact.Shot,damage);
    }
}
