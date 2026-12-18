using UnityEngine;
using System.Collections.Generic;
using System.Linq;

// One car per shaft. The hallway stays walkable in front of the shaft.
public sealed class EstateTransit {
    readonly Rigidbody2D car;
    readonly EstatePoint[] stops;
    readonly List<Collider2D> ignored=new List<Collider2D>();
    readonly List<BoxCollider2D> shell=new List<BoxCollider2D>();
    FixedJoint2D joint;
    AudioSource motor;
    float nextMotor;
    public bool Carries(Collider2D c)=>c&&passenger==c;
    public bool Disabled {get;private set;}
    public bool Free=>!Disabled&&!Moving&&!passenger;
    Collider2D passenger;
    Vector2 destination;
    int goal=1;
    public int Floor {get;private set;}=1;
    public bool Moving=>Floor!=goal;
    public bool Call(EstatePoint p){
        if(Disabled||Moving||passenger||p.car!=this||Floor==p.floor)return false;
        goal=p.floor;destination=p.transform.position;
        Debug.Log("[Estate] Call "+Floor+" -> "+goal);
        return true;
    }
    public EstateTransit(EstatePoint[] points){
        stops=points;
        foreach(var p in points)p.car=this;
        var door=points[0].transform.parent.Find("Lift doors").GetComponent<SpriteRenderer>();
        car=new GameObject("Estate cabin").AddComponent<Rigidbody2D>();
        if(EscapeRules.Current)motor=car.gameObject.AddComponent<AudioSource>();
        car.bodyType=RigidbodyType2D.Kinematic;
        car.position=destination=points.First(p=>p.floor==1).transform.position;
        Frame(door,0,-.84f,2.56f,.14f);
        Frame(door,0,2.2f,2.56f,.14f);
        foreach(int side in new[]{-1,1})Frame(door,side*1.22f,.68f,.12f,3);
    }
    void Frame(SpriteRenderer source,float x,float y,float w,float h){
        var g=new GameObject("Cabin frame");
        g.transform.SetParent(car.transform,false);
        g.transform.localPosition=new Vector3(x,y);
        g.transform.localScale=new Vector3(w,h,1);
        var r=g.AddComponent<SpriteRenderer>();r.sprite=source.sprite;r.sharedMaterial=source.sharedMaterial;
        r.sortingOrder=-6;r.color=new Color(.96f,.72f,.36f);
        var box=g.AddComponent<BoxCollider2D>();box.size=Vector2.one;
        box.enabled=false;shell.Add(box);
        if(EscapeRules.Current){
            box.enabled=true;box.isTrigger=true;
            TerrainBlock.Bind(box,r,TerrainBlock.MaterialKind.Metal,EscapeRules.Current,Disable);
        }
    }
    public bool Inside(EstatePoint p,Collider2D c){
        var b=c.bounds;var center=car.position;
        return !Disabled && !Moving && !passenger && Vector2.Distance(center,p.transform.position)<.01f &&
            Mathf.Abs(b.center.x-center.x)+b.extents.x<1.13f &&
            Mathf.Abs(b.min.y-center.y+.77f)<.11f && b.max.y<center.y+2.1f;
    }
    public bool Board(EstatePoint p,int step,Rigidbody2D rb){
        var next=stops.FirstOrDefault(s=>s.floor==p.floor+step);
        var c=rb.GetComponent<Collider2D>();
        if(!next||!Inside(p,c))return false;
        if(EscapeRules.Current && !EscapeRules.Current.routes.Supported(next.transform.position))return false;
        goal=next.floor;destination=next.transform.position;
        passenger=c;
        // Only bypass the horizontal hallway slabs crossed in the rear lane.
        foreach(var slab in Physics2D.OverlapBoxAll((destination+car.position)*.5f,new Vector2(2.5f,9),0)){
            if(slab.isTrigger||slab.attachedRigidbody||slab.bounds.size.y>.65f||Physics2D.GetIgnoreCollision(c,slab))continue;
            Physics2D.IgnoreCollision(c,slab);ignored.Add(slab);
        }
        foreach(var b in shell){b.isTrigger=false;b.enabled=true;}
        joint=rb.gameObject.AddComponent<FixedJoint2D>();joint.connectedBody=car;
        joint.autoConfigureConnectedAnchor=false;
        joint.connectedAnchor=rb.position-car.position;
        joint.enableCollision=true;
        Debug.Log("[Estate] Cabin "+p.floor+" -> "+next.floor);
        return true;
    }
    public void Disable(){
        if(Disabled)return;
        Disabled=true;goal=Floor;
        if(motor)motor.Stop();
        car.velocity=Vector2.zero;
        var rider=passenger?passenger.GetComponent<EstateMover>():null;
        if(rider)rider.Release();else Exit();
        foreach(var stop in stops)stop.enabled=false;
        TerrainBlock.Invalidate();
        Debug.Log("[Estate] Cabin disabled, released passenger at "+car.position);
    }
    public void Tick(EstateMover actor){
        if(!Moving)return;
        if(Vector2.Distance(car.position,destination)>.002f){
            float speed=passenger?5:30;
            var rules=EscapeRules.Current;
            if(rules){
                speed=rules.liftSpeed;
                if(Time.time>=nextMotor){nextMotor=Time.time+1;rules.sounds?.Play(motor,EstateSounds.Cue.Motor,car.position);}
            }
            car.MovePosition(Vector2.MoveTowards(car.position,destination,speed*Time.fixedDeltaTime));
        }else{ Floor=goal;Debug.Log("[Estate] Arrived "+Floor);if(motor)motor.Stop();
            if(passenger&&passenger.attachedRigidbody==actor.GetComponent<Rigidbody2D>())actor.Release();
            else Exit(); }
    }
    public void Exit(){
        if(joint){joint.enabled=false;Object.Destroy(joint);}
        foreach(var b in shell)if(b){
            b.isTrigger=true;
            b.enabled=TerrainBlock.TryCell(b,out var cell)&&!cell.Broken;
        }
        foreach(var slab in ignored)if(slab&&passenger)Physics2D.IgnoreCollision(passenger,slab,false);
        ignored.Clear();passenger=null;
    }
}

