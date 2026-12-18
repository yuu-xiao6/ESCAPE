using UnityEngine;
using System.Collections.Generic;

public interface IEnvironmentDamage
{
    int MaxHealth {get;}
    int Health {get;}
    TerrainBlock.MaterialKind Material {get;}
    bool Hit(TerrainBlock.Impact kind,int power);
}

// A batch owns the mesh and exact collider-to-cell lookup. Moving objects retain their own transform.
public sealed class TerrainBlock : MonoBehaviour, IBuildingDamageReceiver
{
    public enum MaterialKind { Wood, Brick, Concrete, Metal, Glass, Furniture }
    public enum Impact { Blade, Shot, Blast }
    public static int Revision {get;private set;}
    public static void Invalidate()=>Revision++;
    public sealed class Cell : IEnvironmentDamage
    {
        internal TerrainBlock owner;
        public Transform Source {get;internal set;}
        internal EscapeRules.Resistance resistance;
        internal SpriteRenderer face;
        internal Color color;
        internal Color? debris;
        internal int vertex;
        internal System.Action removed;
        internal System.Action<Vector2> push;
        public BoxCollider2D Shape {get;internal set;}
        public bool Deck {get;internal set;}
        public Vector2 Position=>Shape.transform.TransformPoint(Shape.offset);
        public MaterialKind Material {get;internal set;}
        public int MaxHealth=>Mathf.Max(1,resistance.durability);
        public int Health {get;internal set;}
        public bool Broken=>Health==0;
        public bool Damaged=>!Broken&&Health<MaxHealth;
        public bool Hit(Impact kind,int power){
            if(Broken||power<=0||DamageRules.IsIndestructible(Shape))return false;
            int scale=kind==Impact.Blade?resistance.blade:kind==Impact.Shot?resistance.shot:resistance.blast;
            if(scale<=0)return false;
            Health=(int)System.Math.Max(0L,Health-(long)power*scale);
            var tint=Color.Lerp(Color.black,color,.35f+.65f*Health/MaxHealth);
            if(face){face.color=tint;if(Broken)face.enabled=false;}
            else owner.Paint(vertex,Broken?Color.clear:tint);
            if(Broken){
                Shape.enabled=false;
                Invalidate();
                removed?.Invoke();
                owner.Feedback(this);
            }
            if(kind!=Impact.Blast&&(Broken||!Shape.isTrigger))Debug.Log($"[Blocks] {kind} {Material} {Position} hp={Health}");
            return true;
        }
    }
    readonly Dictionary<Collider2D,Cell> cells=new Dictionary<Collider2D,Cell>();
    public IEnumerable<Cell> Cells=>cells.Values;
    public bool Broken=>single!=null&&single.Broken;
    public bool Damaged=>single!=null&&single.Damaged;
    Cell single;
    public static bool TryCell(Collider2D shape,out Cell cell){
        cell=null;
        return shape&&shape.TryGetComponent<TerrainBlock>(out var batch)&&batch.cells.TryGetValue(shape,out cell);
    }
    public void OnBuildingDamage(int amount,Vector2 hit,GameObject source){
        Cell nearest=null;float best=float.PositiveInfinity;
        foreach(var c in Cells)if(!c.Broken&&c.Shape.enabled){
            float d=(c.Shape.ClosestPoint(hit)-hit).sqrMagnitude;
            if(d<best){nearest=c;best=d;}
        }
        nearest?.Hit(Impact.Shot,amount);
    }
    Cell Add(BoxCollider2D shape,MaterialKind kind,EscapeRules rules,Color color){
        var c=new Cell{owner=this,Shape=shape,Material=kind,resistance=rules.For(kind),color=color};
        c.Health=c.MaxHealth;
        cells.Add(shape,c);
        return c;
    }
    public static Cell Bind(BoxCollider2D shape,SpriteRenderer art,MaterialKind kind,EscapeRules rules,System.Action removed){
        if(TryCell(shape,out var prior))return prior;
        if(!shape.TryGetComponent<TerrainBlock>(out var batch))batch=shape.gameObject.AddComponent<TerrainBlock>();
        var c=batch.Add(shape,kind,rules,art.color);
        batch.single=c;c.face=art;c.removed=removed;
        return c;
    }

