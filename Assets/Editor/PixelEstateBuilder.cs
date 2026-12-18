using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using static PixelEstateArt;
using M=TerrainBlock.MaterialKind;
using U=UnityEngine.Object;

[InitializeOnLoad]
public static class PixelEstateBuilder
{
    const string Folder="Assets/PixelEstateLab";
    const string ScenePath="Assets/Scenes/PixelEstateLab.unity";
    const string Key="pixel-estate-stage";
    const float P=PixelEstateLab.Pitch;
    static PixelEstateBuilder(){if(Application.isBatchMode)EditorApplication.update+=Tick;}
    static Material Sheet(string name,Color32[] data){
        string path=Folder+"/"+name;
        var tex=new Texture2D(W*N,H*N,TextureFormat.RGBA32,false);
        tex.SetPixels32(data);tex.Apply();
        File.WriteAllBytes(path+".png",tex.EncodeToPNG());
        U.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path+".png",ImportAssetOptions.ForceSynchronousImport);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path+".png");
        imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;
        imp.wrapMode=TextureWrapMode.Clamp;imp.npotScale=TextureImporterNPOTScale.None;
        imp.textureCompression=TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path+".mat");
        if(!mat){
            mat=new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(mat,path+".mat");
        }
        mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(path+".png");
        EditorUtility.SetDirty(mat);
        return mat;
    }
    static MeshFilter Geometry(string label,Material material,List<Vector2Int> coords,bool background){
        var go=new GameObject(label);
        var mf=go.AddComponent<MeshFilter>();
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.sortingOrder=background?-10:0;
        var pos=new List<Vector3>();
        var uv=new List<Vector2>();
        var indices=new List<int>();
        foreach(var tile in coords){
            int v=pos.Count;
            foreach(var corner in new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right}){
                Vector2 point=background?Vector2.Scale(corner,new Vector2(W,H)):(Vector2)tile+corner;
                pos.Add((Vector3)(point*P)+Vector3.forward*(background?1:0));
                uv.Add(new Vector2(point.x/W,point.y/H));
            }
            indices.AddRange(new[]{v,v+1,v+2,v,v+2,v+3});
        }
        string asset=Folder+"/"+label+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(asset);
        if(!mesh){mesh=new Mesh{name=label};AssetDatabase.CreateAsset(mesh,asset);}
        mesh.Clear();mesh.SetVertices(pos);mesh.SetUVs(0,uv);
        mesh.colors32=Enumerable.Repeat(new Color32(255,255,255,255),pos.Count).ToArray();
        mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        mf.sharedMesh=mesh;
        return mf;
    }
    // Run in a clean disposable copy only. No build settings or production levels are touched.
    public static void Bake(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Use batch mode on the test copy");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","PixelEstateLab");
        var art=new PixelEstateArt();
        Geometry("Dusk",Sheet("Atmosphere",art.back),new List<Vector2Int>{Vector2Int.zero},true);
        var material=Sheet("TileAtlas",art.front);
        var cam=new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.orthographic=true;cam.orthographicSize=H*P*.5f;
        cam.backgroundColor=new Color32(16,16,38,255);
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.allowHDR=false;cam.allowMSAA=false;
        cam.transform.position=new Vector3(W*P*.5f,H*P*.5f,-10);
        var lab=new GameObject("Pixel Estate | 0.5 m").AddComponent<PixelEstateLab>();
        lab.rules=lab.gameObject.AddComponent<EscapeRules>();lab.view=cam;
        var regions=new List<PixelEstateLab.Region>();
        for(int j=0;j<H;j+=12)for(int i=0;i<W;i+=16){
            var coords=new List<Vector2Int>();
            for(int y=j;y<j+12;y++)for(int x=i;x<i+16;x++)
                if(art.map[x,y].style!=null)coords.Add(new Vector2Int(x,y));
            if(coords.Count==0)continue;
            int count=coords.Count;
            var region=new PixelEstateLab.Region{
                geometry=Geometry($"Block_{i}_{j}",material,coords,false),
                shapes=new BoxCollider2D[count],materials=new M[count],decks=new bool[count],debris=new Color32[count]
            };
            for(int k=0;k<count;k++){
                var at=coords[k];var tile=art.map[at.x,at.y];
                var box=region.geometry.gameObject.AddComponent<BoxCollider2D>();
                box.size=Vector2.one*P;box.offset=((Vector2)at+Vector2.one*.5f)*P;
                box.isTrigger=!tile.solid;
                region.shapes[k]=box;region.materials[k]=tile.kind;region.decks[k]=tile.deck;
                region.debris[k]=tile.debris;
            }
            regions.Add(region);
        }
        lab.regions=regions.ToArray();
        PixelLabProps.Bake();
        PixelPlayerSetup.Configure(lab);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new System.Exception("Scene save failed");
        EditorSceneManager.OpenScene(ScenePath);
        var view=EditorWindow.GetWindow<SceneView>();
        view.in2DMode=true;
        view.drawGizmos=false;
        view.LookAtDirect(new Vector3(16,9,0),Quaternion.identity,18.36f);
        view.Repaint();
        SessionState.SetString(Key,"scene");
        Debug.Log("[PixelEstate] Saved scene");
    }
    static int frames;
    static void Tick(){
        string step=SessionState.GetString(Key,"");
        if(step==""||++frames<12)return;
        try{
            if(step=="scene"){
                var view=EditorWindow.GetWindow<SceneView>();
                var c=view.camera;
                c.transform.SetPositionAndRotation(new Vector3(16,9,-100),Quaternion.identity);
                Debug.Log($"[PixelEstate] Scene state {c.cullingMask} {c.nearClipPlane} {c.farClipPlane} {c.scene.name} {c.cameraType}");
                c.cullingMask=-1;
                c.nearClipPlane=.1f;c.farClipPlane=1000;
                c.rect=new Rect(0,0,1,1);c.orthographic=true;c.orthographicSize=10;
                c.ResetWorldToCameraMatrix();c.ResetProjectionMatrix();c.ResetCullingMatrix();
                c.scene=SceneManager.GetActiveScene();
                Capture(c,"Scene",2240,1280);
                U.FindObjectOfType<PixelEstateLab>().initialMode=PixelEstateLab.Mode.Destruction;
                SessionState.SetString(Key,"game");
                EditorApplication.isPlaying=true;
                frames=0;
            }else if(step=="game"&&EditorApplication.isPlaying&&Time.timeSinceLevelLoad>.25f){
                SessionState.SetString(Key,"");
                var lab=U.FindObjectOfType<PixelEstateLab>();
                Capture(lab.view,"Game",2048,1152);
                lab.view.orthographicSize=4;lab.view.transform.position=new Vector3(7,11,-10);
                Capture(lab.view,"Detail",1536,1024);
                lab.view.orthographicSize=5;
                lab.view.transform.position=new Vector3(20.5f,8.5f,-10);
                Capture(lab.view,"Stair",1920,960);
                TestProps(lab);
                lab.view.orthographicSize=9;
                lab.view.transform.position=new Vector3(16,9,-10);
                SessionState.SetFloat("pixel-estate-clear",Time.time+.55f);
                SessionState.SetString(Key,"cleared");
            }else if(step=="cleared"&&Time.time>SessionState.GetFloat("pixel-estate-clear",0)){
                SessionState.SetString(Key,"");
                var lab=U.FindObjectOfType<PixelEstateLab>();
                Require(U.FindObjectOfType<ParticleSystem>().particleCount==0,"debris expiry");
                Require(U.FindObjectsOfType<SpriteRenderer>().Length==0,"remaining furniture visual");
                Debug.Log("[FurnitureCheck] debris expired, no remaining prop sprites or light halos PASS");
                Capture(lab.view,"Cleared",2048,1152);
                Test(lab);
                Debug.Log("[PixelEstate] PASS");
                EditorApplication.Exit(0);
            }
        }catch(System.Exception ex){Debug.LogException(ex);SessionState.SetString(Key,"");EditorApplication.Exit(2);}
    }
    internal static void Capture(Camera camera,string name,int w,int h){
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var dest=camera.targetTexture;var active=RenderTexture.active;
        var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{
            camera.targetTexture=rt;
            camera.aspect=(float)w/h;
            camera.Render();
            if(name=="Scene")Debug.Log($"[PixelEstate] Post render: {camera.WorldToViewportPoint(new Vector3(16,9,0))} {camera.transform.position} {camera.aspect}");
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,w,h),0,0);
            tex.Apply();
            var samples=tex.GetPixels32();
            if(samples.Where((p,i)=>i%97==0).Distinct().Count()<100)
                throw new System.Exception("Empty camera output "+name);
            File.WriteAllBytes(name+".png",tex.EncodeToPNG());
            Debug.Log($"[PixelEstate] {name} {camera.name} {w}x{h}");
        }finally{
            camera.targetTexture=dest;RenderTexture.active=active;
            RenderTexture.ReleaseTemporary(rt);U.DestroyImmediate(tex);
        }
    }
    static void Require(bool ok,string label){
        if(!ok)throw new System.Exception("[FurnitureCheck] "+label);
    }
    static void TestProps(PixelEstateLab lab){
        var props=U.FindObjectsOfType<PixelLabFurniture>();
        var targets=props.ToDictionary(p=>p.name);
        var architecture=lab.regions.SelectMany(r=>r.shapes).ToArray();
        Require(props.Length>0,"no furniture");
        foreach(var p in props){
            var c=p.Damage;
            Require(c!=null&&!c.Broken&&c.Health==c.MaxHealth,p.name+" binding");
            Require(p.GetComponentsInChildren<Collider2D>().Length==1&&
                p.visual.GetComponents<SpriteRenderer>().Length==1&&p.visual.enabled,p.name+" must be one object");
            Require(Vector2.Distance(p.visual.bounds.size,c.Shape.bounds.size)<.001f,p.name+" appearance");
            Require(Physics2D.OverlapPoint(c.Position)==c.Shape,p.name+" hit");
        }
        void Gone(PixelLabFurniture p){
            var c=p.Damage;
            Require(c.Broken&&!c.Shape.enabled&&!p.visual.enabled&&!p.gameObject.activeInHierarchy,p.name+" removal");
            Require(!Physics2D.OverlapPoint(c.Position),p.name+" invisible collider");
            Require(!c.Hit(TerrainBlock.Impact.Blade,1),p.name+" repeat damage");
        }
        var bed=targets["Bed"];
        var original=bed.visual.sprite;
        var shape=bed.Damage.Shape;
        var size=shape.size;
        Require(bed.Damage.Hit(TerrainBlock.Impact.Blade,1)&&bed.Damage.Damaged&&bed.visual.enabled,"blade");
        int health=bed.Damage.Health;
        bed.SetSprite(targets["Chair"].visual.sprite);
        Require(bed.Damage.Shape==shape&&shape.size==size&&bed.Damage.Health==health,"swap sprite");
        bed.SetSprite(original);
        bed.Damage.Hit(TerrainBlock.Impact.Blade,10);Gone(bed);
        var dust=U.FindObjectOfType<ParticleSystem>();
        Require(dust&&dust.particleCount>0&&dust.particleCount<=4,"debris");
        Debug.Log("[FurnitureCheck] blade, sprite swap, "+dust.particleCount+" debris PASS");
        // Both public bullet entry points perform the real muzzle sweep synchronously.
        var prefab=AssetDatabase.LoadAssetAtPath<EnemyBullet>("Assets/Prefabs/EnemyBullet.prefab");
        void Fire(string name,bool player){
            var p=targets[name];
            var shooter=new GameObject("Test muzzle");
            var center=p.Damage.Position;
            shooter.transform.position=center+Vector2.up*(p.Damage.Shape.size.y*.5f+.15f);
            var bullet=U.Instantiate(prefab,(Vector3)center,Quaternion.identity);
            bullet.damage=10;
            if(player)bullet.InitializePlayer(Vector2.down,shooter.transform,10);
            else bullet.Initialize(Vector2.down,shooter.transform);
            // A penetrating bullet is still at the test point until the next step.
            foreach(var hit in Physics2D.OverlapPointAll(center)){
                Require(hit.gameObject==bullet.gameObject,"unexpected hit after shot "+hit.name);
                Debug.Log("[FurnitureCheck] only projectile remains at "+name+": "+hit.name);
            }
            bullet.gameObject.SetActive(false);
            Gone(p);
            U.Destroy(bullet.gameObject);U.Destroy(shooter);
            Debug.Log("[FurnitureCheck] "+(player?"player":"enemy")+" bullet "+name+" PASS");
        }
        Fire("Sofa",true);Fire("Wardrobe",false);
        var fridge=targets["Fridge"];
        ExplosionSystem.Explode(fridge.Damage.Position,.25f,10,0);
        Gone(fridge);
        Require(targets["Oven"].Damage.Health==targets["Oven"].Damage.MaxHealth,"neighbour");
        Debug.Log("[FurnitureCheck] targeted blast and neighbouring oven PASS");
        foreach(var name in new[]{"Bed","Sofa","Wardrobe"}){
            var hide=targets[name].GetComponent<EstatePoint>();
            Require(hide&&!hide.isActiveAndEnabled&&!hide.IsInteractionEligible&&!hide.TryInteract(),"hide "+name);
        }
        foreach(var p in props){
            if(!p.Damage.Broken)p.Damage.Hit(TerrainBlock.Impact.Blast,10);
            Gone(p);
        }
        Require(architecture.All(b=>b.enabled&&TerrainBlock.TryCell(b,out var cell)&&cell.Health==cell.MaxHealth),"structure disturbed");
        Debug.Log($"[FurnitureCheck] all {props.Length} removed whole, 3 hide points off, {architecture.Length} structural cells untouched PASS");
    }
    static void Test(PixelEstateLab lab){
        int count=0;
        var unique=new HashSet<Vector2>();
        var cells=new List<TerrainBlock.Cell>();
        foreach(var r in lab.regions){
            var mesh = r.geometry.sharedMesh;
            var vertices=mesh.vertices;
            for(int k=0;k<r.shapes.Length;k++){
                var b=r.shapes[k];
                if(!TerrainBlock.TryCell(b,out var cell)||cell.Broken||!unique.Add(cell.Position)||
                   b.size!=Vector2.one*P||b.offset!=(Vector2)(vertices[k*4]+vertices[k*4+2])*.5f||
                   Physics2D.OverlapPoint(b.offset)!=b)throw new System.Exception("Grid mismatch "+b.offset);
                count++;cells.Add(cell);
            }
            var target=r.shapes[0];
            TerrainBlock.TryCell(target,out var first);
            first.Hit(TerrainBlock.Impact.Shot,100);
            if(target.enabled||mesh.colors32[0].a!=0||mesh.colors32[4].a!=255)
                throw new System.Exception("Damage mask error");
        }
        foreach(var xy in new[]{new Vector2Int(13,4),new Vector2Int(19,16),new Vector2Int(21,28),new Vector2Int(23,13),new Vector2Int(58,14)}){
            var at=((Vector2)xy+Vector2.one*.5f)*P;
            var target=cells.First(c=>c.Position==at);
            var neighbour=cells.First(c=>c.Position==at+(target.Deck?Vector2.right:Vector2.up)*P);
            Require(target.Hit(TerrainBlock.Impact.Shot,100)&&!target.Shape.enabled&&neighbour.Shape.enabled,"single cell "+xy);
        }
        Debug.Log("[PixelEstate] independent floor, middle slab, ceiling, partition, outer wall PASS");
        int before=cells.Count(c=>c.Broken);
        ExplosionSystem.Explode(new Vector2(16,2.25f),1.2f,10,0);
        if(cells.Count(c=>c.Broken)<before+3)throw new System.Exception("Blast");
        Debug.Log($"[PixelEstate] {count} unique matching colliders and meshes, shot/blast verified");
    }
}
