using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

// Attached only to the modular scene's player. Keep editable tiles intact on disk.
[RequireComponent(typeof(GrayboxTraversal))]
public sealed class BuildingLayout : MonoBehaviour
{
    class Span {
        public Bounds bounds;
        public readonly List<BoxCollider2D> tiles=new List<BoxCollider2D>();
        public BoxCollider2D solid;
    }
    void Start(){
        Physics2D.SyncTransforms();
        if(EscapeRules.Current && GetComponent<EscapeRun>()){
            var modules=new List<BuildingModule>();
            foreach(var root in gameObject.scene.GetRootGameObjects())modules.AddRange(root.GetComponentsInChildren<BuildingModule>());
            var tiles=TerrainBlock.Build(modules,EscapeRules.Current);
            var routes=new List<GrayboxTraversal.Flight>();
            foreach(var m in modules){
                if(m.kind!=BuildingModule.Kind.Stair || !m.ValidStair)continue;
                Vector2 low=m.bottom.position, high=m.top.position;
                var upper=tiles.FindAll(t=>t.Deck && Mathf.Abs(t.Shape.bounds.max.y-high.y)<.09f &&
                    Mathf.Abs(t.Position.x-high.x)<Mathf.Abs(high.x-low.x)+6);
                if(upper.Count==0)continue;
                routes.Add(new GrayboxTraversal.Flight{bottom=low,top=high,label=m.name+" "+low,
                    upperTiles=upper.ConvertAll(t=>(Collider2D)t.Shape).ToArray()});
                EstateDamage.Stair(m,routes[routes.Count-1]);
            }
            GetComponent<GrayboxTraversal>().flights=routes.ToArray();
            EscapeRules.Current.routes=new EstateRoutes(tiles,routes.ToArray());
            EscapeRules.Current.doors=System.Array.FindAll(FindObjectsOfType<BuildingPanel>(),p=>!p.window);
            Debug.Log("[Building] Block stair links "+routes.Count);
            return;
        }
        var spans=new List<Span>();
        var stairs=new List<BuildingModule>();
        foreach(var root in gameObject.scene.GetRootGameObjects())
        foreach(var m in root.GetComponentsInChildren<BuildingModule>()){
            if(m.kind==BuildingModule.Kind.Stair)stairs.Add(m);
            if(!m.IsDeck||!m.deck||!m.deck.enabled||Mathf.Abs(m.deck.transform.right.y)>.0001f)continue;
            var next=new Span{bounds=m.deck.bounds};
            next.tiles.Add(m.deck);
            for(int i=spans.Count-1;i>=0;i--){
                var b=spans[i].bounds;
                if(Mathf.Abs(b.max.y-next.bounds.max.y)>.001f||Mathf.Abs(b.min.y-next.bounds.min.y)>.001f||
                   b.min.x>next.bounds.max.x+.001f||b.max.x<next.bounds.min.x-.001f||
                   spans[i].tiles[0].gameObject.layer!=m.deck.gameObject.layer)continue;
                next.bounds.Encapsulate(b);
                next.tiles.AddRange(spans[i].tiles);
                spans.RemoveAt(i);
            }
            spans.Add(next);
        }
        foreach(var span in spans){
            span.solid=span.tiles[0];
            if(span.tiles.Count==1)continue;
            var go=new GameObject("Continuous deck");
            SceneManager.MoveGameObjectToScene(go,gameObject.scene);
            go.transform.position=span.bounds.center;
            go.layer=span.solid.gameObject.layer;
            var box=go.AddComponent<BoxCollider2D>();
            box.size=span.bounds.size;box.sharedMaterial=span.solid.sharedMaterial;
            span.solid=box;
            foreach(var tile in span.tiles)tile.enabled=false;
        }
        var flights=new List<GrayboxTraversal.Flight>();
        foreach(var stair in stairs){
            if(!stair.ValidStair){Debug.LogWarning("[Building] Invalid stair slope",stair);continue;}
            Vector2 low=stair.bottom.position,high=stair.top.position;
            var lower=spans.Find(s=>Supports(s.bounds,low));
            var upper=spans.Find(s=>Supports(s.bounds,high));
            if(lower==null||upper==null){
                Debug.LogWarning("[Building] Missing landing at "+low+" or "+high,stair);continue;
            }
            flights.Add(new GrayboxTraversal.Flight{bottom=low,top=high,upperDeck=upper.solid,label=stair.name+" "+low});
        }
        var travel=GetComponent<GrayboxTraversal>();
        travel.flights=flights.ToArray();
        Debug.Log("[Building] Decks "+spans.Count+", linked stairs "+flights.Count+"/"+stairs.Count);
    }
    static bool Supports(Bounds b,Vector2 p)=>Mathf.Abs(b.max.y-p.y)<.015f&&b.min.x<=p.x-1&&b.max.x>=p.x+1;
}
