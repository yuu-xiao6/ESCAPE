using UnityEngine;

public sealed class EstateWindow : MonoBehaviour,IInteractable {
    public EstateMover actor;
    public BuildingPanel panel;
    public bool barred;
    bool breached;
    public void Breach(){Open=breached=true;barred=false;}
    public bool Open {get;private set;}
    public string InteractionName=>"窗户";
    public string InteractionAction=>barred?"已封锁":Open?"翻窗 / S+E 关窗":"开窗";
    public Vector2 InteractionPosition=>transform.position+Vector3.up;
    public float InteractionRange=>1.55f;
    public bool IsInteractionEligible=>isActiveAndEnabled&&actor&&actor.Available;
    void OnEnable()=>InteractionManager.Register(this);
    void OnDisable()=>InteractionManager.Unregister(this);
    public bool TryInteract(){
        if(!IsInteractionEligible||Vector2.Distance(actor.transform.position,InteractionPosition)>InteractionRange)return false;
        var rb=actor.GetComponent<Rigidbody2D>();
        float dx=rb.position.x-transform.position.x;
        if(barred||Mathf.Abs(dx)<.55f||Mathf.Abs(rb.velocity.y)>.15f||Mathf.Abs(rb.position.y-transform.position.y-.77f)>.1f){
            Debug.Log("[Estate] Window unavailable "+transform.position);return false;
        }
        if(!breached&&(!Open||Input.GetKey(KeyCode.S))){
            Open=!Open; TerrainBlock.Invalidate();
            panel.barrier.enabled=!Open;
            foreach(var r in panel.parts)if(r)r.enabled=!Open;
            Debug.Log("[Estate] Window open="+Open);return true;
        }
        // Check both approaches and the opening, then cross in one physics pose.
        var c=actor.GetComponent<Collider2D>();
        var target=(Vector2)transform.position+new Vector2(-Mathf.Sign(dx)*1.05f,.77f);
        var center=target+(Vector2)c.bounds.center-rb.position;
        var size=(Vector2)c.bounds.size;
        var mid=(center+(Vector2)c.bounds.center)*.5f;
        foreach(var hit in Physics2D.OverlapBoxAll(mid,new Vector2(size.x+Mathf.Abs(target.x-rb.position.x),size.y-.04f),0)){
            if(hit.isTrigger||hit.attachedRigidbody==rb||hit.transform.IsChildOf(transform))continue;
            if(TerrainBlock.TryCell(hit,out var cell)&&cell.Source&&cell.Source.IsChildOf(transform))continue;
            Debug.Log("[Estate] Window blocked by "+hit.name);return false;
        }
        if(!System.Array.Exists(Physics2D.RaycastAll(center,Vector2.down,size.y*.5f+.12f),h=>!h.collider.isTrigger&&!h.rigidbody))return false;
        rb.velocity=Vector2.zero;rb.position=target;
        Debug.Log("[Estate] Vault "+target);return true;
    }
}
