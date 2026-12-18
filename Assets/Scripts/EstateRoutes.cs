using UnityEngine;
using System.Collections.Generic;

// Legacy estates keep metre keys. Pixel nodes use (grid line, deck index).
// Only stairs are bidirectional between floors. A breach permits a downward edge.
public sealed class EstateRoutes
{
    public struct Step {
        public Vector2 point;
        public GrayboxTraversal.Flight stair;
        public bool drop;
        public EstatePoint lift;
    }
    readonly Dictionary<Vector2Int,EstatePoint> lifts=new Dictionary<Vector2Int,EstatePoint>();
    readonly HashSet<Vector2Int> floor=new HashSet<Vector2Int>();
    readonly Dictionary<Vector2Int,GrayboxTraversal.Flight> landings=new Dictionary<Vector2Int,GrayboxTraversal.Flight>();
    readonly Dictionary<Vector2Int,bool> barriers=new Dictionary<Vector2Int,bool>();
    readonly Dictionary<Vector2Int,float> cost=new Dictionary<Vector2Int,float>();
    readonly Dictionary<Vector2Int,Vector2Int> parent=new Dictionary<Vector2Int,Vector2Int>();
    readonly SortedSet<(float,int,int)> queue=new SortedSet<(float,int,int)>();
    readonly Dictionary<Vector2Int,int> supports=new Dictionary<Vector2Int,int>();
    public EstateSpace Space {get;}
    int revision=-1;
    public EstateRoutes(List<TerrainBlock.Cell> blocks,GrayboxTraversal.Flight[] flights,EstateSpace space=null){
        Space=space;
        foreach(var tile in blocks){
            if(!tile.Deck||tile.Broken||(Space!=null&&!tile.Shape.enabled))continue;
            var key=SupportKey(tile.Position);
            supports.TryGetValue(key,out int count);
            supports[key]=count+1;floor.Add(key);
            tile.removed+=()=>{if(--supports[key]==0)floor.Remove(key);};
        }
        foreach(var p in Object.FindObjectsOfType<EstatePoint>())
            if(p.kind==EstatePoint.Kind.Lift)lifts[Cell(p.transform.position)]=p;
        foreach(var f in flights){
            landings[Cell(f.top)]=f;landings[Cell(f.bottom)]=f;
        }
    }
    Vector2Int SupportKey(Vector2 p)=>Space==null?Cell(p):
        new Vector2Int(Space.Grid(p).x,Space.FloorIndex(p.y));
    bool HasFooting(Vector2Int node)=>floor.Contains(node)||(Space!=null&&floor.Contains(node+Vector2Int.left));
    Vector2Int Cell(Vector2 p)=>Space!=null?Space.Node(p):new Vector2Int(Mathf.FloorToInt(p.x),Mathf.RoundToInt(p.y/6)*6);
    Vector2 Center(Vector2Int p)=>Space!=null?Space.Standing(p.x*Space.Pitch,p.y):new Vector2(p.x+.5f,p.y+.77f);
    void Refresh(){
        if(revision==TerrainBlock.Revision)return;
        revision=TerrainBlock.Revision;
        barriers.Clear();
    }
    public bool Supported(Vector2 p){
        Refresh();return floor.Contains(SupportKey(p));
    }
    bool Blocked(Vector2Int edge){
        if(barriers.TryGetValue(edge,out bool blocked))return blocked;
        if(Space!=null)
            return barriers[edge]=!Space.Clear((edge.x-1)*Space.Pitch,edge.x*Space.Pitch,edge.y);
        foreach(var c in Physics2D.OverlapBoxAll(new Vector2(edge.x,edge.y+.77f),new Vector2(.35f,1.44f),0)){
            if(c.isTrigger||c.attachedRigidbody)continue;
            var panel=c.GetComponentInParent<BuildingPanel>();
            if(panel && c==panel.barrier && !panel.window)continue;
            if(c.GetComponent<TerrainBlock>()||panel){blocked=true;break;}
        }
        return barriers[edge]=blocked;
    }
    void Visit(Vector2Int from,Vector2Int next,float distance){
        if(!HasFooting(next))return;
        float score=cost[from]+distance;
        if(cost.TryGetValue(next,out float old)&&old<=score)return;
        parent[next]=from;cost[next]=score;queue.Add((score,next.x,next.y));
    }
    public bool Plan(Vector2 from,Vector2 target,Queue<Step> result){
        Refresh();result.Clear();cost.Clear();parent.Clear();queue.Clear();
        var start=Cell(Space?.Foot(from)??from);
        var goal=Cell(Space?.Foot(target)??target);
        if(!HasFooting(start))return false;
        if(Space!=null){
            float end=Space.Foot(target).x;
            float last=goal.x*Space.Pitch;
            if(!Space.Clear(Mathf.Min(end,last),Mathf.Max(end,last),goal.y))return false;
            float x=Space.Foot(from).x;
            float node=start.x*Space.Pitch;
            if(!Space.Clear(Mathf.Min(x,node),Mathf.Max(x,node),start.y))return false;
        }
        cost[start]=0;queue.Add((0,start.x,start.y));
        var best=start;
        while(queue.Count>0){
            var item=queue.Min;queue.Remove(item);
            var u=new Vector2Int(item.Item2,item.Item3);
            if(item.Item1>cost[u])continue;
            if((u-goal).sqrMagnitude<(best-goal).sqrMagnitude)best=u;
            if(u==goal)break;
            if(lifts.TryGetValue(u,out var stop)&&stop.car!=null&&stop.car.Free){
                var rules=EscapeRules.Current;
                float wait=Mathf.Abs(stop.car.Floor-stop.floor)*6;
                float penalty=(6+wait)*rules.pursuitSpeed/rules.liftSpeed;
                foreach(int y in new[]{-6,6}){
                    var dest=u+Vector2Int.up*y;
                    if(lifts.TryGetValue(dest,out var landing)&&landing.enabled)Visit(u,dest,penalty);
                }
            }
            if(landings.TryGetValue(u,out var flight)&&flight.Usable){
                var v=u==Cell(flight.top)?Cell(flight.bottom):Cell(flight.top);
                if(Space==null||Space.Clear(v.x*Space.Pitch,v.x*Space.Pitch,v.y))
                    Visit(u,v,Vector2.Distance(flight.top,flight.bottom));
            }
            for(int dir=-1;dir<=1;dir+=2){
                var v=u+Vector2Int.right*dir;
                if(Blocked(dir>0?v:u))continue;
                if(HasFooting(v))Visit(u,v,Space?.Pitch??1);
                else if(Space!=null){
                    float x=v.x*Space.Pitch;
                    if(u.y>0&&Space.Clear(x,x,u.y-1,u.y))Visit(u,v+Vector2Int.down,Space.DeckHeight(u.y)-Space.DeckHeight(u.y-1));
                }
                else if(u.y>6){
                    v.y-=6;
                    Visit(u,v,5);
                }
            }
        }
        var reverse=new Stack<Step>();
        for(var v=best;v!=start;v=parent[v]){
            var u=parent[v];
            bool stairs=v.y!=u.y&&Mathf.Abs(v.x-u.x)>1;
            reverse.Push(new Step{point=Center(v),stair=stairs?landings[u]:null,lift=v.y!=u.y&&u.x==v.x?lifts[u]:null,drop=v.y!=u.y&&!stairs&&v.x!=u.x});
        }
        while(reverse.Count>0)result.Enqueue(reverse.Pop());
        return best==goal;
    }
}
