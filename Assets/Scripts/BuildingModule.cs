using UnityEngine;
using UnityEngine.Rendering;

// An optional receiver can be added to a module in a future destruction pass.
public interface IBuildingDamageReceiver
{
    void OnBuildingDamage(int amount, Vector2 hit, GameObject source);
}

[DisallowMultipleComponent, RequireComponent(typeof(SortingGroup))]
public sealed class BuildingModule : MonoBehaviour
{
    public enum Kind { Floor, Wall, Wall_Door, Wall_Window, Door, Window, Stair, Balcony, Ceiling, Pillar }
    public Kind kind;
    public BoxCollider2D deck;
    public Transform bottom, top;
    public bool IsDeck => kind==Kind.Floor || kind==Kind.Balcony || kind==Kind.Ceiling;
    public bool ValidStair {
        get {
            if (!top || !bottom) return false;
            Vector2 v=top.position-bottom.position;
            return v.y>1 && Mathf.Abs(v.x)>1 && v.y<=Mathf.Abs(v.x);
        }
    }
    void OnDrawGizmosSelected(){
        if(kind!=Kind.Stair || !top || !bottom)return;
        Gizmos.color=ValidStair?Color.green:Color.red;
        Gizmos.DrawLine(bottom.position,top.position);
        Gizmos.DrawWireSphere(bottom.position,.32f);
        Gizmos.DrawWireSphere(top.position,.32f);
    }
}
