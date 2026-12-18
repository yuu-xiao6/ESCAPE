// ESCAPE
using UnityEngine;
public class EstatePoint : MonoBehaviour,IInteractable {
    public enum Kind { Hide, Lift, AC, Line }
    public Kind kind;
    public int floor;
    public EstateTransit car;
    public EstateCable cable;
    public float halfWidth;
    public EstateMover actor;
    public string InteractionName=>name;
    public string InteractionAction=>kind==Kind.Lift&&car!=null?(car.Moving?"运行中":car.Floor!=floor?"召梯":floor==8?"S+E 下行":floor==1?"上行":"上行 / S+E 下行"):kind==Kind.Hide?(actor.active==this?"离开":"躲藏"):(floor==8?"按住 S 下行":floor==1?"上行":"上行 / 按住 S 下行");
    public Vector2 InteractionPosition=>transform.position;
    public float InteractionRange=>1.25f;
    public bool IsInteractionEligible=>isActiveAndEnabled&&actor && (kind!=Kind.Lift || car!=null && !car.Moving && (car.Floor!=floor || car.Inside(this,actor.GetComponent<Collider2D>()))) && (actor.Available||actor.active==this&&actor.Hidden);
    void OnEnable(){if(kind!=Kind.Line)InteractionManager.Register(this);}
    void OnDisable(){InteractionManager.Unregister(this);if(actor&&actor.active==this)actor.Release();}
    public bool TryInteract(){
        if(!IsInteractionEligible)return false;
        if(actor.active==this){actor.Release();return true;}
        if(kind==Kind.Lift&&car.Floor!=floor)
            return Vector2.Distance(actor.transform.position,InteractionPosition)<=InteractionRange&&car.Call(this);
        return actor.Enter(this);
    }
    void OnTriggerStay2D(Collider2D c){
        if(kind==Kind.Line&&actor&&c.attachedRigidbody==actor.GetComponent<Rigidbody2D>())actor.Enter(this);
    }
}
