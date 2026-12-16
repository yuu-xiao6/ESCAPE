using UnityEngine;
using System.Collections;
using System.Linq;
using O=UnityEngine.Object;

public static partial class EscapeChecks
{
    static IEnumerator Spawn(){
        var r=EscapeRules.Current;
        var points=O.FindObjectsOfType<EnemySpawner>();
        Check(points.Length==23&&r.guards.Count==2,"23 points / two fixed guards "+r.guards.Count);
        var p=points.First(t=>t.Rescue);
        p.transform.position=body.position;
        p.Trigger();yield return new WaitForSeconds(.4f);
        Check(p.Pending&&p.Waves==0,"visible spawn deferred");
        p.transform.position=new Vector2(68,12.77f);
        r.maxActiveEnemies=2;yield return new WaitForSeconds(.4f);
        Check(r.guards.Count==2&&p.Pending,"population cap");
        r.maxActiveEnemies=3;yield return new WaitForSeconds(.5f);
        Check(p.Waves==1&&r.guards.Count==3,"manual release");
        var next=points.First(t=>t.Rescue&&t!=p);
        next.trigger=EnemySpawner.Condition.GroupEliminated;next.previous=p;
        O.Destroy(r.guards.Last().gameObject);
        yield return new WaitForSeconds(.5f);
        Check(next.Waves==1,"group elimination");
        r.maxActiveEnemies=16;
        var marker=points.First(t=>t.Rescue&&t!=p);
        marker.trigger=EnemySpawner.Condition.Floor;marker.floor=5;
        yield return new WaitForSeconds(.5f);
        Check(marker.Waves==1,"floor");
        var alert=points.First(t=>t.Rescue&&t!=p);
        alert.trigger=EnemySpawner.Condition.Alert;alert.alertLevel=1;r.alarm.Heard();
        yield return new WaitForSeconds(.45f);
        Check(alert.Waves==1,"alert");
        p.transform.position=new Vector2(73.5f,12.77f);p.Trigger();
        yield return new WaitForSeconds(1.5f);
        Check(p.Waves==2&&!p.Available,"repeat cap");
        Place(body,42,6.77f);
        yield return new WaitForSeconds(.5f);
        Check(points.Any(t=>t.trigger==EnemySpawner.Condition.Area&&t.Waves==1),"area");
    }
}
