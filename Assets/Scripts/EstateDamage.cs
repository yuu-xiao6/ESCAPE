using System.Collections.Generic;
using UnityEngine;
using Kind=TerrainBlock.MaterialKind;

// The estate art is authored as siblings under each storey. Background damage
// sensors must never become walls in the walking lane.
public static class EstateDamage
{
    static readonly HashSet<string> movable=new HashSet<string>{
        "Bed","Wardrobe","Sofa","Desk","Dining table","Hall bench","Artist bench","Tea table",
        "TV cabinet","Nightstand","Storage locker","Broken seat","Cabinet","Fridge","Freezer"
    };
    static readonly HashSet<string> metal=new HashSet<string>{
        "Lift doors","Condenser","Rail","Vent","Tank","Shower","Fridge","Freezer","Spanner","Empty cylinder","Tools","Drip cap"
    };
    static readonly HashSet<string> decor=new HashSet<string>{
        "Picture","Curtain","Leg","Cup","Cord","Parapet","Screen","Print","Balcony light","Pendant",
        "Paint pot","Duvet","Board","Shelf","Pillow","Canvas","Landscape","Handle","Toilet","Scrap",
        "Basin","Cushion","TV","Dust sheet","Tub","Shelf box","Indicator","Seam","Dado"
    };
    static TerrainBlock.Cell Sensor(SpriteRenderer art,Kind kind,System.Action destroy){
        var box=art.gameObject.AddComponent<BoxCollider2D>();
        box.size=art.sprite.bounds.size;box.offset=art.sprite.bounds.center;box.isTrigger=true;
        return TerrainBlock.Bind(box,art,kind,EscapeRules.Current,destroy);
    }
    public static void Stair(BuildingModule module,GrayboxTraversal.Flight flight){
        var parts=module.GetComponentsInChildren<SpriteRenderer>();
        foreach(var part in parts){
            if(part.name=="Nosing")continue;
            SpriteRenderer lip=null;
            if(part.name=="Riser"){
                float distance=float.PositiveInfinity;
                foreach(var other in parts)if(other.name=="Nosing"){
                    float dx=Mathf.Abs(other.transform.position.x-part.transform.position.x);
                    if(dx<distance){distance=dx;lip=other;}
                }
            }
            var bounds=part.bounds;
            Sensor(part,Kind.Concrete,()=>{
                if(lip)lip.enabled=false;
                flight.Cut(bounds);
            });
        }
    }
    static SpriteRenderer Closest(EstatePoint p,List<SpriteRenderer> list){
        SpriteRenderer best=null;
        float distance=float.PositiveInfinity;
        foreach(var s in list){
            if(s.transform.parent!=p.transform.parent)continue;
            if(p.kind==EstatePoint.Kind.AC?s.name!="Condenser":
               p.kind==EstatePoint.Kind.Lift?s.name!="Lift doors":
               !movable.Contains(s.name)&&s.name!="Curtain"&&s.name!="Dust sheet")continue;
            float d=(s.bounds.center-p.transform.position).sqrMagnitude;
            if(d<distance){best=s;distance=d;}
        }
        return best;
    }
    public static bool Push(Vector2 from,Vector2 direction){
        foreach(var h in Physics2D.RaycastAll(from,direction,1.25f)){
            if(TerrainBlock.TryCell(h.collider,out var cell)&&!cell.Broken&&cell.push!=null){
                var start=cell.Position;
                cell.push(direction);
                return start!=cell.Position;
            }
            if(!h.collider.isTrigger&&!h.rigidbody)break;
        }
        return false;
    }
    public static void Furnish(SpriteRenderer[] art,EstatePoint[] points){
        var parts=new List<SpriteRenderer>();
        foreach(var s in art){
            if(!s.enabled||!s.sprite||!s.transform.parent)continue;
            if(s.name=="Post"||s.name=="Handrail"||s.name=="Frame"){
                if(s.GetComponentInParent<BuildingModule>())Sensor(s,Kind.Metal,null);
                continue;
            }
            if(!s.transform.parent.name.StartsWith("Floor "))continue;
            if(s.name=="Movable stool"){
                var box=s.GetComponent<BoxCollider2D>();
                if(box)TerrainBlock.Bind(box,s,Kind.Furniture,EscapeRules.Current,()=>box.attachedRigidbody.simulated=false);
            }
            if(movable.Contains(s.name)||metal.Contains(s.name)||decor.Contains(s.name))parts.Add(s);
        }
        var links=new Dictionary<SpriteRenderer,List<EstatePoint>>();
        foreach(var p in points){
            if(p.kind==EstatePoint.Kind.Line)continue;
            var part=Closest(p,parts);
            if(!part){Debug.LogWarning("[Blocks] Missing prop for "+p.name+" "+p.transform.position);continue;}
            if(!links.TryGetValue(part,out var linked))links[part]=linked=new List<EstatePoint>();
            linked.Add(p);
        }
        foreach(var s in parts){
            links.TryGetValue(s,out var linked);
            var kind=metal.Contains(s.name)?Kind.Metal:
                s.name=="Screen"||s.name=="Cup"||s.name=="TV"?Kind.Glass:
                s.name=="Basin"||s.name=="Tub"||s.name=="Toilet"||s.name=="Parapet"?Kind.Brick:Kind.Furniture;
            var cell=Sensor(s,kind,()=>{
                if(linked==null)return;
                foreach(var p in linked){
                    if(p.car!=null)p.car.Disable();
                    p.enabled=false;
                }
            });
            if(movable.Contains(s.name)){
                cell.push=direction=>{
                    if(Mathf.Abs(direction.x)<.5f)return;
                    var delta=Vector2.right*Mathf.Sign(direction.x)*.35f;
                    var b=cell.Shape.bounds;
                    foreach(var h in Physics2D.BoxCastAll(b.center,new Vector2(b.size.x*.97f,Mathf.Min(b.size.y*.9f,.5f)),0,delta.normalized,.35f))
                        if(!h.collider.isTrigger&&!h.rigidbody)return;
                    if(!EscapeRules.Current.routes.Supported((Vector2)b.center+delta-Vector2.up*b.extents.y))return;
                    s.transform.position+=(Vector3)delta;
                    if(linked!=null)foreach(var p in linked)p.transform.position+=(Vector3)delta;
                    Physics2D.SyncTransforms();
                };
            }
        }
        Physics2D.SyncTransforms();
        Debug.Log($"[Blocks] props={parts.Count} linked={links.Count}");
    }
}
