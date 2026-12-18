using System.Collections;
using System.Linq;
using UnityEngine;
using O=UnityEngine.Object;

public static partial class EscapeChecks
{
    static IEnumerator DamageTest(){
        EmptyLevel();
        var rules=EscapeRules.Current;
        var batches=O.FindObjectsOfType<TerrainBlock>();
        var cells=batches.SelectMany(b=>b.Cells).ToArray();
        var regions=batches.Where(b=>b.GetComponent<MeshFilter>()).ToArray();
        Check(regions.Length*4<cells.Count(c=>c.Deck),"batched mesh count "+regions.Length);
        Check(cells.Select(c=>c.Material).Distinct().Count()==6,"six materials");
        var watch=System.Diagnostics.Stopwatch.StartNew();
        int frames=0;
        while(frames<120){yield return null;frames++;}
        watch.Stop();
        Debug.Log($"[DamagePerf] {cells.Length} cells, 120 headless frames {watch.ElapsedMilliseconds} ms");
        var moved=false;
        foreach(var prop in cells.Where(c=>c.Shape.name=="Wardrobe")){
            if(EstateDamage.Push(prop.Position,Vector2.right)){moved=true;break;}
        }
        Check(moved,"push furniture");
        var spot=O.FindObjectsOfType<EstatePoint>().First(p=>p.kind==EstatePoint.Kind.Hide&&Vector2.Distance(p.transform.position,body.position)<1.24f);
        Check(spot.TryInteract()&&actor.Hidden,"hide before destruction");
        foreach(var c in cells.Where(c=>c.Shape.isTrigger&&Vector2.Distance(c.Position,body.position)<3))
            c.Hit(TerrainBlock.Impact.Blast,20);
        Check(!actor.Hidden&&!spot.enabled&&body.gravityScale>0,"hide destroyed and actor released");
        var alternate=stairs.flights.First(f=>Vector2.Distance(f.bottom,new Vector2(11,36))<.1f);
        var path=new System.Collections.Generic.Queue<EstateRoutes.Step>();
        var middle=cells.Where(c=>c.Shape.name=="Riser"&&Vector2.Distance(c.Shape.transform.parent.position,alternate.bottom)<.1f)
            .OrderBy(c=>Mathf.Abs(c.Position.x-15)).First();
        middle.Hit(TerrainBlock.Impact.Blast,20);
        Check(!alternate.Usable&&alternate.Span(.1f,out _,out var edge)&&edge<5&&alternate.Span(7.9f,out _,out _),"intact portions kept");
        Check(rules.routes.Plan(alternate.bottom,alternate.top,path)&&path.Any(s=>s.lift)&&!path.Any(s=>s.stair==alternate),"lift bypasses broken stair");
        var low=Lift(1);
        Place(body,23,6.77f);yield return new WaitForSeconds(.5f);
        Check(actor.Enter(low,false),"enter damaged lift test");
        yield return new WaitForSeconds(.6f);
        var frame=cells.First(c=>c.Shape.name=="Cabin frame"&&c.Position.x<30);
        frame.Hit(TerrainBlock.Impact.Blast,20);
        Check(low.car.Disabled&&!low.car.Moving&&!actor.active&&body.gravityScale>0&&!low.TryInteract(),"lift damage releases rider");
        yield return new WaitForSeconds(1);
        Check(Mathf.Abs(body.position.y-6.77f)<.2f,"landed after cabin damage "+body.position);
        var flight=stairs.flights.First(f=>Vector2.Distance(f.bottom,new Vector2(11,12))<.1f);
        Place(body,11,12.77f);yield return new WaitForSeconds(.25f);
        Check(stairs.TryInteract(),"enter damaged stairs test");
        var tread=cells.OrderBy(c=>Vector2.Distance(c.Position,flight.bottom)).First(c=>c.Shape.name=="Riser"&&Vector2.Distance(c.Shape.transform.parent.position,flight.bottom)<.1f);
        tread.Hit(TerrainBlock.Impact.Blast,20);
        yield return new WaitForSeconds(.3f);
        Check(!stairs.OnStairs&&!flight.Usable&&!tread.Shape.enabled,"broken stairs release");
        var window=O.FindObjectsOfType<EstateWindow>().First(w=>Vector2.Distance(w.transform.position,new Vector2(36,24))<.1f);
        Place(body,34.95f,24.77f);yield return new WaitForSeconds(.4f);
        Check(TerrainBlock.TryCell(window.panel.barrier,out var pane)&&pane.Hit(TerrainBlock.Impact.Blade,2)&&pane.Broken,"glass shattered");
        Check(window.TryInteract()&&body.position.x>36,"cross broken window");
        var wall=cells.First(c=>c.Source&&c.Source.name=="Solid"&&c.Position.y>8);
        var other=cells.First(c=>c.Source&&c.Source.name=="Solid"&&c.Position.y>8&&Vector2.Distance(c.Position,wall.Position)>5);
        var playerRound=O.Instantiate(rules.template.bulletPrefab,(Vector3)(other.Position-Vector2.right*.75f),Quaternion.identity).GetComponent<EnemyBullet>();
        playerRound.InitializePlayer(Vector2.right,null,20);
        yield return new WaitForSeconds(.12f);
        Check(other.Broken,"player shot wall");
        var a=wall.Position-Vector2.right*.75f;
        var b=wall.Position+Vector2.right*.75f;
        Check(!guard.HasLineOfSight(a,b),"opaque wall");
        var bullet=O.Instantiate(rules.template.bulletPrefab,(Vector3)a,Quaternion.identity).GetComponent<EnemyBullet>();
        bullet.damage=20;bullet.Initialize(Vector2.right,null);
        yield return new WaitForSeconds(.12f);
        Check(wall.Broken&&!wall.Shape.enabled&&guard.HasLineOfSight(a,b),"enemy bullet opens sight line");
        foreach(var c in cells.Where(c=>c.Deck&&!c.Broken).GroupBy(c=>c.Source.parent.GetComponent<BuildingModule>().kind).Select(g=>g.First())){
            var shot=O.Instantiate(rules.template.bulletPrefab,(Vector3)(c.Position+Vector2.up*.48f),Quaternion.identity).GetComponent<EnemyBullet>();
            shot.InitializePlayer(Vector2.down,null,20);
            yield return new WaitForSeconds(.12f);
            Check(c.Broken,"player shot "+c.Source.parent.name);
        }
        Check(cells.Any(c=>c.Source&&c.Source.parent.name=="Ceiling"&&c.Broken),"ceiling verified");
        var cable=O.FindObjectsOfType<EstatePoint>().First(p=>p.kind==EstatePoint.Kind.Line);
        Check(TerrainBlock.TryCell(cable.GetComponent<BoxCollider2D>(),out var rope)&&rope.Hit(TerrainBlock.Impact.Blast,20)&&!cable.enabled,"line disabled");
        var sample=cells.Where(c=>c.Deck&&!c.Broken).Take(128).ToArray();
        watch.Restart();
        foreach(var c in sample)c.Hit(TerrainBlock.Impact.Blast,20);
        watch.Stop();
        Debug.Log($"[DamagePerf] {sample.Length} breaks {watch.Elapsed.TotalMilliseconds:F2} ms");
        Check(sample.All(c=>!c.Shape.enabled&&!rules.routes.Supported(c.Position)),"support invalidation");
        Check(O.FindObjectOfType<GrayboxExit>().isActiveAndEnabled,"exit active");
    }
}
