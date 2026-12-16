using UnityEngine;

// Horizontal decks are behind the foreground stair lane. Only the active
// flight supplies a physical surface; ordinary walking passes behind it.
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerController))]
public class GrayboxTraversal : MonoBehaviour, IInteractable
{
    [System.Serializable] public class Flight {
        public string label;
        public Vector2 bottom, top;
        public Collider2D upperDeck;
        [System.NonSerialized] public Collider2D[] upperTiles;
        public void Ignore(Collider2D shape,bool ignore){
            if(upperTiles==null){
                if(upperDeck)Physics2D.IgnoreCollision(shape,upperDeck,ignore);
                return;
            }
            foreach(var c in upperTiles)if(c&&c.enabled)Physics2D.IgnoreCollision(shape,c,ignore);
        }
    }
    public Flight[] flights;
    public float speed=5f;
    public bool OnStairs => lane!=null;
    public void SyncDeck(float height){if(!OnStairs)FloorY=height;}
    public float FloorY {get;private set;} = 6;
    public string Hint => OnStairs ? "A / D   LEFT / RIGHT     S   DOWN     W / SPACE   JUMP" : "";
    public string InteractionName => "";
    public string InteractionAction => OnStairs ? "退出楼梯" : "使用楼梯";
    public float InteractionRange => 1.65f;
    public Vector2 InteractionPosition => OnStairs ? body.position : Entrance(out _,out var pos)!=null ? pos : body.position;
    public bool IsInteractionEligible => health && !health.IsDown && !health.IsDead &&
        (OnStairs ? !jumping && Grounded() && (aligning || AtLanding()) :
         walk.enabled && Grounded() && Entrance(out _,out _)!=null);

    Rigidbody2D body;
    Collider2D shape;
    PlayerController walk;
    PlayerHealth health;
    Flight lane;
    EdgeCollider2D surface;
    readonly ContactPoint2D[] contacts=new ContactPoint2D[16];
    bool aligning,fromTop,jumping,requested,departed;
    int input,lastMotion;
    float side,length,alignX;
    float Along => (body.position.x-lane.bottom.x)*side;
    void Awake(){
        body=GetComponent<Rigidbody2D>();shape=GetComponent<Collider2D>();
        walk=GetComponent<PlayerController>();health=GetComponent<PlayerHealth>();
        var track=new GameObject("Active stair collision");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(track,gameObject.scene);
        surface=track.AddComponent<EdgeCollider2D>();
        surface.enabled=false;
    }
    public void ExcludeGuard(Collider2D c){
        if(c&&surface&&surface.enabled)Physics2D.IgnoreCollision(c,surface);
    }
    void OnEnable()=>InteractionManager.Register(this);
    void OnDisable(){
        InteractionManager.Unregister(this);
        if(OnStairs && body && surface) Leave();
    }
    void OnDestroy(){if(surface)Destroy(surface.gameObject);}
    Flight Entrance(out bool top,out Vector2 point){
        top=false;point=default;
        foreach(var f in flights){
            top=Mathf.Abs(FloorY-f.top.y)<.1f;
            point=top?f.top:f.bottom;
            if(Mathf.Abs(body.position.x-point.x)<.92f &&
               Mathf.Abs(shape.bounds.min.y-point.y)<.09f && Mathf.Abs(body.velocity.y)<.2f)return f;
        }
        return null;
    }
    bool Grounded(){
        int n=shape.GetContacts(contacts);
        for(int i=0;i<n;i++)if(contacts[i].normal.y>.5f)return true;
        return false;
    }
    bool AtLanding()=>Along<=-.42f || Along>=length+.42f;
    public bool TryInteract(){
        if(!IsInteractionEligible)return false;
        if(OnStairs){Leave();return true;}
        lane=Entrance(out fromTop,out var end);
        side=Mathf.Sign(lane.top.x-lane.bottom.x);
        length=Mathf.Abs(lane.top.x-lane.bottom.x);
        // Approach on the real deck first, so the box never starts embedded.
        alignX=end.x+(fromTop?side:-side)*(shape.bounds.extents.x+.06f);
        walk.enabled=false;
        aligning=true;departed=jumping=requested=false;
        lastMotion=input=0;
        Debug.Log("[Graybox] Enter "+lane.label);
        return true;
    }
    void Update(){
        if(!OnStairs)return;
        ReadKeys(Input.GetKey(KeyCode.D),
            Input.GetKey(KeyCode.S),Input.GetKey(KeyCode.A),PlayerController.JumpPressed);
    }
    void ReadKeys(bool d,bool s,bool a,bool jump){
        // Convert screen direction to signed travel along the active slope.
        int horizontal=(d?1:0)-(a?1:0);
        input=s ? -1 : horizontal*(int)side;
        if(jump&&!jumping&&(aligning||Grounded()))requested=true;
    }
    void FixedUpdate(){
        if(!OnStairs)return;
        if(aligning){
            float delta=alignX-body.position.x;
            if(Mathf.Abs(delta)>.012f){
                body.velocity=new Vector2(Mathf.Clamp(delta/Time.fixedDeltaTime,-speed,speed),body.velocity.y);
                return;
            }
            aligning=false;
            var tail=Vector2.right*side*5;
            surface.points=new[]{lane.bottom-tail,lane.bottom,lane.top,lane.top+tail};
            surface.enabled=true;
            if(EscapeRules.Current)foreach(var g in EscapeRules.Current.guards)if(g)ExcludeGuard(g.GetComponent<Collider2D>());
            lane.Ignore(shape,true);
            body.velocity=Vector2.zero;
            return;
        }
        float u=Along;
        FloorY=Mathf.Lerp(lane.bottom.y,lane.top.y,u/length);
        bool ground=Grounded() && (!jumping || body.velocity.y<=speed*.6f+.2f);
        if(ground&&jumping){
            jumping=false;
            Debug.Log("[Graybox] Land "+lane.label+" "+body.position);
        }
        if(u>.05f&&u<length-.05f)departed=true;
        if(ground&&AtLanding()&&(departed||(u<0?input<0:input>0))){
            Leave();return;
        }
        if(input!=lastMotion){
            lastMotion=input;
            Debug.Log("[Graybox] "+lane.label+(input>0?" up":input<0?" down":" stop"));
        }
        Vector2 tangent=(lane.top-lane.bottom).normalized;
        if(ground&&requested){
            requested=false;jumping=true;
            body.velocity=new Vector2(input*speed*tangent.x,walk.jumpForce);
            Debug.Log("[Graybox] Jump "+lane.label);
            return;
        }
        if(!ground){
            body.velocity=new Vector2(input*speed*tangent.x,body.velocity.y);
            return;
        }
        // Cancel only the tangential gravity step while supported. Physics
        // supplies the contact normal; airborne gravity remains unchanged.
        bool slope=u> -shape.bounds.extents.x && u<length-shape.bounds.extents.x;
        Vector2 axis=slope?tangent:Vector2.right*side;
        float drift=Vector2.Dot(Physics2D.gravity*body.gravityScale,axis)*Time.fixedDeltaTime;
        body.velocity=axis*(input*speed-drift);
    }
    void Leave(){
        if(!aligning){
            surface.enabled=false;
            lane.Ignore(shape,false);
            FloorY=Along>length*.5f?lane.top.y:lane.bottom.y;
        }
        body.velocity=Vector2.zero;
        walk.enabled=!health.IsDown&&!health.IsDead;
        Debug.Log("[Graybox] Leave "+lane.label+" floor "+FloorY);
        lane=null;
    }
}
