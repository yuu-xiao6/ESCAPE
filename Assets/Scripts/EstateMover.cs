// ESCAPE
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

// Optional adapter. Ordinary walking and stair physics retain ownership until entry.
public class EstateMover : MonoBehaviour {
    public EstatePoint active {get;private set;}
    public bool Hidden => active && active.kind==EstatePoint.Kind.Hide;
    public bool Riding => active && active.kind==EstatePoint.Kind.Line;
    Rigidbody2D body;
    PlayerController walk;
    PlayerHealth health;
    GrayboxTraversal stairs;
    readonly List<SpriteRenderer> concealed=new List<SpriteRenderer>();
    readonly List<Behaviour> paused=new List<Behaviour>();
    float gravity,speed,unlock;
    RigidbodyConstraints2D savedConstraints;
    float slideInput;
    Vector2 target;
    public bool Available => isActiveAndEnabled && !active && walk && walk.enabled && !stairs.OnStairs && !health.IsDown && !health.IsDead;
    void Awake(){
        body=GetComponent<Rigidbody2D>();walk=GetComponent<PlayerController>();
        health=GetComponent<PlayerHealth>();stairs=GetComponent<GrayboxTraversal>();
    }
    readonly List<EstateTransit> cars=new List<EstateTransit>();
    readonly List<EstateCable> lines=new List<EstateCable>();
    EnemyDetection reserveB,reserveC;
    EscapeRun run;
    EnemyDetection[] waveA,waveB,waveC;
    EnemyDetection[] patrols;
    BuildingPanel[] entrances;
    void Start(){
        var points=FindObjectsOfType<EstatePoint>().Where(p=>p.actor==this).ToArray();
        var art=FindObjectsOfType<SpriteRenderer>();
        foreach(var group in points.Where(p=>p.kind==EstatePoint.Kind.Lift).GroupBy(p=>p.transform.root))
            cars.Add(new EstateTransit(group.ToArray()));
        if(EscapeRules.Current&&GetComponent<EscapeRun>())EstateDamage.Furnish(art,points);
        foreach(var p in points.Where(p=>p.kind==EstatePoint.Kind.Line))lines.Add(new EstateCable(p,art));
        if(!GetComponent<EscapeRun>()&&(gameObject.scene.name!="Level01_Estate"&&!gameObject.scene.name.StartsWith("Level01_Estate_II"))||cars.Count!=3)return;
        if(EscapeRules.Current&&EscapeRules.Current.template)return;
        var original=FindObjectOfType<EnemyDetection>();
        if(!original)return;
        original.transform.position=new Vector3(17,19);
        original.GetComponent<Rigidbody2D>().position=new Vector2(17,19);
        original.GetComponent<EnemyPatrol>().patrolDistance=6;
        original.detectionRange=9;
        EnemyDetection Guard(string label,float x,bool ready,int floor=1){
            var g=Instantiate(original,new Vector3(x,6*floor+1),Quaternion.identity);
            g.name=label;g.gameObject.SetActive(ready);
            g.GetComponent<EnemyPatrol>().patrolDistance=3;
            return g;
        }
        var entrance=Guard("A1 entrance",2,true);
        reserveB=Guard("B1 entrance",90,false);
        reserveC=Guard("C1 entrance",146,false);
        patrols=new[]{original,entrance,reserveB,reserveC};
        run=GetComponent<EscapeRun>();
        if(run){
            waveA=new[]{Guard("A2 landing",19,false,2),Guard("A1 yard",31,false)};
            waveB=new[]{Guard("B1 lobby",62,false),Guard("B4 laundry",73,false,4),Guard("B7 landing",79,false,7)};
            waveC=new[]{Guard("C1 lobby",119,false),Guard("C5 laundry",131,false,5)};
            patrols=patrols.Concat(waveA).Concat(waveB).Concat(waveC).ToArray();
            Debug.Log("[Estate] Patrol roster "+patrols.Length+" / initially active 2");
        }
        entrances=FindObjectsOfType<BuildingPanel>().Where(d=>!d.window&&(run||d.InteractionPosition.y<20)).ToArray();
        Debug.Log("[Estate] A3 and A1 patrol active");
    }
    void Dispatch(ref EnemyDetection guard,float threshold){
        if(!guard||body.position.x<threshold)return;
        var v=Camera.main.WorldToViewportPoint(guard.transform.position);
        if(v.x>-.08f&&v.x<1.08f&&v.y>-.15f&&v.y<1.15f)return;
        guard.gameObject.SetActive(true);
        guard.GetComponent<EnemyPatrol>().BeginSearch(guard.transform.position+Vector3.right*4);
        Debug.Log("[Estate] Search "+guard.name);
        guard=null;
    }
    void LateUpdate(){
        foreach(var line in lines)line.Tick();
        if(patrols!=null&&!EscapeRules.Current){
            foreach(var g in patrols){
                if(!g||!g.isActiveAndEnabled)continue;
                // Detection suspends patrol on visual contact. Close distance only on this deck.
                var patrol=g.GetComponent<EnemyPatrol>();
                if(!patrol.enabled&&!health.IsDown&&!health.IsDead&&!Hidden&&
                    Mathf.Abs(g.transform.position.y-body.position.y)<.8f&&
                    Vector2.Distance(g.transform.position,body.position)<=g.detectionRange&&g.HasLineOfSightToPlayer()){
                    float dx=body.position.x-g.transform.position.x;
                    var enemyBody=g.GetComponent<Rigidbody2D>();
                    if(Mathf.Abs(dx)>3.5f&&enemyBody.simulated)
                        enemyBody.velocity=new Vector2(Mathf.Sign(dx)*patrol.moveSpeed,enemyBody.velocity.y);
                }
                foreach(var d in entrances){
                    if(d&&!d.Open&&Vector2.Distance(g.transform.position,d.InteractionPosition)<1.35f)d.TryInteract();
                }
            }
        }
        if(run){
            // Commit each wave once. Offscreen checks still apply after backtracking.
            if(run.Read||run.Knife||body.position.x>8||body.position.y<28)alarmA=true;
            if(body.position.x>=32)alarmB=true;
            if(body.position.x>=88)alarmC=true;
            if(alarmA)Deploy(waveA);
            if(alarmB){Deploy(waveB);Dispatch(ref reserveB,float.NegativeInfinity);}
            if(alarmC){Deploy(waveC);Dispatch(ref reserveC,float.NegativeInfinity);}
        }else{
            Dispatch(ref reserveB,40);Dispatch(ref reserveC,98);
        }
    }
    bool alarmA,alarmB,alarmC;
    void Deploy(EnemyDetection[] team){
        for(int i=0;i<team.Length;i++)Dispatch(ref team[i],float.NegativeInfinity);
    }
    void Pause(Behaviour b){if(b&&b.enabled){paused.Add(b);b.enabled=false;}}
    public bool Enter(EstatePoint p){
        return Enter(p,Input.GetKey(KeyCode.S));
    }
    public bool Enter(EstatePoint p,bool down){
        if(!p || p.actor!=this || !p.isActiveAndEnabled)return false;
        if(!Available || Time.time<unlock)return false;
        Vector2 pos=p.transform.position;
        if(p.kind==EstatePoint.Kind.Line){
            if(p.cable==null || Mathf.Abs(body.position.y-p.cable.Height(body.position.x))>.93f || Mathf.Abs(body.position.x-pos.x)>p.halfWidth)return false;
            speed=body.velocity.x;
        }else{
            if(Vector2.Distance(pos,body.position)>p.InteractionRange||Mathf.Abs(body.velocity.y)>.2f)return false;
            if(p.kind!=EstatePoint.Kind.Hide){
                int step=down?-1:1;
                if(p.floor+step<1||p.floor+step>8)return false;
                if(p.kind==EstatePoint.Kind.Lift && (p.car==null||!p.car.Board(p,step,body)))return false;
                target=pos+Vector2.up*(6*step);
            }
        }
        active=p;gravity=body.gravityScale;body.gravityScale=0;body.velocity=Vector2.zero;
        Pause(walk);Pause(GetComponent<PlayerAttack>());Pause(GetComponent<Lighter>());
        savedConstraints=body.constraints;
        if(Hidden){
            body.constraints|=RigidbodyConstraints2D.FreezePositionX;
            // Leave enabled under weapon control so a muzzle flash can expire while hidden.
            foreach(var sprite in GetComponentsInChildren<SpriteRenderer>(true)){
                if(sprite.forceRenderingOff)continue;
                sprite.forceRenderingOff=true;
                concealed.Add(sprite);
            }
            Debug.Log("[Estate] Concealed sprites: "+concealed.Count);
        }
        else if(p.kind!=EstatePoint.Kind.Lift)GetComponent<Collider2D>().isTrigger=true;
        Debug.Log("[Estate] Enter "+p.name);
        return true;
    }
    public void Release(bool jump=false){
        if(!active)return;
        foreach(var sprite in concealed)if(sprite)sprite.forceRenderingOff=false;
        concealed.Clear();
        active.car?.Exit();
        body.constraints=savedConstraints;
        GetComponent<Collider2D>().isTrigger=false;body.gravityScale=gravity;
        body.velocity=jump?new Vector2(speed,walk.jumpForce):Vector2.zero;
        foreach(var b in paused)if(b&&!health.IsDown&&!health.IsDead)b.enabled=true;
        paused.Clear();Debug.Log("[Estate] Leave "+active.name+" jump="+jump);
        active=null;unlock=Time.time+.35f;
    }
    void OnDisable(){Release();}
    float nextPush;
    void Update(){
        if(EscapeRules.Current&&Available&&Input.GetKey(KeyCode.V)&&Time.time>=nextPush){
            float axis=Input.GetAxisRaw("Horizontal");
            if(axis!=0){
                nextPush=Time.time+.2f;
                EstateDamage.Push(body.position,Vector2.right*Mathf.Sign(axis));
            }
        }
        if(!active)return;
        if(health.IsDown||health.IsDead){Release();return;}
        if(Riding){
            slideInput=Input.GetAxisRaw("Horizontal");
            if(PlayerController.JumpPressed)Release(true);
        }
    }
    void FixedUpdate(){
        foreach(var car in cars)car.Tick(this);
        if(!stairs.OnStairs){
            var space=EscapeRules.Current?EscapeRules.Current.routes?.Space:null;
            stairs.SyncDeck(space?.DeckAt(body.position)??Mathf.Round((body.position.y-.77f)/6)*6);
        }
        if(!active||Hidden||active.car!=null)return;
        if(Riding){
            Slide(slideInput);
        }else{
            body.position=Vector2.MoveTowards(body.position,target,5*Time.fixedDeltaTime);
            if(Vector2.Distance(body.position,target)<.001f)Release();
        }
    }
    void Slide(float input){
            speed=Mathf.MoveTowards(speed,input*9,Time.fixedDeltaTime*14);
            Vector2 mid=active.transform.position;
            float x=body.position.x+speed*Time.fixedDeltaTime;
            body.position=new Vector2(x,active.cable.Height(x)-.65f);
            if(Mathf.Abs(x-mid.x)>=active.halfWidth)Release();
    }
}
