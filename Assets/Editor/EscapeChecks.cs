using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using System.Collections;
using O=UnityEngine.Object;

[InitializeOnLoad]
public static partial class EscapeChecks
{
    const string Lab="Assets/Scenes/BlockLab.unity";
    const string Level="Assets/Scenes/Level01_Playable.unity";
    static EscapeChecks(){if(Application.isBatchMode)EditorApplication.update+=Tick;}
    static string Stage=>SessionState.GetString("escape-check","");
    public static void Run(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException("Batch tests only");
        var args=System.Environment.GetCommandLineArgs();
        string stage=args[System.Array.IndexOf(args,"-escapeStage")+1];
        if(stage=="suite"){
            stage="lab";
            SessionState.SetString("escape-rest","damage,terrain,ai,spawn,alarm,lift,compat,flank");
        }
        EditorSceneManager.OpenScene(stage=="lab"?Lab:Level);
        SessionState.SetString("escape-check",stage);
        EditorApplication.isPlaying=true;
    }
    static string next;
    static partial void Extra(string stage,ref IEnumerator test);
    static void Tick(){
        if(!EditorApplication.isPlaying)return;
        if(next!=null){
            SessionState.SetString("escape-check",next);next=null;
            Time.timeScale=1;
            EditorSceneManager.LoadSceneInPlayMode(Level,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            return;
        }
        if(Stage==""||Time.timeSinceLevelLoad<.38f)return;
        string stage=Stage;
        SessionState.SetString("escape-check","");
        Debug.Log("[CHECK] Begin "+stage);
        Time.timeScale=2;
        IEnumerator test=stage=="lab"?LabTest():null;
        Extra(stage,ref test);
        O.FindObjectOfType<EscapeRules>().StartCoroutine(Guard(test));
    }
    static IEnumerator Guard(IEnumerator test){
        var stack=new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(test);
        while(stack.Count>0){
            var current=stack.Peek();
            try {
                if(!current.MoveNext()){stack.Pop();continue;}
                if(current.Current is IEnumerator nested){stack.Push(nested);continue;}
            }catch(System.Exception e){Debug.LogError("[FAIL] "+e);EditorApplication.Exit(2);yield break;}
            yield return current.Current;
        }
        Debug.Log("[CHECK] PASS");
        var rest=SessionState.GetString("escape-rest","");
        if(rest.Length==0){EditorApplication.Exit(0);yield break;}
        var parts=rest.Split(',');
        next=parts[0];
        SessionState.SetString("escape-rest",string.Join(",",parts.Skip(1)));
    }
    static void Check(bool ok,string label){
        if(!ok)throw new System.Exception(label);
        Debug.Log("[CHECK] "+label);
    }
    static IEnumerator LabTest(){
        var blocks=O.FindObjectsOfType<TerrainBlock>().SelectMany(b=>b.Cells).ToArray();
        Check(blocks.Length==23,"deduplicated cells "+blocks.Length);
        var floor=blocks.First(t=>t.Deck&&t.Position.x==.5f);
        Check(!floor.Hit(TerrainBlock.Impact.Blade,2)&&!floor.Damaged,"concrete");
        var wood=blocks.First(t=>t.Material==TerrainBlock.MaterialKind.Wood);
        Check(wood.Hit(TerrainBlock.Impact.Blade,1)&&wood.Damaged,"wood");
        var wall=blocks.First(t=>!t.Deck&&t.Position.y<1);
        var bullet=O.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyBullet>("Assets/Prefabs/EnemyBullet.prefab"),new Vector3(0,.5f),Quaternion.identity);
        bullet.bulletSpeed=170;
        bullet.InitializePlayer(Vector2.right,null,1);
        yield return new WaitForSeconds(.12f);
        Check(!bullet && wall.Health==5,"swept hit at 170");
        var gas=new GameObject("Lab gas").AddComponent<GasRoom>();
        gas.transform.position=new Vector3(2,1);gas.gasLevel=100;
        Check(gas.TryIgnite()&&wall.Broken&&floor.Broken&&!floor.Shape.enabled,"gas blast");
        Check(!Physics2D.OverlapPoint(floor.Position)&&blocks.Count(t=>t.Broken)>3,"open hole");
        Check(!wood.Broken,"outside radius");
        var ball=new GameObject("Fall probe").AddComponent<Rigidbody2D>();
        ball.position=Vector2.up;ball.gameObject.AddComponent<CircleCollider2D>();
        yield return new WaitForSeconds(.8f);
        Check(ball.position.y<0,"physical fall");
    }
}
