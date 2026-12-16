using UnityEngine;
using System.Collections;
using System.Linq;
using O=UnityEngine.Object;

public static partial class EscapeChecks
{
    static void EmptyLevel(){
        foreach(var p in O.FindObjectsOfType<EnemySpawner>())p.enabled=false;
        Quiet();
    }
    static EstatePoint Lift(int floor)=>O.FindObjectsOfType<EstatePoint>().First(p=>p.kind==EstatePoint.Kind.Lift&&p.floor==floor&&p.transform.position.x<30);
    static IEnumerator LiftTest(){
        EmptyLevel();
        var low=Lift(1);var high=Lift(2);
        var car=low.car;
        Place(body,23,6.77f);yield return new WaitForSeconds(.4f);
        Check(car.Floor==1&&actor.Enter(low,false),"board up "+body.position);
        float start=Time.time;
        while(actor.active&&Time.time-start<6)yield return null;
        float up=Time.time-start;
        Check(car.Floor==2&&!actor.active&&Mathf.Abs(body.position.y-12.77f)<.15f,"up "+body.position+" seconds="+up);
        Place(body,20,12.77f);yield return new WaitForSeconds(.7f);
        Check(!car.Moving&&car.Floor==2&&!body.GetComponent<FixedJoint2D>(),"parked, unbound");
        Place(body,23,12.77f);yield return new WaitForSeconds(.25f);
        Check(actor.Enter(high,true),"board down");
        start=Time.time;while(actor.active&&Time.time-start<6)yield return null;
        Check(car.Floor==1&&Mathf.Abs(body.position.y-6.77f)<.15f&&Mathf.Abs((Time.time-start)-up)<.25f,"down "+body.position+" time="+(Time.time-start));
        Check(car.Call(high),"empty call");
        yield return new WaitForSeconds(4.5f);
        Check(car.Floor==2&&Mathf.Abs(body.position.y-6.77f)<.15f,"empty arrival");
        Check(up>2.9f&&up<3.25f,"slow uniform speed");
        Place(body,3,30.77f);
        guard.gameObject.SetActive(true);guard.hearNoise=false;
        var rb=guard.GetComponent<Rigidbody2D>();
        Place(rb,23.5f,12.77f);guard.Assist(new Vector2(23.5f,6.77f));
        yield return new WaitForSeconds(.6f);
        Check(guard.GetComponent<GuardPursuit>().InCabin,"enemy boards");
        yield return new WaitForSeconds(3.3f);
        Check(!car.Moving&&car.Floor==1&&Mathf.Abs(rb.position.y-6.77f)<.15f,"enemy off "+rb.position);
    }
}
