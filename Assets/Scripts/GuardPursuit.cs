using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(EnemyPatrol),typeof(Rigidbody2D))]
public sealed class GuardPursuit : MonoBehaviour
{
    readonly Queue<EstateRoutes.Step> route=new Queue<EstateRoutes.Step>();
    Rigidbody2D body;
    Collider2D shape;
    EnemyPatrol patrol;
    EnemyDetection senses;
    EscapeRules rules;
    Vector2 target,planned,lastProgress;
    AudioSource foot;
    float nextStep,nextDoor,transitDeadline;
    float nextPlan,stuck,gravity;
    int revision=-1;
    GrayboxTraversal.Flight flight;
    Vector2 landing;
    EstateTransit elevator;
    public bool InCabin=>elevator!=null;
    void ExitLift(){
        if(elevator.Carries(shape))elevator.Exit();
        elevator=null;if(body){body.gravityScale=gravity;body.velocity=Vector2.zero;}revision=-1;
    }
    public bool Active {get;private set;}
    public bool Traversing=>flight!=null;
    public Vector2 Target=>target;
    void Awake(){
        foot=gameObject.AddComponent<AudioSource>();
        body=GetComponent<Rigidbody2D>();patrol=GetComponent<EnemyPatrol>();shape=GetComponent<Collider2D>();
        senses=GetComponent<EnemyDetection>();rules=EscapeRules.Current;
        if(rules&&rules.run)rules.run.GetComponent<GrayboxTraversal>().ExcludeGuard(shape);
    }
    public void Seek(Vector2 snapshot){
        target=snapshot;
        if(Active){
            if(!senses.Tracking)stuck=0;
            return;
        }
        Active=true;patrol.CancelInvestigation();patrol.enabled=false;
        lastProgress=body.position;stuck=0;revision=-1;
    }
    public void Cancel(){
        if(!Active)return;
        Active=false;route.Clear();
        if(elevator!=null)ExitLift();
        if(flight!=null){if(shape)flight.Ignore(shape,false);flight=null;if(body)body.gravityScale=gravity;}
        if(patrol)patrol.enabled=true;
    }
    void OnDisable(){Cancel();}
    void Search(){
        Cancel();patrol.BeginSearch(body.position);
        Debug.Log("[Pursuit] Search from "+body.position+" last contact "+target);
    }
    void FixedUpdate(){
        if(!rules||!rules.routesReady||!body.simulated)return;
        if(body.position.y< -2){Debug.Log("[Guard] Fell out "+name);Destroy(gameObject);return;}
        if(Time.time>=nextStep && Mathf.Abs(body.velocity.x)>.4f){
            nextStep=Time.time+rules.stepInterval;
            rules.sounds?.Play(foot,EstateSounds.Cue.Step,body.position);
        }
        if(Time.time>=nextDoor){
            nextDoor=Time.time+.12f;
            foreach(var door in rules.doors)
                if(door&&!door.Open&&(door.InteractionPosition-body.position).sqrMagnitude<1.7f)door.TryInteract();
        }
        if(!Active)return;
        if(elevator!=null){
            if(!elevator.Moving)ExitLift();
            return;
        }
        if(flight!=null){
            if(!flight.Usable){
                flight.Ignore(shape,false);flight=null;body.gravityScale=gravity;
                revision=-1;route.Clear();return;
            }
            if(Time.time>transitDeadline){
                Debug.Log("[Pursuit] Stair obstructed, released to gravity");
                Search();return;
            }
            body.MovePosition(Vector2.MoveTowards(body.position,landing,rules.pursuitSpeed*Time.fixedDeltaTime));
            if(Vector2.Distance(body.position,landing)<.06f){
                flight.Ignore(shape,false);flight=null;body.gravityScale=gravity;
                body.velocity=Vector2.zero;revision=-1;
            }
            return;
        }
        if((lastProgress-body.position).sqrMagnitude>.015f){lastProgress=body.position;stuck=0;}
        else stuck+=Time.fixedDeltaTime;
        if(stuck>1.3f&&!senses.Tracking){
            var contacts=new ContactPoint2D[16];
            int count=shape.GetContacts(contacts);
            for(int i=0;i<count;i++)Debug.Log("[Pursuit] Blocked "+contacts[i].collider.name+" "+contacts[i].normal);
            Search();return;
        }
        if(revision!=TerrainBlock.Revision || (Time.time>=nextPlan && (planned-target).sqrMagnitude>.16f)){
            planned=target;revision=TerrainBlock.Revision;nextPlan=Time.time+.2f;
            rules.routes.Plan(body.position,target,route);
        }
        while(route.Count>0){
            var step=route.Peek();
            if(step.lift){
                var stop=step.lift;var car=stop.car;
                float dxLift=stop.transform.position.x-body.position.x;
                if(Mathf.Abs(dxLift)>.16f){Walk(dxLift);return;}
                Walk(0);
                if(!car.Free||car.Floor!=stop.floor){
                    if(car.Free)car.Call(stop);
                    revision=-1;return;
                }
                if(car.Board(stop,step.point.y>body.position.y?1:-1,body)){
                    elevator=car;gravity=body.gravityScale;body.gravityScale=0;
                    Debug.Log("[Pursuit] Lift "+stop.floor);
                }else revision=-1;
                return;
            }
            if(step.stair!=null){
                flight=step.stair;landing=step.point;gravity=body.gravityScale;body.gravityScale=0;
                transitDeadline=Time.time+Vector2.Distance(body.position,landing)/rules.pursuitSpeed+2;
                flight.Ignore(shape,true);
                Debug.Log("[Pursuit] Stair "+flight.label+" to "+landing);
                return;
            }
            float dx=step.point.x-body.position.x;
            if(Mathf.Abs(dx)>.09f||step.drop&&Mathf.Abs(step.point.y-body.position.y)>.3f){
                Walk(dx);return;
            }
            route.Dequeue();
        }
        body.velocity=new Vector2(0,body.velocity.y);
        if(!senses.Tracking)Search();
    }
    void Walk(float dx){
        if(senses.Tracking&&Mathf.Abs(target.y-body.position.y)<1&&Mathf.Abs(target.x-body.position.x)<rules.standOff)dx=0;
        float speed=Mathf.Clamp(dx/Time.fixedDeltaTime,-rules.pursuitSpeed,rules.pursuitSpeed);
        body.velocity=new Vector2(speed,body.velocity.y);
        if(Mathf.Abs(speed)>.1f)patrol.Face(speed);
    }
}
