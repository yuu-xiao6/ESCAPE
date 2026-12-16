using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemySpawner : MonoBehaviour
{
    public enum Mode { Fixed, Triggered }
    public enum Condition { GameStart, Area, Floor, Alert, Reinforcement, GroupEliminated, Manual, Opening }
    public enum Role { Patrol, Rapid, Sentry }
    public enum Initial { Patrol, Search, Hold }
    public Mode mode=Mode.Triggered;
    public Condition trigger=Condition.Manual;
    public Role type;
    public EnemyDetection enemyPrefab;
    public Initial initial;
    public bool faceLeft;
    [Min(1)] public int count=1;
    [Min(0)] public float interval=.65f, delay, patrolRange=3;
    public bool repeat;
    [Min(1)] public int waveLimit=1;
    public Vector2 areaOffset,areaSize=new Vector2(6,4);
    [Range(1,8)] public int floor=1;
    [Range(0,2)] public int alertLevel=2;
    public EnemySpawner previous;
    public int Waves {get;private set;}
    public bool Pending=>remaining>0;
    public bool Available=>isActiveAndEnabled&&!Pending&&(Waves==0||repeat&&Waves<waveLimit);
    public bool Cleared=>Waves>0&&!Pending&&members.TrueForAll(g=>!g);
    readonly List<EnemyDetection> members=new List<EnemyDetection>();
    int remaining,groupSeen;
    float due,expires;
    bool latched,started;
    Vector2? destination;
    EscapeRules rules;
    public bool Rescue=>mode==Mode.Triggered&&trigger==Condition.Reinforcement;
    void Start(){
        rules=EscapeRules.Current;
        if(!rules||!rules.template){Debug.LogWarning("[Spawns] Missing director or template: "+name);enabled=false;return;}
        if(mode==Mode.Fixed||trigger==Condition.GameStart)Trigger();
    }
    public void Trigger(){Queue(count,delay,null);}
    public bool Queue(int amount,float seconds,Vector2? report){
        if(!Available||amount<1)return false;
        remaining=amount;destination=report;started=false;
        due=Time.time+Mathf.Max(0,seconds);expires=due+(EscapeRules.Current?EscapeRules.Current.spawnTimeout:12);
        Debug.Log($"[Spawns] {name} queued {amount} delay={seconds:F1}");
        return true;
    }
    void OnDisable(){remaining=0;}
    void Update(){
        if(!rules||!rules.run||rules.run.Result!=null)return;
        Vector2 player=rules.run.transform.position;
        if(mode==Mode.Triggered&&trigger!=Condition.Manual&&trigger!=Condition.GameStart&&!Rescue){
            var diff=player-(Vector2)transform.position-areaOffset;
            bool match=trigger==Condition.Area?Mathf.Abs(diff.x)<=areaSize.x/2&&Mathf.Abs(diff.y)<=areaSize.y/2:
                trigger==Condition.Floor?Mathf.Abs(player.y-(6*floor+.77f))<.45f:
                trigger==Condition.Alert?rules.AlertLevel==alertLevel:
                trigger==Condition.GroupEliminated?previous&&previous.Cleared&&previous.Waves>groupSeen:
                trigger==Condition.Opening&&(rules.run.Read||rules.run.Knife||player.x>8||player.y<28);
            if(match&&!latched&&Available){
                if(trigger==Condition.GroupEliminated)groupSeen=previous.Waves;
                Trigger();
            }
            latched=match;
        }
        if(!Pending||Time.time<due)return;
        if(Time.time>expires){
            Debug.Log("[Spawns] Cancelled blocked or full entrance "+name);
            remaining=0;return;
        }
        if(!Safe()){
            due=Time.time+.2f;return;
        }
        var source=enemyPrefab?enemyPrefab:rules.template;
        var g=Instantiate(source,transform.position,Quaternion.identity);
        g.name=name;
        g.player=rules.run.transform;
        var patrol=g.GetComponent<EnemyPatrol>();
        patrol.patrolDistance=patrolRange;
        patrol.Face(faceLeft?-1:1);
        if(type==Role.Rapid)patrol.moveSpeed*=rules.rapidMultiplier;
        if(type==Role.Sentry||initial==Initial.Hold)patrol.moveSpeed=0;
        if(!started){started=true;Waves++;members.RemoveAll(e=>!e);}
        members.Add(g);
        if(destination.HasValue)g.initialReport=destination;
        else if(initial==Initial.Search)g.initialReport=(Vector2)transform.position+Vector2.right*(faceLeft?-1:1)*patrolRange;
        g.gameObject.SetActive(true);
        remaining--;due=Time.time+interval;expires=due+rules.spawnTimeout;
        Debug.Log($"[Spawns] {name} {type} wave={Waves} active={rules.guards.Count}");
    }
    public bool Safe(){
        if(!rules||!rules.routesReady||rules.guards.Count>=rules.maxActiveEnemies||!rules.routes.Supported(transform.position))return false;
        var cam=Camera.main;
        if(!cam||Mathf.Abs(transform.position.y-(Mathf.Round((transform.position.y-.77f)/6)*6+.77f))>.24f)return false;
        var v=cam.WorldToViewportPoint(transform.position);
        if(v.x>-.1f&&v.x<1.1f&&v.y>-.15f&&v.y<1.15f)return false;
        if(Vector2.Distance(rules.run.transform.position,transform.position)<rules.safeDistance)return false;
        foreach(var c in Physics2D.OverlapBoxAll(transform.position,new Vector2(.84f,1.44f),0))
            if(!c.isTrigger)return false;
        return true;
    }
    [ContextMenu("Trigger in Play Mode")]
    void TriggerNow(){if(Application.isPlaying)Trigger();}
    void OnDrawGizmos(){
        Gizmos.color=mode==Mode.Fixed?Color.cyan:Rescue?new Color(1,.35f,.2f):Color.yellow;
        var p=transform.position;
        Gizmos.DrawWireCube(p,new Vector3(.8f,1.5f,.1f));
        Gizmos.DrawLine(p,p+Vector3.right*(faceLeft?-1:1));
        Gizmos.DrawSphere(p,.15f);
        Gizmos.DrawLine(p-Vector3.right*patrolRange-Vector3.up*.7f,p+Vector3.right*patrolRange-Vector3.up*.7f);
        if(mode==Mode.Triggered&&trigger==Condition.Area)Gizmos.DrawWireCube(p+(Vector3)areaOffset,areaSize);
    }
}
