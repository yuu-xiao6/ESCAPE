using UnityEngine;

// PixelEstateLab only. The root owns the fixed footprint and the replaceable
// child owns the artwork. Bind once so every attack sees the same health pool.
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
public sealed class PixelLabFurniture : MonoBehaviour
{
    public SpriteRenderer visual;
    public TerrainBlock.MaterialKind material;
    public TerrainBlock.Cell Damage {get;private set;}

    void Start(){
        if(!EscapeRules.Current||!visual||!visual.sprite){
            Debug.LogError("[PixelFurniture] Missing rules or artwork on "+name,this);
            return;
        }
        SetSprite(visual.sprite);
        Damage=TerrainBlock.Bind(GetComponent<BoxCollider2D>(),visual,material,EscapeRules.Current,Break);
    }

    public void SetSprite(Sprite sprite){
        if(!sprite||!visual)return;
        var footprint=GetComponent<BoxCollider2D>();
        var size=sprite.bounds.size;
        var scale=new Vector3(footprint.size.x/size.x,footprint.size.y/size.y,1);
        visual.sprite=sprite;
        visual.transform.localScale=scale;
        visual.transform.localPosition=(Vector3)footprint.offset-Vector3.Scale(sprite.bounds.center,scale);
    }

    void Break(){
        // Cell.Hit has disabled the shape and renderer. Deactivating the root
        // unregisters EstatePoint and releases an occupant via its OnDisable.
        gameObject.SetActive(false);
        Debug.Log("[PixelFurniture] Removed "+name+" at "+transform.position);
    }
}
