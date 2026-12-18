using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Batch only. Inject input into the existing controller, never simulate a second motor.
[InitializeOnLoad]
public static class PixelPlayChecks
{
    const string Key="pixel-player-stage";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static PixelPlayChecks(){if(Application.isBatchMode)EditorApplication.update+=Tick;}
    public static void InstallAndRun(){
        PixelPlayerSetup.Install();
        Run();
    }
    public static void Run(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        EditorSceneManager.OpenScene(PixelPlayerSetup.Path);
        SessionState.SetInt(Key,1);
        EditorApplication.isPlaying=true;
    }
    static PixelEstateLab previous;
    static void Tick(){
        int stage=SessionState.GetInt(Key,0);
        if(!EditorApplication.isPlaying||stage==0||Time.timeSinceLevelLoad<.55f)return;
        var lab=Object.FindObjectOfType<PixelEstateLab>();
        if(!lab||lab==previous)return;
        previous=lab;
        SessionState.SetInt(Key,0);
        lab.StartCoroutine(Guard(Check(lab,stage)));
    }
    static IEnumerator Guard(IEnumerator test){
        while(true){
            try{if(!test.MoveNext())yield break;}
            catch(System.Exception ex){Debug.LogException(ex);EditorApplication.Exit(2);yield break;}
            yield return test.Current;
        }
    }
    static void Require(bool valid,string name){
        if(!valid)throw new System.Exception("[PlayCheck] FAIL "+name);
        Debug.Log("[PlayCheck] PASS "+name);
    }
    static IEnumerator Check(PixelEstateLab lab,int stage){
        var actor=lab.player;
        var body=actor.GetComponent<Rigidbody2D>();
        var walk=actor.GetComponent<PlayerController>();
        var box=actor.GetComponent<BoxCollider2D>();
        var routes=lab.rules.routes;
        var space=routes?.Space;
        var path=new Queue<EstateRoutes.Step>();
        TerrainBlock.Cell Tile(int x,int y)=>lab.regions.SelectMany(r=>r.geometry.GetComponent<TerrainBlock>().Cells)
            .Single(c=>Vector2Int.FloorToInt(c.Position/PixelEstateLab.Pitch)==new Vector2Int(x,y));
        void Place(float x,int floor){
            body.velocity=Vector2.zero;
            body.position=space.Standing(x,floor);
            actor.transform.position=body.position;
            Physics2D.SyncTransforms();
        }
        var input=typeof(PlayerController).GetField("moveInput",Private);
        var keys=typeof(GrayboxTraversal).GetMethod("ReadKeys",Private);
        bool Plan(float x,int i,float y,int j)=>routes.Plan(space.Standing(x,i),space.Standing(y,j),path);
        if(stage==3){
            Require(lab.CurrentMode==PixelEstateLab.Mode.Destruction&&!actor.gameObject.activeSelf&&!lab.goal.gameObject.activeSelf
                &&Tile(23,5).Shape.enabled&&!Tile(24,5).Shape.isTrigger&&routes==null,"separate mouse lab");
            SessionState.SetInt(Key,4);
            lab.Retry(true);
            yield break;
        }
        Require(lab.CurrentMode==PixelEstateLab.Mode.Playable&&walk.enabled&&Mathf.Abs(body.position.x-16.75f)<.01f
            &&Mathf.Abs(box.bounds.min.y-2.5f)<.04f&&actor.FloorY==2.5f&&InteractionManager.Instance,
            "grounded spawn / interaction "+body.position);
        if(stage==4){
            Require(Tile(38,6).Shape.enabled&&Tile(33,4).Shape.enabled&&!lab.goal.Escaped,"playable restored");
            Debug.Log("[PlayCheck] COMPLETE");
            EditorApplication.Exit(0);
            yield break;
        }
        if(stage==2){
            Require(!Tile(38,6).Damaged&&!Tile(38,6).Broken&&Tile(33,4).Shape.enabled&&!lab.goal.Escaped,"retry resets lab");
            // Continuous run: spawn, shoot the door open and walk to the goal without warping.
            var sidearm=actor.GetComponentInChildren<PlayerWeapon>();
            for(int row=5;row<=8;row++){
                var panel=Tile(38,row);
                for(int shot=0;shot<2;shot++){
                    var aim=(panel.Position-body.position).normalized;
                    typeof(PlayerWeapon).GetField("direction",Private).SetValue(sidearm,aim);
                    Require(sidearm.Fire(),"aimed shot "+row);
                    yield return new WaitForSeconds(.35f);
                }
                Require(panel.Broken,"panel cleared "+row);
            }
            PixelEstateBuilder.Capture(lab.view,"Breach",1280,720);
            float finish=Time.time+1.78f;
            while(Time.time<finish){input.SetValue(walk,1f);yield return null;}
            Require(lab.goal.Escaped,"continuous armed run "+body.position);
            SessionState.SetInt(Key,3);
            lab.Retry(true);
            yield break;
        }
        Require(InteractionPromptUI.Instance.GetComponentInChildren<TMPro.TextMeshProUGUI>(true).font==lab.promptFont,
            "Chinese stair prompts");
        Require(actor.GetComponent<PlayerAttack>().attackPoint&&box.size==new Vector2(.8f,1.5f)
            &&walk.moveSpeed==6&&walk.jumpForce==10&&body.interpolation==RigidbodyInterpolation2D.Interpolate,
            "production actor");
        Require(!Physics2D.OverlapBoxAll(box.bounds.center,box.size,0).Any(c=>c.GetComponent<PixelLabFurniture>()),"no furniture overlap");
        Require(space.DeckHeight(0)==2.5f&&space.DeckHeight(1)==8.5f&&space.DeckHeight(2)==14.5f
            &&space.Grid(space.GridCenter(new Vector2Int(33,4)))==new Vector2Int(33,4),"grid and deck round trip");
        Require(Plan(16,0,10,0)&&routes.Plan(space.Foot(body.position),space.Standing(10,0),path),"open left");
        Place(16.75f,2);
        yield return new WaitForSeconds(.38f);
        Require(actor.FloorY==14.5f&&Mathf.Abs(box.bounds.min.y-14.5f)<.04f,"roof height");
        Place(16.75f,0);
        yield return new WaitForSeconds(.95f);
        Require(!Plan(16,0,23,0)&&!Plan(18.58f,0,18.73f,0),"closed right and partial box overlap");
        Require(Plan(16,0,17,1),"stair route");
        PixelEstateBuilder.Capture(lab.view,"Playable",1280,720);
        typeof(PlayerController).GetMethod("TryJump",Private).Invoke(walk,null);
        yield return new WaitForSeconds(.28f);
        Require(body.position.y>4.25f,"jump "+body.position);
        yield return new WaitForSeconds(.65f);
        Require(Mathf.Abs(box.bounds.min.y-2.5f)<.04f,"landing");
        float end=Time.time+1.25f;
        while(Time.time<end){input.SetValue(walk,-1f);yield return null;}
        Require(body.position.x<11&&lab.view.transform.position.x<14,"walk through left and camera "+body.position);
        Place(12,0);
        yield return new WaitForSeconds(.4f);
        Require(actor.TryInteract(),"enter stairs");
        end=Time.time+4;
        while(actor.OnStairs&&Time.time<end){keys.Invoke(actor,new object[]{true,false,false,false});yield return null;}
        yield return new WaitForSeconds(.45f);
        Require(!actor.OnStairs&&actor.FloorY==8.5f&&Mathf.Abs(box.bounds.min.y-8.5f)<.05f
            &&lab.view.transform.position.y>9,"ascend and camera "+body.position);
        PixelEstateBuilder.Capture(lab.view,"Upper",1280,720);
        Require(actor.TryInteract(),"enter descending");
        end=Time.time+4;
        while(actor.OnStairs&&Time.time<end){keys.Invoke(actor,new object[]{false,true,false,false});yield return null;}
        yield return new WaitForSeconds(.25f);
        Require(!actor.OnStairs&&actor.FloorY==2.5f&&Mathf.Abs(box.bounds.min.y-2.5f)<.05f,"descend "+body.position);

        end=Time.time+1.8f;
        while(Time.time<end){input.SetValue(walk,1f);yield return null;}
        Require(body.position.x>18.5f&&body.position.x<18.61f,"closed door "+body.position);
        var attack=actor.GetComponent<PlayerAttack>();
        // A foreground plant can intercept melee before the door.
        for(int i=0;i<5&&!Tile(38,6).Damaged;i++){
            typeof(PlayerAttack).GetMethod("Attack",Private).Invoke(attack,null);
            yield return new WaitForSeconds(.42f);
        }
        Require(Tile(38,6).Damaged,"blade damages door");
        // Standing clearance, including physics contact margin. Tile thickness is 0.5 m.
        var lintel=new GameObject("1 m test lintel").AddComponent<BoxCollider2D>();
        lintel.size=new Vector2(1,.5f);
        lintel.transform.position=new Vector2(19.5f,4.25f);
        Physics2D.SyncTransforms();
        for(int i=5;i<=7;i++)Tile(38,i).Hit(TerrainBlock.Impact.Shot,50);
        Require(!Plan(16,0,23,0),"1.5 m lintel blocked");
        end=Time.time+.5f;
        while(Time.time<end){input.SetValue(walk,1f);yield return null;}
        Require(body.position.x<18.61f,"1.5 m physical block "+body.position);
        lintel.transform.position+=Vector3.up*.5f;
        Physics2D.SyncTransforms();
        Tile(38,8).Hit(TerrainBlock.Impact.Shot,50);
        Require(Plan(16,0,23,0)&&!Plan(16,1,23,1),"2 m route after breach, upstairs unchanged");
        end=Time.time+1.55f;
        while(Time.time<end){input.SetValue(walk,1f);yield return null;}
        Require(body.position.x>26&&lab.goal.Escaped&&lab.Status==PixelEstateLab.State.Reached,"walk breach and goal "+body.position);
        Place(14.75f,1);
        yield return new WaitForSeconds(.5f);
        var gun=actor.GetComponentInChildren<PlayerWeapon>();
        for(int i=0;i<4;i++){
            typeof(PlayerWeapon).GetField("direction",Private).SetValue(gun,Vector2.down);
            Require(gun.Fire(),"downward shot");
            yield return new WaitForSeconds(.32f);
        }
        Require(Tile(29,16).Broken&&!Tile(29,16).Shape.enabled&&!Tile(30,16).Broken,"live bullets remove one tile");
        Require(!routes.Supported(body.position)&&!routes.Supported(space.Foot(body.position))
            &&routes.Supported(space.Standing(14.75f,0))&&Plan(14,1,16,1)&&actor.FloorY==8.5f
            &&box.bounds.min.y>8.49f,"bridge 0.5 m; exact support per floor");
        Place(15f,1);
        Tile(30,16).Hit(TerrainBlock.Impact.Blast,50);
        Require(Plan(14,1,15,0)&&path.Any(p=>p.drop),"1 m drop edge");
        Require(Plan(14,1,16,1)&&path.Any(p=>p.drop)&&path.Any(p=>p.stair!=null),"detour via stairs");
        Tile(25,6).Hit(TerrainBlock.Impact.Blast,50);
        Require(!Plan(14,1,16,1),"cut stair stops detour");
        yield return new WaitForSeconds(1.1f);
        Require(Mathf.Abs(box.bounds.min.y-2.5f)<.05f&&actor.FloorY==2.5f,"1 m physical drop "+body.position);
        Tile(33,4).Hit(TerrainBlock.Impact.Blast,50);
        Place(16.75f,0);
        Tile(34,4).Hit(TerrainBlock.Impact.Blast,50);
        Tile(32,4).Hit(TerrainBlock.Impact.Blast,50);
        yield return new WaitForSeconds(.45f);
        Require(box.bounds.min.y<2.1f,"foundation catches fall "+body.position);
        for(int y=2;y<=3;y++)for(int x=32;x<=34;x++)Tile(x,y).Hit(TerrainBlock.Impact.Blast,50);
        yield return new WaitForSeconds(.8f);
        Require(lab.Status==PixelEstateLab.State.Fallen&&!actor.gameObject.activeSelf,"fall below world");
        SessionState.SetInt(Key,2);
        lab.Retry();
    }
}
