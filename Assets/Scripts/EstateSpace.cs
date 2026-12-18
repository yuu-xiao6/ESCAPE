using UnityEngine;
using System.Collections.Generic;

// Pixel grid coordinates refer to cell corners. Decks are the actual top faces,
// indexed from zero. Player positions refer to the Rigidbody2D pivot.
public sealed class EstateSpace
{
    public readonly float Pitch;
    public readonly Vector2 Size;
    readonly Vector2 footOffset;
    readonly float[] decks;
    readonly float skin;
    readonly List<Collider2D> hits=new List<Collider2D>(32);
    public EstateSpace(float pitch,BoxCollider2D body,IEnumerable<TerrainBlock.Cell> cells){
        Pitch=pitch;
        Size=Vector2.Scale(body.size,body.transform.lossyScale);
        footOffset=Vector2.Scale(body.offset,body.transform.lossyScale)-Vector2.up*Size.y*.5f;
        skin=2*Physics2D.defaultContactOffset;
        var tops=new SortedSet<float>();
        foreach(var c in cells)
            if(c.Deck&&!c.Broken&&c.Shape.enabled)tops.Add(c.Shape.bounds.max.y);
        if(tops.Count==0)throw new System.InvalidOperationException("No deck surfaces");
        decks=new float[tops.Count];
        tops.CopyTo(decks);
    }
    public static Vector2Int Grid(Vector2 world,float pitch)=>Vector2Int.FloorToInt(world/pitch);
    public Vector2Int Grid(Vector2 world)=>Grid(world,Pitch);
    public Vector2 GridCenter(Vector2Int key)=>((Vector2)key+Vector2.one*.5f)*Pitch;
    public Vector2 Foot(Vector2 pivot)=>pivot+footOffset;
    public Vector2 Standing(float x,int floor)=>new Vector2(x,DeckHeight(floor)+skin)-footOffset;
    public int FloorIndex(float footY){
        for(int i=1;i<decks.Length;i++)
            if(footY<(decks[i-1]+decks[i])*.5f)return i-1;
        return decks.Length-1;
    }
    public float DeckHeight(int floor)=>decks[floor];
    public float DeckAt(Vector2 pivot)=>DeckHeight(FloorIndex(Foot(pivot).y));
    // Nodes lie on grid lines so a one-metre shaft has a node at its centre.
    public Vector2Int Node(Vector2 foot)=>new Vector2Int(Mathf.RoundToInt(foot.x/Pitch),FloorIndex(foot.y));
    public bool Clear(float left,float right,int floor,int? upper=null){
        float bottom=DeckHeight(floor)+skin;
        float top=DeckHeight(upper??floor)+skin+Size.y;
        var center=new Vector2((left+right)*.5f,(top+bottom)*.5f);
        var size=new Vector2(right-left+Size.x,top-bottom);
        Physics2D.OverlapBox(center,size,0,new ContactFilter2D{useTriggers=false},hits);
        foreach(var hit in hits){
            // Only the fixed shell blocks this lane. The active stair edge
            // belongs to traversal. Box2D may include the supporting surface.
            if(hit.attachedRigidbody||hit is EdgeCollider2D)continue;
            if(hit.bounds.max.y>DeckHeight(floor))return false;
        }
        return true;
    }
}
