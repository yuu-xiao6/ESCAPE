// ESCAPE
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections;
using System.Linq;
using O=UnityEngine.Object;
using T=EstatePoint.Kind;
[InitializeOnLoad] public static class EstateProbe {
    static EstateProbe(){EditorApplication.update+=Tick;}
    static void Check(bool result,string label){
        Debug.Log("EST "+label+" "+result);
        if(!result){EditorApplication.Exit(1);throw new System.Exception(label);}
    }
    public static void Run(){
        if(!System.IO.File.Exists(EstateBuilder.Map))EstateBuilder.Build();
        const string test="Assets/Scenes/Estate_Test.unity";
        if(!System.IO.File.Exists(test))AssetDatabase.CopyAsset(EstateBuilder.Map,test);
        EditorSceneManager.OpenScene(test);
        SessionState.SetBool("estate",true);EditorApplication.isPlaying=true;
    }
    static void Tick(){
        if(!SessionState.GetBool("estate",false)||!Application.isPlaying||Time.time<.45f)return;
        SessionState.SetBool("estate",false);
        var a=O.FindObjectOfType<EstateMover>();Time.timeScale=3;a.StartCoroutine(Probe(a));
    }
    static IEnumerator Probe(EstateMover a){
        var rb=a.GetComponent<Rigidbody2D>();var stairs=a.GetComponent<GrayboxTraversal>();
        var points=O.FindObjectsOfType<EstatePoint>();
        Check(stairs.flights.Length==21&&Mathf.Abs(rb.position.y-30.77f)<.12f,"spawn "+rb.position+" stairs "+stairs.flights.Length);
        Check(points.Length==148&&points.All(p=>p.actor==a),"links "+points.Length);
        var hide=points.First(p=>Vector2.Distance(p.transform.position,rb.position)<.3f);
        var enemy=O.FindObjectOfType<EnemyDetection>();
        Check(hide.TryInteract()&&a.Hidden&&!enemy.HasLineOfSightToPlayer(),"hide");
        enemy.GetComponent<Rigidbody2D>().position=rb.position+Vector2.right*1.2f;
        enemy.GetComponent<EnemyPatrol>().BeginSearch(rb.position);
        yield return new WaitForSeconds(.2f);
        Check(!a.Hidden,"search");
        var kitchen=O.FindObjectOfType<GasCanister>();
        Check(kitchen.gasRoom.ContainsPoint(kitchen.transform.position),"gas area");
        kitchen.ToggleLeak();
        Check(kitchen.IsLeaking,"gas on");kitchen.ToggleLeak();
        Check(!kitchen.IsLeaking,"gas off");
        enemy.gameObject.SetActive(false);
        yield return Walk(a,23);
        yield return new WaitForSeconds(.35f);
        Check(points.First(p=>Vector2.Distance(p.transform.position,rb.position)<.4f).TryInteract(),"lift");
        yield return new WaitForSeconds(1.7f);
        Check(Mathf.Abs(rb.position.y-36.77f)<.1f,"lift arrival "+rb.position);
        rb.position=new Vector2(42,26.35f);yield return new WaitForSeconds(.15f);
        Check(a.Riding,"line");
        var slide=typeof(EstateMover).GetField("slideInput",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        float until=Time.time+.55f;
        while(Time.time<until){slide.SetValue(a,1f);yield return null;}
        Check(rb.position.x>43,"slide "+rb.position);
        a.Release(true);
        Check(rb.velocity.y>0&&rb.simulated,"jump");
        rb.velocity=Vector2.zero;rb.position=new Vector2(38,24.77f);
        yield return new WaitForSeconds(.5f);
        Check(a.Enter(points.First(p=>Vector2.Distance(p.transform.position,rb.position)<.4f),true),"AC");
        yield return new WaitForSeconds(1.7f);
        Check(Mathf.Abs(rb.position.y-18.77f)<.1f,"AC down "+rb.position);
        rb.position=new Vector2(19,18.77f);yield return new WaitForSeconds(.4f);
        Check(stairs.TryInteract(),"enter stairs");
        var key=typeof(GrayboxTraversal).GetMethod("ReadKeys",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        float stop=Time.time+4;
        while(stairs.OnStairs&&Time.time<stop){
            key.Invoke(stairs,new object[]{false,true,false,false});yield return null;
        }
        Check(!stairs.OnStairs&&Mathf.Abs(rb.position.y-12.77f)<.15f,"stair descent "+rb.position);
        yield return Walk(a,23);
        yield return new WaitForSeconds(.35f);
        Check(a.Enter(points.First(p=>Vector2.Distance(p.transform.position,rb.position)<.4f),true),"lift down");
        yield return new WaitForSeconds(1.7f);
        yield return Walk(a,153);
        Check(O.FindObjectOfType<GrayboxExit>().Escaped,"exit");
        rb.position=new Vector2(46,26.35f);rb.velocity=Vector2.zero;
        yield return new WaitForSeconds(.25f);
        Check(a.Riding,"second line");
        until=Time.time+3;
        while(a.Riding&&Time.time<until){slide.SetValue(a,1f);yield return null;}
        yield return new WaitForSeconds(.6f);
        Check(!a.active&&rb.position.x>=53&&Mathf.Abs(rb.position.y-24.77f)<.1f,"balcony "+rb.position);
        Debug.Log("EST PASS");EditorApplication.Exit(0);
    }
    static IEnumerator Walk(EstateMover a,float goal){
        var walk=a.GetComponent<PlayerController>();var rb=a.GetComponent<Rigidbody2D>();
        var axis=typeof(PlayerController).GetField("moveInput",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        var doors=O.FindObjectsOfType<BuildingPanel>();
        float stop=Time.time+40;
        while(rb.position.x<goal-.16f&&Time.time<stop){
            foreach(var d in doors)if(!d.Open&&Vector2.Distance(rb.position,d.InteractionPosition)<1.45f)d.TryInteract();
            axis.SetValue(walk,1f);yield return null;
        }
        axis.SetValue(walk,0f);
        Check(Mathf.Abs(rb.position.x-goal)<.6f,"walk "+rb.position);
    }
}
