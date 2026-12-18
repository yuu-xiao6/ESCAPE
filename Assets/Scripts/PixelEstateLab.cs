using UnityEngine;
using System.Collections.Generic;

public sealed class PixelEstateLab : MonoBehaviour
{
    public const float Pitch=.5f;
    [System.Serializable]
    public class Region
    {
        public MeshFilter geometry;
        public BoxCollider2D[] shapes;
        public TerrainBlock.MaterialKind[] materials;
        public bool[] decks;
        public Color32[] debris;
    }
    public Region[] regions;
    public EscapeRules rules;
    public Camera view;
    public GrayboxTraversal player;
    public GrayboxExit goal;
    public Transform spawn;
    public TMPro.TMP_FontAsset promptFont;
    public enum Mode { Playable, Destruction }
    public Mode initialMode;
    public Mode CurrentMode {get;private set;}
    static Mode? next;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetMode()=>next=null;
    public enum State { Exploring, Reached, Fallen }
    public State Status {get;private set;}
    PlayerWeapon weapon;
    void Awake(){
        CurrentMode=next??initialMode;
        next=null;
        bool play=CurrentMode==Mode.Playable;
        var cells=new List<TerrainBlock.Cell>();
        foreach(var r in regions){
            if(play)OpenPassage(r);
            var batch=r.geometry.gameObject.AddComponent<TerrainBlock>();
            batch.BindQuads(r.geometry,r.shapes,r.materials,r.decks,r.debris,rules);
            cells.AddRange(batch.Cells);
        }
        Physics2D.SyncTransforms();
        Debug.Log($"[PixelEstate] {CurrentMode}, {cells.Count} tiles, {regions.Length} meshes at {Pitch} m");
        if(!play)return;
        foreach(var point in FindObjectsOfType<EstatePoint>())
            if(!point.actor)point.enabled=false;
        var body=player.GetComponent<BoxCollider2D>();
        var space=new EstateSpace(Pitch,body,cells);
        var flight=BindStair(cells,space);
        player.flights=new[]{flight};
        rules.routes=new EstateRoutes(cells,player.flights,space);
        player.transform.position=space.Standing(spawn.position.x,space.FloorIndex(spawn.position.y));
        player.SyncDeck(space.DeckAt(player.transform.position));
        player.gameObject.SetActive(true);
        goal.gameObject.SetActive(true);
        view.gameObject.AddComponent<GrayboxCamera>().FollowLab(player,space,new Vector2(32,18));
        Debug.Log($"[PixelEstate] Spawn {player.transform.position}, box {space.Size}, goal {goal.transform.position}");
    }

    // In the playable variant the five left door tiles start open. The mesh
    // instance belongs to this run only. BindQuads retains its initial alpha.
    static void OpenPassage(Region region){
        Color32[] colors=null;
        for(int i=0;i<region.shapes.Length;i++){
            var b=region.shapes[i];
            var key=EstateSpace.Grid(b.transform.TransformPoint(b.offset),Pitch);
            if(key.x!=23||key.y<5||key.y>=10)continue;
            b.enabled=false;
            colors??=region.geometry.mesh.colors32;
            for(int j=0;j<4;j++)colors[4*i+j]=default;
        }
        if(colors!=null)region.geometry.mesh.colors32=colors;
    }

    // Walking is behind the flight. GrayboxTraversal owns the active slope.
    static GrayboxTraversal.Flight BindStair(List<TerrainBlock.Cell> cells,EstateSpace space){
        var flight=new GrayboxTraversal.Flight{
            bottom=new Vector2(24*Pitch,space.DeckHeight(0)),
            top=new Vector2(36*Pitch,space.DeckHeight(1)),label="PixelEstate 1-2"
        };
        var upper=new List<Collider2D>();
        var start=space.Grid(flight.bottom);
        var end=space.Grid(flight.top);
        foreach(var c in cells){
            var p=space.Grid(c.Position);
            if(p.x<start.x||p.x>=end.x)continue;
            int treadY=start.y+p.x-start.x;
            bool tread=p.y==treadY;
            // The last wooden tread replaces a deck tile in the baked artwork.
            if(tread&&p.y+1==end.y)c.Deck=true;
            if(c.Deck&&space.FloorIndex(c.Position.y)==1)upper.Add(c.Shape);
            if(!tread&&p.y!=treadY-1)continue;
            if(!c.Deck)c.Shape.isTrigger=true;
            if(!tread)continue;
            var bounds=c.Shape.bounds;
            c.removed+=()=>flight.Cut(bounds);
        }
        flight.upperTiles=upper.ToArray();
        return flight;
    }
    System.Collections.IEnumerator Start(){
        if(CurrentMode!=Mode.Playable)yield break;
        // ResolveFont normally finds a gas-room label. This lab has no gas rooms.
        var prompt=InteractionPromptUI.Ensure().GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
        if(prompt&&promptFont)prompt.font=promptFont;
        yield return null; // PlayerAttack creates the sidearm in Start.
        weapon=player.GetComponentInChildren<PlayerWeapon>();
        if(weapon)weapon.Equip(weapon.capacity,180);
        else Debug.LogError("[PixelEstate] Missing player sidearm");
    }
    public void Retry(bool switchMode=false){
        next=switchMode?(CurrentMode==Mode.Playable?Mode.Destruction:Mode.Playable):CurrentMode;
        EscapeRun.Reload(gameObject.scene);
    }
    void Update(){
        if(Input.GetKeyDown(KeyCode.F2)){Retry(true);return;}
        if(Input.GetKeyDown(KeyCode.F9)||(Status==State.Fallen&&Input.GetKeyDown(KeyCode.Return))){Retry();return;}
        if(CurrentMode==Mode.Playable){
            if(Status!=State.Fallen&&player.transform.position.y<0){
                Status=State.Fallen;
                player.gameObject.SetActive(false);
                Debug.Log("[PixelEstate] Fell below building");
            }else if(Status==State.Exploring&&goal.Escaped){
                Status=State.Reached;
                Debug.Log("[PixelEstate] Goal reached");
            }
            return;
        }
        if(!Input.GetMouseButtonDown(0)&&!Input.GetMouseButtonDown(1))return;
        Vector2 at=view.ScreenToWorldPoint(Input.mousePosition);
        if(Input.GetMouseButtonDown(1)){
            ExplosionSystem.Explode(at,1.2f,4,0);
            return;
        }
        var hit=Physics2D.OverlapPoint(at);
        if(TerrainBlock.TryCell(hit,out var cell))
            cell.Hit(Input.GetKey(KeyCode.LeftShift)?TerrainBlock.Impact.Blade:TerrainBlock.Impact.Shot,1);
    }
    void OnGUI(){
        if(CurrentMode==Mode.Destruction){
            GUI.Box(new Rect(8,8,400,25),"DESTRUCTION    LMB hit    RMB blast    F2 play    F9 reset");
            return;
        }
        string task=Status==State.Fallen?"Fell out   ENTER retry":Status==State.Reached?"Goal reached":"Reach the green marker  >";
        string ammo=weapon&&weapon.Equipped?$"{weapon.Rounds}/{weapon.Reserve}":"Unarmed";
        GUI.Box(new Rect(8,8,Mathf.Min(465,Screen.width-16),63),
            $"{task}     {ammo}     F9 retry     F2 lab\nA/D move    W/Space jump    E stairs    S down\nShift aim    LMB fire    RMB melee    R reload");
    }
}
