// ESCAPE
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using K=BuildingModule.Kind;
using T=EstatePoint.Kind;
using O=UnityEngine.Object;

public static class EstateBuilder {
    public const string Map="Assets/Scenes/Level01_Estate.unity";
    const string DirectoryPath="Assets/Prefabs/Estate/";
    static Transform parent;
    static SpriteRenderer sample;
    static GameObject At(string name,float x,float y){
        var g=new GameObject(name);
        g.transform.SetParent(parent,false);
        g.transform.localPosition=new Vector3(x,y);
        return g;
    }
    static GameObject Part(string name,float x,float y,float w,float h,string hex,int order=-15){
        var g=At(name,x,y);
        g.transform.localScale=new Vector3(w,h,1);
        var s=g.AddComponent<SpriteRenderer>();s.sprite=sample.sprite;s.sharedMaterial=sample.sharedMaterial;
        ColorUtility.TryParseHtmlString("#"+hex,out var color);s.color=color;s.sortingOrder=order;
        return g;
    }
    static void Module(K k,float x,float y){
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(BuildingTools.Library+k+".prefab");
        var t=((GameObject)PrefabUtility.InstantiatePrefab(asset,parent)).transform;
        t.localPosition=new Vector3(x,y);
        PrefabUtility.RecordPrefabInstancePropertyModifications(t);
    }
    static EstatePoint Point(T kind,string label,float x,float y,int floor){
        var p=At(label,x,y).AddComponent<EstatePoint>();p.kind=kind;p.floor=floor;return p;
    }
    static void Room(int i,int f){
        float y=f*6;
        Part("Plaster",18,y+3,36,6,(i+f)%2==0?"334857":"354550",-30);
        Part("Bedroom",4,y+3,8,6,"554C4A",-28);
        Part("Kitchen",31,y+3,10,6,"394E51",-28);
        Part("Dado",18,y+.85f,36,1.7f,"283C48",-24);
        Part("Rail",18,y+1.7f,36,.08f,"AE885D",-23);
        for(int x=1;x<36;x+=2){
            Module(K.Floor,x,y);
            if(f==8)Module(K.Ceiling,x,y+6);
        }
        foreach(int x in new[]{0,8,26,36}){
            Module(x==0&&f>1?K.Wall_Window:K.Wall_Door,x,y);
            Module(K.Wall,x,y+3);
        }
        if(f<8)Module(K.Stair,11,y);
        Part("Lift doors",23,y+1.55f,2.6f,3.1f,"65818A");
        Part("Seam",23,y+1.55f,.06f,3.1f,"293640",-14);
        Part("Indicator",23,y+3.35f,.8f,.2f,"FFC675");
        Point(T.Lift,"电梯",23,y+.77f,f);
        foreach(int x in new[]{-2,38}){
            Module(K.Balcony,x,y);
            Part("Condenser",x,y-.68f,1.6f,.66f,"A8BABC");
            for(int j=-2;j<=2;j++)Part("Vent",x+j*.24f,y-.68f,.1f,.46f,"4E656C",-14);
            Point(T.AC,"外机",x,y+.77f,f);
        }
        bool tall=f%2==0;
        Part("Furniture",3,y+(tall?1.25f:.46f),3,tall?2.5f:.92f,"975F45");
        Part("Trim",3,y+(tall?2.34f:.85f),3,.18f,"F3CE99",-14);
        Part("Pillow",2,y+(tall?1.2f:1),.7f,.26f,"E4D0AC",-13);
        Point(T.Hide,tall?"衣柜":"床底",3,y+.77f,f);
        Part("Counter",32,y+.52f,4,1.04f,"82654F");
        Part("Worktop",32,y+1.1f,4.2f,.14f,"DDD4AC",-14);
        Part("Cabinet",32,y+2.7f,3,1,"AC825A");
        Part("Lamp",5,y+4.3f,1.6f,.14f,"FFDFA5");
        Part("Sofa",13,y+.42f,2,.84f,"A17151",-7);
        Point(T.Hide,f%2==0?"楼梯下":"沙发",13,y+.77f,f);
        Point(T.Hide,f%3==0?"储藏间":f%3==1?"桌下":"壁龛",32,y+.77f,f);
        if(f==2){
            var stool=Part("Movable stool",6,y+.35f,.72f,.65f,"CC985D",-2);
            stool.AddComponent<BoxCollider2D>().size=Vector2.one;
            stool.AddComponent<Rigidbody2D>().freezeRotation=true;
        }
    }
    public static void Build(){
        if(File.Exists(Map)||Directory.Exists(DirectoryPath))throw new IOException("Choose fresh estate output paths");
        Directory.CreateDirectory(DirectoryPath);AssetDatabase.Refresh();
        if(!AssetDatabase.CopyAsset("Assets/Scenes/Level01_Apartment.unity",Map))throw new IOException(Map);
        var scene=EditorSceneManager.OpenScene(Map);
        sample=AssetDatabase.LoadAssetAtPath<GameObject>(BuildingTools.Library+"Floor.prefab").GetComponentInChildren<SpriteRenderer>();
        O.DestroyImmediate(GameObject.Find("Ground"));
        var player=GameObject.Find("Player");
        player.transform.position=new Vector3(3,30.77f);
        var travel=player.AddComponent<GrayboxTraversal>();travel.flights=new GrayboxTraversal.Flight[0];
        player.AddComponent<BuildingLayout>();
        var actor=player.AddComponent<EstateMover>();
        for(int i=0;i<3;i++){
            var root=new GameObject("Tower"+(char)('A'+i));
            for(int f=1;f<=8;f++){
                parent=root.transform;parent=At("Floor "+f,0,0).transform;
                Room(i,f);
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,DirectoryPath+root.name+".prefab");
            O.DestroyImmediate(root);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position=new Vector3(i*56,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
        }
        parent=null;
        foreach(var pair in new[]{new Vector2(46,4),new Vector2(46,7),new Vector2(102,5),new Vector2(102,7)}){
            float y=pair.y*6+2.35f;
            Part("Laundry cable",pair.x,y,14,.065f,"F1CE96");
            var line=Point(T.Line,"晾衣绳",pair.x,y,(int)pair.y);line.halfWidth=7;
            var trigger=line.gameObject.AddComponent<BoxCollider2D>();
            trigger.size=new Vector2(14,.15f);trigger.isTrigger=true;
            for(int k=-2;k<=2;k++)Part("Laundry",pair.x+k*1.6f,y-.42f,1,.8f,k%2==0?"678698":"BE916C");
        }
        foreach(var p in O.FindObjectsOfType<EstatePoint>()){
            p.actor=actor;PrefabUtility.RecordPrefabInstancePropertyModifications(p);
        }
        for(int x=-13;x<=163;x+=2)Module(K.Floor,x,6);
        foreach(int x in new[]{-14,164})Module(K.Wall,x,6);
        var gate=Part("C1 Exit",153,7.5f,1,3,"3DAB89");
        gate.AddComponent<BoxCollider2D>().isTrigger=true;
        var cam=Camera.main;
        O.DestroyImmediate(cam.GetComponent<CameraFollow>());
        var follow=cam.gameObject.AddComponent<GrayboxCamera>();
        follow.player=travel;follow.estate=actor;follow.exit=gate.AddComponent<GrayboxExit>();
        cam.transform.position=new Vector3(3,32,-10);
        GameObject.Find("LighterPickup").transform.position=new Vector3(6,30.5f);
        var enemy=O.FindObjectOfType<EnemyDetection>();enemy.transform.position=new Vector3(17,31);
        enemy.GetComponent<EnemyPatrol>().patrolDistance=2;
        var crate=O.FindObjectOfType<WoodCrate>();crate.transform.position=new Vector3(28,30.8f);
        var room=O.FindObjectOfType<GasRoom>();room.transform.position=new Vector3(31,32);
        FitKitchen(room);
        var gas=O.FindObjectOfType<GasCanister>();gas.transform.position=new Vector3(34,30.4f);
        gas.gasRoom=room;gas.player=player.transform;
        PrefabUtility.RecordPrefabInstancePropertyModifications(gas);
        PrefabUtility.RecordPrefabInstancePropertyModifications(gas.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(Map);
        Debug.Log("[Estate] Saved "+Map);
    }
    public static void FitKitchen(GasRoom room){
        var area=room.GetComponent<BoxCollider2D>();
        area.offset=Vector2.zero;area.size=new Vector2(9,4);
        room.roomArea=area;room.roomSize=area.size;room.roomCenterOffset=Vector2.zero;
    }
}
