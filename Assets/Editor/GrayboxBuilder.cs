using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;
using System.IO;

public static class GrayboxBuilder
{
    public const string PathName="Assets/Scenes/Level01_Graybox.unity";
    static GameObject ground;
    static Transform group;
    static TMP_FontAsset font;
    static readonly List<GrayboxTraversal.Flight> flights=new List<GrayboxTraversal.Flight>();
    static Color Ink(string hex){Color c;ColorUtility.TryParseHtmlString("#"+hex,out c);return c;}
    static GameObject Bar(string name,float x,float y,float w,float h,string color,int order=-8,bool solid=false){
        var o=new GameObject(name);
        o.transform.SetParent(group);
        o.transform.position=new Vector3(x,y,0);
        o.transform.localScale=new Vector3(w,h,1);
        var sr=o.AddComponent<SpriteRenderer>();
        sr.sprite=ground.GetComponent<SpriteRenderer>().sprite;
        sr.sharedMaterial=ground.GetComponent<SpriteRenderer>().sharedMaterial;
        sr.color=Ink(color);sr.sortingOrder=order;
        if(solid){o.layer=ground.layer;o.AddComponent<BoxCollider2D>().size=Vector2.one;}
        return o;
    }
    static void Sign(string text,float x,float y,float size=.42f){
        var t=new GameObject(text).AddComponent<TextMeshPro>();
        t.transform.SetParent(group);t.transform.position=new Vector3(x,y,0);
        t.font=font;t.text=text;t.fontSize=size*10;t.alignment=TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta=new Vector2(14,1);
        t.sortingOrder=-1;t.color=Ink("F9F2CF");
    }
    static void Room(string label,float a,float b,float y,string tone){
        float x=(a+b)/2;
        Bar(label,x,y+2.6f,b-a,5.2f,tone,-15);
        for(float i=a+.4f;i<b-.6f;i+=2.3f){
            Bar("Window",i+.6f,y+2.3f,1.15f,1.65f,"203642",-13);
            Bar("Glass",i+.6f,y+2.4f,.98f,1.28f,"58818B",-12);
            Bar("Frame",i+.6f,y+2.4f,.06f,1.28f,"273B48",-11);
        }
        Bar("Door header",a,y+4,.24f,2.5f,"101F2D",-6);
        Bar("Open jamb",a,y+1.37f,.12f,2.74f,"C0B994",-5);
        Sign(label,x,y+4.12f,.37f);
    }
    static void Flight(string label,float x,float y,float end,Collider2D deck){
        flights.Add(new GrayboxTraversal.Flight{label=label,bottom=new Vector2(x,y),top=new Vector2(end,y+6),upperDeck=deck});
        for(int i=0;i<20;i++){
            float u=(i+.5f)/20;
            Bar("Tread",Mathf.Lerp(x,end,u),y+6*u-.1f,Mathf.Abs(end-x)/20+.025f,.26f,"738698",-4);
        }
        for(int j=0;j<2;j++){
            float px=j==0?x:end,py=y+6*j;
            Bar("Landing",px,py-.07f,1.8f,.14f,"FFC36B",-2);
            Sign(j==0?"[E] UP":"[E] DOWN",px,py+2.15f,.31f);
        }
    }
    [MenuItem("ESCAPE/Create Level 01 Graybox")]
    public static void Build(){
        if(File.Exists(PathName)){Debug.LogWarning("[Graybox] Existing scene preserved");return;}
        for(int i=0;i<SceneManager.sceneCount;i++){
            var current=SceneManager.GetSceneAt(i);
            if(current.isDirty||string.IsNullOrEmpty(current.path)){
                Debug.LogWarning("[Graybox] Save open scenes before generation");return;
            }
        }
        var previous=EditorSceneManager.GetSceneManagerSetup();
        const string source="Assets/Scenes/Level01_Apartment.unity";
        if(!AssetDatabase.CopyAsset(source,PathName))throw new System.Exception("Copy failed");
        var scene=EditorSceneManager.OpenScene(PathName,OpenSceneMode.Single);
        var roots=scene.GetRootGameObjects();
        GameObject Find(string n)=>System.Array.Find(roots,o=>o.name==n);
        ground=Find("Ground");
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/Noto Sans SC SDF.asset");
        if(!ground.GetComponent<SpriteRenderer>().sprite||!font)throw new System.Exception("Missing Ground sprite or font");
        var p=Find("Player");p.transform.position=new Vector3(10,6.77f,0);
        p.GetComponent<Rigidbody2D>().interpolation=RigidbodyInterpolation2D.Interpolate;
        p.GetComponentInChildren<SpriteRenderer>().sortingOrder=5;
        var travel=p.AddComponent<GrayboxTraversal>();
        var camera=Find("Main Camera");
        Object.DestroyImmediate(camera.GetComponent<CameraFollow>());
        var cam=camera.GetComponent<Camera>();cam.orthographicSize=4.4f;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink("152433");
        camera.transform.position=new Vector3(10,8.35f,-10);
        var follow=camera.AddComponent<GrayboxCamera>();follow.player=travel;
        flights.Clear();
        group=new GameObject("Street").transform;
        Bar("Street slab",32,-.22f,64,.44f,"758694",-7,true);
        Sign("COURTYARD   /   B  >>",31,3);
        foreach(float x in new[]{-.25f,64.25f})Bar("Boundary",x,9,.5f,22,"0B1825",-6,true);
        foreach(bool a in new[]{true,false}){
            group=new GameObject(a?"A - West":"B - East").transform;
            float x=a?13:47;
            var mid=Bar("02 deck",x,5.82f,26,.36f,"8297A4",-7,true).GetComponent<Collider2D>();
            var high=Bar("03 deck",x,11.82f,26,.36f,"8297A4",-7,true).GetComponent<Collider2D>();
            Bar("Roof",x,17.4f,26,.4f,"748B98",-6,true);
            Bar("Closed second floor",a?25.85f:34.15f,9,.3f,6,"758694",-6,true).GetComponent<BoxCollider2D>().size=new Vector2(1,.95f);
            if(a){
                Room("A1   LOBBY",0,26,0,"324C62");
                Room("A2   NEIGHBOR",0,4,6,"3E6072");
                Room("A2   HOME",8,13,6,"38596A");
                Room("A2   HALL",13,26,6,"30485D");
                Room("A3   LANDING",0,19,12,"37566C");
                Sign("BALCONY",6,9.7f,.32f);
                Sign("<<  HIGH     /     LOW  >>",10,8.95f,.27f);
                Flight("A1 - A2",24,0,16,mid);
                Flight("A2 - A3",2,6,10,high);
            }else{
                Room("B1   FOYER",34,60,0,"514A54");
                Room("B2   HALL",34,52,6,"554E59");
                Room("B2   FLAT",52,60,6,"6A5758");
                Room("B3   LANDING",38,60,12,"574F5C");
                Flight("B1 - B2",58,0,50,mid);
                Flight("B2 - B3",48,6,40,high);
            }
        }
        group=new GameObject("Crossings").transform;
        // One continuous contact surface avoids side normals at deck seams.
        var spanDeck=Bar("Skybridge",30,11.82f,8,.36f,"9B8357",-7,true).GetComponent<BoxCollider2D>();
        spanDeck.size=new Vector2(7.5f,1);
        foreach(var flight in flights){
            if(flight.top.y!=12)continue;
            flight.upperDeck.enabled=false;
            flight.upperDeck=spanDeck;
        }
        Sign("SKYBRIDGE   >>",30,14.6f);
        foreach(var span in new[]{new Vector3(4,8,6),new Vector3(19,38,12)}){
            Bar("Rail",(span.x+span.y)/2,span.z+1,span.y-span.x,.09f,"9FAEB2");
            for(float x=span.x;x<span.y;x++)Bar("Post",x,span.z+.5f,.07f,1,"9FAEB2");
        }
        travel.flights=flights.ToArray();
        Sign("EXIT",62,3.5f);
        var gate=Bar("B1 Alley Exit",62,1.5f,1.8f,3,"297A66",-6);
        gate.AddComponent<BoxCollider2D>().isTrigger=true;
        follow.exit=gate.AddComponent<GrayboxExit>();
        foreach(var o in roots)
            if(o!=p&&o!=camera&&o.name!="Global Light 2D") Object.DestroyImmediate(o);
        if(!EditorSceneManager.SaveScene(scene,PathName))throw new System.Exception("Scene save failed");
        EditorSceneManager.RestoreSceneManagerSetup(previous);
        Debug.Log("[Graybox] Saved independent scene");
    }
}
