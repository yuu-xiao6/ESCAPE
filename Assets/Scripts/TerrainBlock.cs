using UnityEngine;
using System.Collections.Generic;

public sealed class TerrainBlock : MonoBehaviour
{
    public enum MaterialKind { Wood, Brick, Concrete }
    public enum Impact { Blade, Shot, Blast }
    public MaterialKind Material { get; private set; }
    public int Health { get; private set; }
    public bool Broken => Health==0;
    public bool Damaged => !Broken && Health<resistance.durability;
    public static int Revision { get; private set; }
    public static void Invalidate(){Revision++;}
    public BoxCollider2D Shape { get; private set; }
    EscapeRules.Resistance resistance;
    SpriteRenderer face;
    BuildingPanel panel;
    Color original;
    public bool Deck { get; private set; }

    public bool Hit(Impact kind,int power)
    {
        if(Broken || power<=0 || DamageRules.IsIndestructible(this))return false;
        int scale=kind==Impact.Blade?resistance.blade:kind==Impact.Shot?resistance.shot:resistance.blast;
        if(scale<=0)return false;
        Health=Mathf.Max(0,Health-scale*power);
        if(Broken){
            Shape.enabled=false;
            if(panel)panel.Breach();
            face.enabled=false;
            Revision++;
            Dust();
        }else face.color=Color.Lerp(Color.black,original,.35f+.65f*Health/resistance.durability);
        if(kind!=Impact.Blast)Debug.Log($"[Blocks] {kind} {Material} {transform.position} hp={Health}");
        return true;
    }

    // A shared, bounded pool. No per-block Update or fragment rigidbodies.
    static ParticleSystem dust;
    void Dust()
    {
        if(!dust){
            dust=new GameObject("Block debris").AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.maxParticles=64; main.startLifetime=.32f; main.startSize=.11f;
            main.simulationSpace=ParticleSystemSimulationSpace.World; main.gravityModifier=1.3f;
            var emission=dust.emission; emission.enabled=false;
            var shape=dust.shape; shape.enabled=false;
            var r=dust.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial=face.sharedMaterial; r.sortingOrder=20;
            dust.Play();
        }
        for(int i=0;i<4;i++)dust.Emit(new ParticleSystem.EmitParams{
            position=transform.position,velocity=new Vector3(Random.Range(-2f,2f),Random.Range(.6f,3f)),startColor=original
        },1);
    }

    public static List<TerrainBlock> Build(IEnumerable<BuildingModule> modules,EscapeRules rules)
    {
        var blocks=new List<TerrainBlock>();
        var occupied=new HashSet<Vector2Int>();
        int duplicate=0;
        foreach(var m in modules){
            if(m.kind==BuildingModule.Kind.Stair)continue;
            var panel=m.GetComponent<BuildingPanel>();
            if(panel && panel.barrier && !DamageRules.IsIndestructible(panel.barrier)){
                var barrier=panel.barrier;
                var b=barrier.gameObject.AddComponent<TerrainBlock>();
                b.Material=MaterialKind.Wood;b.resistance=rules.wood;b.Health=Mathf.Max(1,rules.wood.durability);
                b.Shape=barrier;b.panel=panel;b.face=barrier.GetComponent<SpriteRenderer>();
                b.original=b.face.color;blocks.Add(b);
            }
            foreach(var box in m.GetComponentsInChildren<BoxCollider2D>()){
                if(box.isTrigger||!box.enabled||box.attachedRigidbody||panel&&box==panel.barrier||
                    DamageRules.IsIndestructible(box))continue;
                if(box!=m.deck && box.name!="Solid" && box.name!="Lintel" && box.name!="Sill")continue;
                var art=box.GetComponent<SpriteRenderer>();
                if(!art||!art.sprite)continue;
                var bounds=box.bounds;
                bool horizontal=box==m.deck;
                var type=horizontal?(m.kind==BuildingModule.Kind.Balcony?MaterialKind.Wood:MaterialKind.Concrete):
                    box.name=="Sill"?MaterialKind.Wood:MaterialKind.Brick;
                int n=Mathf.Max(1,Mathf.CeilToInt((horizontal?bounds.size.x:bounds.size.y)-.001f));
                var size=bounds.size;
                if(horizontal)size.x/=n;else size.y/=n;
                var step=horizontal?Vector3.right*size.x:Vector3.up*size.y;
                art.enabled=false;box.enabled=false;
                var trim=m.transform.Find(horizontal?"Trim":"Stripe");
                if(trim)trim.gameObject.SetActive(false);
                for(int i=0;i<n;i++){
                    var center=bounds.center+step*(i-(n-1)*.5f);
                    var key=Vector2Int.RoundToInt((Vector2)center*100);
                    if(!occupied.Add(key)){duplicate++;continue;}
                    var go=new GameObject("Tile "+type){layer=box.gameObject.layer};
                    go.transform.SetParent(m.transform,false);
                    go.transform.position=center;
                    var visual=new GameObject("Face");
                    visual.transform.SetParent(go.transform,false);
                    visual.transform.localScale=new Vector3(size.x/art.sprite.bounds.size.x,size.y/art.sprite.bounds.size.y,1);
                    var b=go.AddComponent<TerrainBlock>();
                    b.Material=type;b.Deck=horizontal;
                    b.resistance=type==MaterialKind.Wood?rules.wood:type==MaterialKind.Brick?rules.brick:rules.concrete;
                    b.Health=Mathf.Max(1,b.resistance.durability);
                    b.face=visual.AddComponent<SpriteRenderer>();
                    b.face.sprite=art.sprite;b.face.sharedMaterial=art.sharedMaterial;
                    b.face.sortingOrder=art.sortingOrder;b.face.sortingLayerID=art.sortingLayerID;
                    b.original=b.face.color=art.color;
                    b.Shape=go.AddComponent<BoxCollider2D>();
                    b.Shape.size=size;b.Shape.sharedMaterial=box.sharedMaterial;
                    if(horizontal){
                        // Inset the core so the rounded contact skin does not change the footprint.
                        b.Shape.size-=new Vector2(.08f/go.transform.lossyScale.x,.08f/go.transform.lossyScale.y);
                        b.Shape.edgeRadius=.04f/Mathf.Min(go.transform.lossyScale.x,go.transform.lossyScale.y);
                    }
                    blocks.Add(b);
                }
            }
        }
        Physics2D.SyncTransforms();
        Debug.Log($"[Blocks] built={blocks.Count} overlaps={duplicate}");
        return blocks;
    }
}
