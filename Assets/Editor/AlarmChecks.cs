using UnityEngine;
using System.Collections;
using System.Linq;
using O=UnityEngine.Object;
public static partial class EscapeChecks
{
    static IEnumerator Alarm(){
        var r=EscapeRules.Current;
        var list=O.FindObjectsOfType<EnemySpawner>();
        var rescue=list.Where(t=>t.Rescue).ToArray();
        foreach(var p in list)if(!p.Rescue)p.enabled=false;
        var g=r.guards.First();var ally=r.guards.Last();
        var patrol=g.GetComponent<EnemyPatrol>();
        actor.GetComponent<PlayerController>().enableMovementNoise=false;
        Place(body,14,30.77f);
        Place(g.GetComponent<Rigidbody2D>(),12,30.77f);
        Place(ally.GetComponent<Rigidbody2D>(),11,24.77f);
        patrol.Face(1);g.bulletPrefab=null;ally.bulletPrefab=null;
        r.groupThreshold=3;r.minDelay=3;r.maxDelay=3;r.minSupport=r.maxSupport=2;
        yield return new WaitForSeconds(.18f);
        Check(g.Tracking&&r.AlertLevel==1&&ally.GetComponent<GuardPursuit>().Active,"frontal contact and nearby assist");
        yield return new WaitForSeconds(.65f);
        Check(r.AlertLevel==2&&rescue.Count(t=>t.Pending)==1,"escalation and single radio call");
        yield return new WaitForSeconds(1.6f);
        Check(r.guards.Count==2,"no early response");
        yield return new WaitForSeconds(1.9f);
        Check(r.guards.Count==4&&rescue.Sum(t=>t.Waves)==1,"two dispatched guards "+r.guards.Count);
        foreach(var e in r.guards)e.bulletPrefab=null;
        Quiet();
        r.standDownAfter=.15f;r.calmAfter=.35f;r.confirmGrace=.1f;
        yield return new WaitForSeconds(.5f);
        Check(r.AlertLevel==0,"calm");
        r.confirmGrace=1.1f;r.calmAfter=18;
        g.gameObject.SetActive(true);ally.gameObject.SetActive(true);
        Place(g.GetComponent<Rigidbody2D>(),12,30.77f);patrol.Face(1);
        r.groupThreshold=1;
        yield return new WaitForSeconds(.35f);
        Check(r.AlertLevel==2&&r.guards.Count==2&&!rescue.Any(p=>p.Pending),"cooldown");
        foreach(var p in rescue)p.enabled=false;
        r.minDelay=r.maxDelay=0;
        var isolated=new EstateAlert(r);
        isolated.Confirm(g,body.position);isolated.Tick();
        yield return new WaitForSeconds(.3f);
        Check(r.guards.Count==2,"no entrance no spawn");
    }
}