public sealed class EstateCable {
    readonly EstatePoint point;
    readonly Transform[] pieces=new Transform[32];
    readonly List<Transform> laundry=new List<Transform>();
    float load,velocity,contact;
    public EstateCable(EstatePoint p,SpriteRenderer[] art){
        point=p;p.cable=this;
        var center=p.transform.position;
        bool Near(SpriteRenderer s)=>Mathf.Abs(s.transform.position.y-center.y)<.6f&&Mathf.Abs(s.transform.position.x-center.x)<7;
        var source=art.First(s=>s.name=="Laundry cable"&&Near(s));
        foreach(var s in art)if(s.name=="Laundry"&&Near(s))laundry.Add(s.transform);
        source.enabled=false;
        // Balcony edges are 12 units apart. Posts stand 1 unit inboard.
        p.halfWidth=7f;
        for(int i=0;i<34;i++){
            var r=Object.Instantiate(source,p.transform);r.enabled=true;
            if(i<32)pieces[i]=r.transform;
            else{
                r.transform.localPosition=new Vector3(i==32?-7f:7f,-1.175f);
                r.transform.localScale=new Vector3(.13f,2.4f,1);
            }
        }
        var trigger=p.GetComponent<BoxCollider2D>();
        trigger.size=new Vector2(14,1.2f);trigger.offset=Vector2.down*.44f;
        if(EscapeRules.Current){
            TerrainBlock.Bind(trigger,pieces[0].GetComponent<SpriteRenderer>(),TerrainBlock.MaterialKind.Furniture,
                EscapeRules.Current,()=>{
                    p.enabled=false;
                    foreach(var part in p.GetComponentsInChildren<SpriteRenderer>())part.enabled=false;
                    foreach(var cloth in laundry)cloth.gameObject.SetActive(false);
                    Debug.Log("[Estate] Cable broken at "+center);
                });
        }
        Draw();
    }
    public float Height(float x){
        float t=(x-point.transform.position.x)/point.halfWidth;
        return point.transform.position.y-Mathf.Max(0,1-t*t)*(.65f+load*Mathf.Exp(-Mathf.Abs(t-contact)*3));
    }
    public void Tick(){
        if(!point.enabled)return;
        bool held=point.actor.active==point;
        if(!held&&load==0)return;
        if(held)contact=(point.actor.transform.position.x-point.transform.position.x)/point.halfWidth;
        load=Mathf.SmoothDamp(load,held?.34f:0,ref velocity,.13f);
        if(!held&&load<.001f)load=velocity=0;
        Draw();
    }
    void Draw(){
        float left=point.transform.position.x-point.halfWidth;
        float dx=2*point.halfWidth/pieces.Length;
        for(int i=0;i<pieces.Length;i++){
            float x=left+i*dx,y=Height(x),dy=Height(x+dx)-y;
            var t=pieces[i];t.position=new Vector3(x+dx/2,y+dy/2);
            t.localScale=new Vector3(Mathf.Sqrt(dx*dx+dy*dy)+.01f,.065f,1);
            t.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
        }
        foreach(var t in laundry)t.position=new Vector3(t.position.x,Height(t.position.x)-.42f);
    }
}
