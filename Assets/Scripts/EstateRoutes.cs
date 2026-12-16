using UnityEngine;
using System.Collections.Generic;

// Nodes are the centres of supported one-metre cells in the playable estate.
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
    readonly List<TerrainBlock> tiles;
    int revision=-1;
    public EstateRoutes(List<TerrainBlock> blocks,GrayboxTraversal.Flight[] flights){
        tiles=blocks;
        foreach(var p in Object.FindObjectsOfType<EstatePoint>())
            if(p.kind==EstatePoint.Kind.Lift)lifts[Cell(p.transform.position)]=p;
        foreach(var f in flights){
            landings[Cell(f.top)]=f;landings[Cell(f.bottom)]=f;
        }
    }
    static Vector2Int Cell(Vector2 p)=>new Vector2Int(Mathf.FloorToInt(p.x),Mathf.RoundToInt(p.y/6)*6);
    static Vector2 Center(Vector2Int p)=>new Vector2(p.x+.5f,p.y+.77f);
    void Refresh(){
        if(revision==TerrainBlock.Revision)return;
        revision=TerrainBlock.Revision;
        floor.Clear();barriers.Clear();
        foreach(var b in tiles)if(b.Deck&&!b.Broken)floor.Add(Cell(b.transform.position));
    }
    public bool Supported(Vector2 p){
        Refresh();return floor.Contains(Cell(p));
    }
    bool Blocked(Vector2Int edge){
        if(barriers.TryGetValue(edge,out bool blocked))return blocked;
        foreach(var c in Physics2D.OverlapBoxAll(new Vector2(edge.x,edge.y+.77f),new Vector2(.35f,1.44f),0)){
            if(c.isTrigger||c.attachedRigidbody)continue;
            var panel=c.GetComponentInParent<BuildingPanel>();
            if(panel && c==panel.barrier && !panel.window)continue;
            if(c.GetComponent<TerrainBlock>()||panel){blocked=true;break;}
        }
        return barriers[edge]=blocked;
    }
    void Visit(Vector2Int from,Vector2Int next,float distance){
        if(!floor.Contains(next))return;
        float score=cost[from]+distance;
        if(cost.TryGetValue(next,out float old)&&old<=score)return;
        parent[next]=from;cost[next]=score;queue.Add((score,next.x,next.y));
    }
    public bool Plan(Vector2 from,Vector2 target,Queue<Step> result){
        Refresh();result.Clear();cost.Clear();parent.Clear();queue.Clear();
        var start=Cell(from);var goal=Cell(target);
        if(!floor.Contains(start))return false;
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
                    if(lifts.ContainsKey(dest))Visit(u,dest,penalty);
                }
            }
            if(landings.TryGetValue(u,out var flight)){
                var v=u==Cell(flight.top)?Cell(flight.bottom):Cell(flight.top);
                Visit(u,v,Vector2.Distance(flight.top,flight.bottom));
            }
            for(int dir=-1;dir<=1;dir+=2){
                var v=u+Vector2Int.right*dir;
                if(Blocked(dir>0?v:u))continue;
                if(floor.Contains(v))Visit(u,v,1);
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
