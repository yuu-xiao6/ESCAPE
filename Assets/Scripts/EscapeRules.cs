using UnityEngine;

[DefaultExecutionOrder(-500)]
public sealed class EscapeRules : MonoBehaviour
{
    [System.Serializable]
    public struct Resistance
    {
        [Min(1)] public int durability;
        [Min(0)] public int blade, shot, blast;
        public Resistance(int hp, int cut, int hit, int explosion)
        {
            durability=hp; blade=cut; shot=hit; blast=explosion;
        }
    }
    public Resistance wood=new Resistance(4,2,3,4);
    public Resistance brick=new Resistance(8,1,3,4);
    public Resistance concrete=new Resistance(12,0,3,4);
    public Resistance metal=new Resistance(15,1,2,5);
    public Resistance glass=new Resistance(2,2,4,6);
    public Resistance furniture=new Resistance(5,2,2,5);
    public Resistance For(TerrainBlock.MaterialKind kind){
        switch(kind){
            case TerrainBlock.MaterialKind.Wood:return wood;
            case TerrainBlock.MaterialKind.Brick:return brick;
            case TerrainBlock.MaterialKind.Concrete:return concrete;
            case TerrainBlock.MaterialKind.Metal:return metal;
            case TerrainBlock.MaterialKind.Glass:return glass;
            default:return furniture;
        }
    }
    [Header("Guards")]
    [Min(1)] public float sight=19, range=16;
    [Range(45,179)] public float cone=148;
    [Min(0)] public float aim=.72f, interval=1.1f, standOff=2.8f;
    [Min(.1f)] public float pursuitSpeed=4.4f, projectileSpeed=33;
    [Min(.1f)] public float spread=1.8f, movingSpread=2, rangeSpread=2.2f, walkingSpread=1;
    [System.NonSerialized] public EstateRoutes routes;
    [System.NonSerialized] public BuildingPanel[] doors;
    public bool routesReady=>routes!=null;
    [Header("Transit")]
    [Min(.5f)] public float liftSpeed=2;
    [Header("Population")]
    [Min(1)] public int maxActiveEnemies=16;
    [Min(1)] public float safeDistance=10,spawnTimeout=16,rapidMultiplier=1.45f;
    public EnemyDetection template;
    public EscapeRun run;
    [Header("Alarm")]
    [Min(.1f)] public float confirmTime=.65f,confirmGrace=1.1f,standDownAfter=9,calmAfter=18;
    [Min(1)] public int groupThreshold=2,minSupport=2,maxSupport=3;
    [Min(0)] public float minDelay=3,maxDelay=6,callCooldown=18,broadcastCooldown=4;
    [Min(1)] public float radioRadius=26,hearingDistance=32;
    [Range(0,1)] public float volume=.8f;
    [Min(.1f)] public float stepInterval=.34f;
    public EstateSounds sounds {get;private set;}
    public EstateAlert alarm {get;private set;}
    public void SetLevel(int level){
        if(AlertLevel==level)return;
        AlertLevel=level; Debug.Log("[Alarm] Level "+level);
    }
    void LateUpdate(){if(run&&run.Result==null)alarm?.Tick();}
    public int AlertLevel {get;private set;}
    public readonly System.Collections.Generic.List<EnemyDetection> guards=new System.Collections.Generic.List<EnemyDetection>();
    public static EscapeRules Current { get; private set; }
    void Awake() { Current=this;
        if(template)template.gameObject.SetActive(false); }
    void Start(){
        if(run){sounds=new EstateSounds(this);alarm=new EstateAlert(this);}
        if(gameObject.scene.name=="BlockLab")
            TerrainBlock.Build(FindObjectsOfType<BuildingModule>(),this);
    }
    void OnDestroy() { sounds?.Dispose(); if(Current==this) Current=null; }
}