    // Baked pixel regions have one quad and one matching collider per record.
    // Keep the asset immutable. Only a Play Mode instance can be damaged.
    public void BindQuads(MeshFilter filter,BoxCollider2D[] shapes,MaterialKind[] materials,
        bool[] decks,Color32[] debris,EscapeRules rules){
        if(cells.Count!=0||filter.sharedMesh.vertexCount!=shapes.Length*4||
           materials.Length!=shapes.Length||decks.Length!=shapes.Length||debris.Length!=shapes.Length)
            throw new System.ArgumentException("Invalid damage mesh");
        mesh=filter.mesh;
        mesh.GetColors(colors);
        for(int i=0;i<shapes.Length;i++){
            var c=Add(shapes[i],materials[i],rules,Color.white);
            c.Deck=decks[i];c.vertex=i*4;c.debris=debris[i];
        }
    }
    Mesh mesh;
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector2> uv=new List<Vector2>();
    readonly List<int> indices=new List<int>();
    void Paint(int start,Color tint){
        for(int i=start;i<start+4;i++)colors[i]=tint;
        mesh.SetColors(colors);
    }
    void OnDestroy(){if(mesh)Destroy(mesh);}
    void Finish(){
        mesh=new Mesh{name="Estate tiles"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    }
    Cell Tile(Vector3 center,Vector3 size,SpriteRenderer art,BoxCollider2D source,bool deck,MaterialKind kind,EscapeRules rules){
        var box=gameObject.AddComponent<BoxCollider2D>();
        box.offset=center;box.size=size;box.sharedMaterial=source.sharedMaterial;
        if(deck&&size.x>.08f&&size.y>.08f){
            box.size-=Vector2.one*.08f;box.edgeRadius=.04f;
        }
        var c=Add(box,kind,rules,art.color);
        c.Deck=deck;c.Source=source.transform;
        int v=c.vertex=vertices.Count;
        var rect=art.sprite.textureRect;
        for(int i=0;i<4;i++){
            float x=i==1||i==2?1:0,y=i>=2?1:0;
            vertices.Add(center+new Vector3((x-.5f)*(size.x-.012f),(y-.5f)*(size.y-.012f)));
            uv.Add(new Vector2((rect.x+x*rect.width)/art.sprite.texture.width,(rect.y+y*rect.height)/art.sprite.texture.height));
            colors.Add(art.color);
        }
        indices.Add(v);indices.Add(v+2);indices.Add(v+1);
        indices.Add(v);indices.Add(v+3);indices.Add(v+2);
        return c;
    }
    static ParticleSystem dust;
    static readonly AudioClip[] clips=new AudioClip[6];
    static readonly float[] nextSound=new float[6];
    static AudioSource sound;
    void Feedback(Cell c){
        int k=(int)c.Material;
        if(!dust){
            var go=new GameObject("Block debris");
            sound=go.AddComponent<AudioSource>();
            System.Array.Clear(nextSound,0,6);
            dust=go.AddComponent<ParticleSystem>();
            dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=dust.main;
            main.maxParticles=64;main.startLifetime=.36f;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=1.3f;
            var emission=dust.emission;emission.enabled=false;
            var shape=dust.shape;shape.enabled=false;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=c.face?c.face.sharedMaterial:GetComponent<Renderer>().sharedMaterial;renderer.sortingOrder=20;
            dust.Play();
        }
        for(int i=0;i<4;i++)dust.Emit(new ParticleSystem.EmitParams{
            position=c.Position,velocity=new Vector3(Random.Range(-2f,2f),Random.Range(.6f,3f)),
            startSize=.07f+.014f*k,startColor=c.debris??c.color
        },1);
        if(Time.time<nextSound[k])return;
        nextSound[k]=Time.time+.075f;
        NoiseSystem.Emit(c.Position,8f+k,1f,gameObject);
        if(!clips[k]){
            var data=new float[3300];
            var rng=new System.Random(k);
            float frequency=new[]{245,154,93,960,2080,340}[k];
            for(int i=0;i<data.Length;i++){
                float t=i/22050f;
                data[i]=Mathf.Exp(-28*t)*(.48f*Mathf.Sin(6.283f*frequency*t)+(float)rng.NextDouble()-.5f);
            }
            clips[k]=AudioClip.Create("Break "+c.Material,data.Length,1,22050,false);
            clips[k].SetData(data,0);
        }
        var rules=EscapeRules.Current;
        float distance=rules&&rules.run?Vector2.Distance(c.Position,rules.run.transform.position):0;
        sound.PlayOneShot(clips[k],(rules?rules.volume:1)*Mathf.Clamp01(1-distance/32));
    }
    public static List<Cell> Build(IEnumerable<BuildingModule> modules,EscapeRules rules){
        var blocks=new List<Cell>();
        var occupied=new HashSet<Vector2Int>();
        var batches=new Dictionary<(int,int,int,int,int,int,Material,Texture),TerrainBlock>();
        foreach(var m in modules){
            if(m.kind==BuildingModule.Kind.Stair)continue;
            var panel=m.GetComponent<BuildingPanel>();
            if(panel&&panel.barrier&&!DamageRules.IsIndestructible(panel.barrier)){
                var barrier=panel.barrier;
                blocks.Add(Bind(barrier,barrier.GetComponent<SpriteRenderer>(),panel.window?MaterialKind.Glass:MaterialKind.Wood,rules,panel.Breach));
            }
            foreach(var box in m.GetComponentsInChildren<BoxCollider2D>()){
                if(box.isTrigger||!box.enabled||box.attachedRigidbody||panel&&box==panel.barrier||DamageRules.IsIndestructible(box))continue;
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
                    if(!occupied.Add(Vector2Int.RoundToInt((Vector2)center*100)))continue;
                    var key=(Mathf.FloorToInt(center.x/16),Mathf.FloorToInt(center.y/6),box.gameObject.layer,
                        art.sortingLayerID,art.sortingOrder,horizontal?1:0,art.sharedMaterial,(Texture)art.sprite.texture);
                    if(!batches.TryGetValue(key,out var batch)){
                        var go=new GameObject("Estate region"){layer=box.gameObject.layer};
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,m.gameObject.scene);
                        batches.Add(key,batch=go.AddComponent<TerrainBlock>());
                        var renderer=go.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial=art.sharedMaterial;renderer.sortingLayerID=art.sortingLayerID;renderer.sortingOrder=art.sortingOrder;
                        var props=new MaterialPropertyBlock();props.SetTexture("_MainTex",art.sprite.texture);
                        renderer.SetPropertyBlock(props);
                    }
                    blocks.Add(batch.Tile(center,size,art,box,horizontal,type,rules));
                }
            }
        }
        foreach(var batch in batches.Values)batch.Finish();
        Physics2D.SyncTransforms();
        Debug.Log($"[Blocks] cells={blocks.Count} regions={batches.Count}");
        return blocks;
    }
}
