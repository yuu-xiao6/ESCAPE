using UnityEngine;

public sealed class PlayerWeapon : MonoBehaviour
{
    [Min(1)] public int capacity=10, damage=1;
    [Min(0)] public int initialReserve=30;
    [Min(.05f)] public float interval=.25f, reloadSeconds=1.3f;
    [Min(0)] public float noiseRadius=12;
    public EnemyBullet bullet;
    public Transform display, muzzle;
    public SpriteRenderer flash;
    public AudioSource sound;
    public bool Equipped {get; private set;}
    public int Rounds {get; private set;}
    public int Reserve {get; private set;}
    public bool Reloading {get; private set;}
    public bool Ready => health && !health.IsDown && !health.IsDead;
    PlayerHealth health;
    float nextShot, finish, flashEnd;
    int droppedFrame=-1;
    public bool CanTake => Ready && !Equipped && droppedFrame!=Time.frameCount;
    Vector2 direction=Vector2.right;
    void Awake() {
        health=GetComponentInParent<PlayerHealth>();
        display.gameObject.SetActive(false);
        flash.enabled=false;
        Debug.Log("[Weapon] Unarmed. Left click: melee.");
    }
    void State(string message) => Debug.Log($"[Weapon] {message} | ammo {Rounds}/{Reserve}");
    internal void Equip(int rounds,int reserve) {
        Rounds=rounds<0 ? capacity : rounds;
        Reserve=rounds<0 ? initialReserve : reserve;
        Equipped=true;
        display.gameObject.SetActive(true);
        State("E pickup: equipped. LMB fire, RMB melee, R reload, H drop");
    }
    public void ReadInput(float facing) {
        direction=PlayerAttack.Aim(health.transform.position,facing);
        display.localScale=new Vector3(facing,1,1);
        if(!Equipped) return;
        if(Input.GetKeyDown(KeyCode.H)) { Drop(); return; }
        if(Input.GetKeyDown(KeyCode.R)) Reload();
        if(Input.GetMouseButtonDown(0)) Fire();
    }
    void Update() {
        if(flash.enabled && Time.time>=flashEnd) flash.enabled=false;
        if(!Equipped) return;
        if(!Ready) {
            if(Reloading) State("Reload cancelled: player incapacitated");
            Reloading=false;
            display.gameObject.SetActive(false);
            return;
        }
        if(Reloading && Time.time>=finish) {
            int n=Mathf.Min(capacity-Rounds,Reserve);
            Rounds+=n;
            Reserve-=n;
            Reloading=false;
            State("Reload complete");
        }
    }
    bool Fail(string reason) { State("Rejected: "+reason); return false; }
    public bool Reload() {
        if(!Equipped || !Ready) return Fail("unarmed or incapacitated");
        if(Reloading) return Fail("already reloading");
        if(Rounds>=capacity || Reserve<=0) return Fail("full magazine or no reserve");
        Reloading=true;
        finish=Time.time+reloadSeconds;
        State("R reload started");
        return true;
    }
    public bool Fire() {
        if(!Equipped || !Ready) return Fail("unarmed or incapacitated");
        if(Reloading) return Fail("reloading");
        if(Rounds<=0) return Fail("empty");
        if(Time.time<nextShot) return Fail("cooldown");
        if(!bullet) return Fail("missing bullet");
        var origin=EscapeRules.Current ? health.transform.position+(Vector3)direction*.55f : muzzle.position;
        var shot=Instantiate(bullet,origin,Quaternion.identity);
        shot.InitializePlayer(direction,health.transform,damage);
        Rounds--;
        nextShot=Time.time+interval;
        flash.enabled=true;
        flashEnd=Time.time+.055f;
        sound.PlayOneShot(sound.clip);
        NoiseSystem.Emit(muzzle.position,noiseRadius,1f,health.gameObject);
        State("LMB fired "+direction);
        return true;
    }
    public bool Drop() {
        if(!Ready || !Equipped) return Fail("cannot drop");
        if(!WeaponPickup.Spawn(transform.position,direction,this)) return false;
        droppedFrame=Time.frameCount;
        Equipped=Reloading=flash.enabled=false;
        display.gameObject.SetActive(false);
        State("H dropped: unarmed");
        return true;
    }
}
