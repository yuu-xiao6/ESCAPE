using UnityEngine;

public sealed class BuildingPanel : MonoBehaviour,IInteractable
{
    public BoxCollider2D barrier;
    public SpriteRenderer[] parts;
    public bool window;
    public void Breach(){
        Open=true;
        foreach(var r in parts)if(r)r.enabled=false;
        var exterior=GetComponent<EstateWindow>();
        if(exterior)exterior.Breach();
        enabled=false;
        Debug.Log("[Building] Breached "+transform.position);
    }
    public bool Open {get;private set;}
    public string InteractionName => window?"窗户":"门";
    public string InteractionAction => Open?"关闭":"打开";
    public float InteractionRange => 1.65f;
    public Vector2 InteractionPosition => transform.TransformPoint(new Vector3(0,window?1.5f:1,0));
    public bool IsInteractionEligible => isActiveAndEnabled && barrier;
    void OnEnable()=>InteractionManager.Register(this);
    void OnDisable()=>InteractionManager.Unregister(this);
    public bool TryInteract(){
        if(!IsInteractionEligible)return false;
        if(Open){
            var t=barrier.transform;
            var size=Vector2.Scale(barrier.size,new Vector2(Mathf.Abs(t.lossyScale.x),Mathf.Abs(t.lossyScale.y)));
            foreach(var hit in Physics2D.OverlapBoxAll(t.TransformPoint(barrier.offset),size,t.eulerAngles.z)){
                if(!hit.isTrigger && hit.attachedRigidbody && hit.attachedRigidbody.bodyType==RigidbodyType2D.Dynamic){
                    Debug.Log("[Building] Closing blocked by "+hit.name);
                    return false;
                }
            }
        }
        Open=!Open;
        TerrainBlock.Invalidate();
        barrier.enabled=!Open;
        foreach(var r in parts)if(r)r.enabled=!Open;
        Debug.Log("[Building] "+name+(Open?" opened":" closed"));
        return true;
    }
}
