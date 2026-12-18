using UnityEngine;
using System.Collections;
using System.Linq;
using System.Reflection;
using O=UnityEngine.Object;

public static partial class EscapeChecks
{
    static EstateMover actor;
    static Rigidbody2D body;
    static GrayboxTraversal stairs;
    static EnemyDetection guard;
    static void Place(Rigidbody2D rb,float x,float y){
        rb.velocity=Vector2.zero;rb.position=new Vector2(x,y);rb.transform.position=rb.position;
        Physics2D.SyncTransforms();
    }
    static void Quiet(){
        foreach(var e in O.FindObjectsOfType<EnemyDetection>())e.gameObject.SetActive(false);
    }
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static partial void Extra(string stage,ref IEnumerator test){
        if(stage=="lab")return;
        actor=O.FindObjectOfType<EstateMover>();body=actor.GetComponent<Rigidbody2D>();
        stairs=actor.GetComponent<GrayboxTraversal>();guard=O.FindObjectOfType<EnemyDetection>();
        switch(stage){
            case "ai":test=AI();break;
            case "spawn":test=Spawn();break;
            case "alarm":test=Alarm();break;
            case "lift":test=LiftTest();break;
            case "compat":test=Compat();break;
            case "flank":test=Play(true);break;
            case "play":test=Play();break;
            case "damage":test=DamageTest();break;
            case "terrain": test=Terrain();break;
        }
    }
    static IEnumerator AI(){
        foreach(var sp in O.FindObjectsOfType<EnemySpawner>())sp.enabled=false;
        actor.GetComponent<PlayerController>().enableMovementNoise=false;
        guard.hearNoise=false;
        var rb=guard.GetComponent<Rigidbody2D>();
        foreach(var g in O.FindObjectsOfType<EnemyDetection>())if(g!=guard)g.gameObject.SetActive(false);
        var rules=EscapeRules.Current;
        var patrol=guard.GetComponent<EnemyPatrol>();patrol.moveSpeed=0;patrol.patrolDistance=500;
        Place(body,4,30.77f);Place(rb,12,30.77f);patrol.Face(-1);
        yield return new WaitForSeconds(.2f);
        Check(!guard.Tracking&&!guard.HasLineOfSightToPlayer(),"closed door blocks vision");
        Place(body,10,30.77f);patrol.Face(1);
        yield return new WaitForSeconds(.15f);
        Check(!guard.Tracking,"rear approach facing="+patrol.Facing+" guard="+rb.position+" player="+body.position);
        Place(body,24,30.77f);yield return new WaitForSeconds(.12f);
        Check(guard.Tracking&&rb.velocity.x>0,"long sight and pursuit");
        Place(body,4,30.77f);
        yield return new WaitForSeconds(.12f);
        var chase=guard.GetComponent<GuardPursuit>();
        Check(!guard.Tracking&&chase.Target.x>23,"lost contact snapshot "+chase.Target);
        chase.Cancel();
        Place(rb,10.5f,12.77f);Place(body,3,30.77f);guard.Assist(new Vector2(21,18.77f));
        yield return new WaitForSeconds(4);
        Check(Mathf.Abs(rb.position.y-18.77f)<.2f,"guard uses stairs "+rb.position);
        var route=new System.Collections.Generic.Queue<EstateRoutes.Step>();
        Vector2 p=new Vector2(15.5f,18.77f),q=p+Vector2.down*6;
        Check(rules.routes.Plan(p+Vector2.left,q,route)&&route.Any(t=>t.stair!=null),"route before breach");
        var support=Physics2D.OverlapPointAll(p-Vector2.up).First(c=>c.GetComponent<TerrainBlock>());
        if(TerrainBlock.TryCell(support,out var slab))slab.Hit(TerrainBlock.Impact.Blast,4);
        Check(rules.routes.Plan(p+Vector2.left,q,route)&&route.Peek().drop,"route after breach");
        Place(rb,14.5f,18.77f);guard.Assist(q);yield return new WaitForSeconds(2);
        Check(Mathf.Abs(rb.position.y-12.77f)<.15f,"guard drops through breach "+rb.position);
    }
    static IEnumerator Terrain(){
        EmptyLevel();
        var tiles=O.FindObjectsOfType<TerrainBlock>().SelectMany(b=>b.Cells).ToArray();
        Check(tiles.Length>1500&&stairs.flights.Length==21,"level tiles "+tiles.Length+" stairs "+stairs.flights.Length);
        var stack=Physics2D.OverlapPointAll(new Vector2(14.5f,5.8f)).Where(c=>!c.isTrigger).ToArray();
        Check(stack.Length==1&&stack[0].GetComponent<TerrainBlock>(),"single ground support");
        Place(body,19,18.77f);yield return new WaitForSeconds(.2f);
        Check(stairs.TryInteract(),"enter");
        var key=typeof(GrayboxTraversal).GetMethod("ReadKeys",Flags);
        float end=Time.time+5;
        while(stairs.OnStairs&&Time.time<end){
            key.Invoke(stairs,new object[]{false,true,false,false});yield return null;
        }
        Check(!stairs.OnStairs&&Mathf.Abs(body.position.y-12.77f)<.15f,"stair descent "+body.position);
        Place(body,15,12.77f);yield return new WaitForSeconds(.2f);
        foreach(var b in tiles)if(b.Deck&&Mathf.Abs(b.Position.y-11.82f)<.1f&&Mathf.Abs(b.Position.x-15)<1)
            b.Hit(TerrainBlock.Impact.Blast,3);
        yield return new WaitForSeconds(1.5f);
        Check(Mathf.Abs(body.position.y-6.77f)<.15f,"player through breach "+body.position);
    }
}
