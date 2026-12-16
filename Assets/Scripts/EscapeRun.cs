using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text;

public sealed class EscapeRun : MonoBehaviour {
    public Font font;
    public GrayboxExit exit;
    public bool Read {get;private set;}
    public bool Knife {get;private set;}
    public bool Heard {get;private set;}
    public string Result {get;private set;}
    public string Echo {get;private set;}
    float focus=100,nextListen,until,downSince=-1,noteUntil;
    PlayerHealth health;
    PlayerAttack attack;
    bool reviewing;
    float woke;
    System.Collections.Generic.List<EnemyDetection> guards;
    bool warnedB,warnedC;
    string alert;
    float alertUntil;
    void Awake(){
        Time.timeScale=1;woke=Time.time;
        health=GetComponent<PlayerHealth>();attack=GetComponent<PlayerAttack>();
        Debug.Log("[Run] Awake A5");
    }
    System.Collections.IEnumerator Start(){
        yield return null;
        guards=EscapeRules.Current?EscapeRules.Current.guards:new System.Collections.Generic.List<EnemyDetection>(FindObjectsOfType<EnemyDetection>(true));
        if(!EscapeRules.Current)foreach(var g in guards)g.aimTime=g.gameObject.activeSelf?2.6f:1.85f;
        Debug.Log("[Run] Guards ready "+guards.Count);
    }
    public void Take(bool letter){
        if(letter){Read=true;noteUntil=Time.time+12;Debug.Log("[Run] Note read");}
        else if(!Knife){Knife=true;attack.attackRange+=.35f;attack.attackDamage++;Debug.Log("[Run] Knife ready");}
    }
    public bool Listen(){
        if(Result!=null||guards==null||health.IsDown||focus<25||Time.time<nextListen)return false;
        focus-=25;nextListen=Time.time+1;until=Time.time+3;Heard=true;
        var b=new StringBuilder();
        foreach(var g in guards){
            if(!g||!g.isActiveAndEnabled)continue;
            var d=g.transform.position-transform.position;
            if(d.sqrMagnitude>22*22)continue;
            b.Append(d.x>2?"右":d.x< -2?"左":"附近").Append(d.y>3?"上方":d.y< -3?"下方":"同层").Append(d.sqrMagnitude<64?" · 近   ":" · 远   ");
        }
        Echo=b.Length==0?"附近很安静":b.ToString();
        Debug.Log("[Run] Listen "+Echo);return true;
    }
    void End(string result){
        Result=result;Time.timeScale=0;
        Debug.Log("[Run] "+result);
    }
    public void Restart(){
        Time.timeScale=1;
        Debug.Log("[Run] Restart");
        #if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,new LoadSceneParameters(LoadSceneMode.Single));
        #else
        SceneManager.LoadScene(gameObject.scene.buildIndex);
        #endif
    }
    void OnDestroy(){if(Result!=null)Time.timeScale=1;}
    void Update(){
        if(Input.GetKeyDown(KeyCode.F9)||(Result!=null&&Input.GetKeyDown(KeyCode.Return))){Restart();return;}
        if(Result!=null)return;
        if(exit.Escaped){End("成功逃脱");return;}
        if(health.IsDead){End("逃脱失败");return;}
        if(health.IsDown){
            if(downSince<0)downSince=Time.time;
            if(guards!=null)foreach(var g in guards)if(g&&g.Captured){End("被捕");return;}
            if(Time.time-downSince>12)End("失去意识");
            return;
        }
        downSince=-1;
        if(transform.position.y<0){End("坠落");return;}
        focus=Mathf.Min(100,focus+Time.deltaTime*6);
        if(Input.GetKeyDown(KeyCode.Q))Listen();
        if(Read&&Input.GetKeyDown(KeyCode.Tab)){reviewing=true;noteUntil=Time.time+7;}
        if(guards!=null)foreach(var g in guards){
            if(!g||!g.isActiveAndEnabled)continue;
            if(!warnedB&&g.name=="B1 entrance"){warnedB=true;Alert("院子里传来脚步声 · B 栋增援");}
            if(!warnedC&&g.name=="C1 entrance"){warnedC=true;Alert("后巷有人 · C 栋增援");}
        }
    }
    void Alert(string text){alert=text;alertUntil=Time.time+3;Debug.Log("[Run] "+text);}
    void OnGUI(){
        GUI.depth=-50;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(scale<=0)return;
        var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        var style=new GUIStyle(GUI.skin.box){font=font,fontSize=21,alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=Color.white;
        void Box(float y,string text,float h=44){
            var area=new Rect(260,y,760,h);
            GUI.color=new Color(.035f,.075f,.1f,.94f);GUI.DrawTexture(area,Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(area,text,style);
        }
        if(Result!=null){
            GUI.color=new Color(0,0,0,.72f);GUI.DrawTexture(new Rect(0,0,Screen.width/scale,Screen.height/scale),Texture2D.whiteTexture);GUI.color=Color.white;
            style.fontSize=34;Box(245,Result+"\n按 Enter 再来一次",165);
        }else{
            float x=transform.position.x;
            string target=!Read&&x<8?"醒来 · E 阅读床边字条":!Knife&&x<8?"向右走到桌边 · E 拿刀":!Heard?"Q 聆听脚步":transform.position.y>10?"找楼梯上口 · E 进入，S 下楼":"向右穿过院落 · C 栋一楼绿色出口";
            if(GetComponent<GrayboxTraversal>().OnStairs)target="沿楼梯下行 · 到平台后继续向右";
            if(health.IsDown)target="已倒地 · 等待结局或 F9 重试";
            if(!Read&&Time.time-woke<3)target="A 栋 501 · 门外有人敲门。E 阅读字条";
            if(EscapeRules.Current&&EscapeRules.Current.AlertLevel>0)
                target=(EscapeRules.Current.AlertLevel==1?"[!] ":"[!!] ")+target;
            Box(60,target+"    |    "+(Knife?"已持刀":"徒手")+"    |    专注 "+(int)focus);
            if(Time.time<until)Box(110,"聆听   "+Echo);
            else if(Time.time<alertUntil)Box(110,alert);
            if(Time.time<noteUntil&&(x<9||reviewing))Box(165,"我把你从楼道拖回来了。别开左边的窗，他们在楼下。\n刀在右手边。听脚步，穿过三栋楼，从 C 栋一楼后巷走。\n如果有人问起我，就说你从没醒过。",116);
            if(EscapeRules.Current)Box(612,"Ctrl \u6162\u8d70   Shift + \u9f20\u6807 \u7784\u51c6   S \u5411\u4e0b\u653b\u51fb   R \u6362\u5f39");
            Box(655,"E 互动   ↑↓ 切换   Q 聆听   左键近战 / 持枪时右键近战   Tab 字条   F9 重试");
        }
        GUI.matrix=old;
    }
}
