using UnityEngine;

public sealed class WeaponPickup : MonoBehaviour, IInteractable
{
    public float range = 1.65f;
    public int rounds = -1, reserve;
    bool consumed;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    Collider2D shape;
    public string InteractionName => "手枪";
    public string InteractionAction => "拾取";
    public Vector2 InteractionPosition => transform.position;
    public float InteractionRange => range;
    PlayerWeapon Wearer {
        get {
            var manager = InteractionManager.Instance;
            return manager && manager.Player ? manager.Player.GetComponentInChildren<PlayerWeapon>() : null;
        }
    }
    public bool IsInteractionEligible {
        get {
            var gun = Wearer;
            if (consumed || !gun || !gun.CanTake) return false;
            int count = shape.GetContacts(contacts);
            for (int i=0; i<count; i++) if (contacts[i].normal.y > .5f) return true;
            return false;
        }
    }
    void Awake() {
        shape = GetComponent<Collider2D>();
        foreach (var actor in FindObjectsOfType<EnemyHealth>()) Ignore(actor);
        foreach (var actor in FindObjectsOfType<PlayerHealth>()) Ignore(actor);
    }
    void Ignore(Component actor) {
        foreach (var c in actor.GetComponentsInChildren<Collider2D>())
            Physics2D.IgnoreCollision(shape,c);
    }
    void OnEnable() => InteractionManager.Register(this);
    void OnDisable() => InteractionManager.Unregister(this);
    public bool TryInteract() {
        var gun = Wearer;
        if (!IsInteractionEligible || Vector2.Distance(gun.transform.position,transform.position)>range) {
            Debug.Log("[Weapon] Pickup refused: unavailable or out of reach.");
            return false;
        }
        consumed = true;
        gun.Equip(rounds,reserve);
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }
    public static bool Spawn(Vector3 position, Vector2 direction, PlayerWeapon gun) {
        var prefab = Resources.Load<WeaponPickup>("EscapeWeapons/GroundSidearm");
        if (!prefab) { Debug.LogError("[Weapon] Missing drop prefab."); return false; }
        var item = Instantiate(prefab, position, Quaternion.identity);
        if (gun) { item.rounds=gun.Rounds; item.reserve=gun.Reserve; }
        item.GetComponent<Rigidbody2D>().velocity = direction * 1.35f + Vector2.up * 1.8f;
        Debug.Log("[Weapon] Dropped " + (gun ? "by player" : "on death") + " at " + position);
        return true;
    }
}
