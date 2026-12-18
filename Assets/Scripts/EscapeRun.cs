using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public sealed class EscapeRun : MonoBehaviour {
    public Font font;
    public GrayboxExit exit;
    public bool Read {get;private set;}
    public bool Knife {get;private set;}
    public bool Heard {get;private set;}
    public string Result {get;private set;}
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
    const float ListenRange=22f;
    struct Pulse {
        public Vector2 direction,center;
        public float size;
    }
    readonly List<Pulse> pulses=new List<Pulse>();
    Camera listenCamera;
    static readonly float[] waveform={.18f,.48f,.26f,.78f,1f,.55f,.32f,.62f,.24f};

    public bool Listen(){
        if(Result!=null||guards==null||health.IsDown||focus<25||Time.time<nextListen)return false;
        focus-=25;nextListen=Time.time+1;until=Time.time+3;Heard=true;
        RefreshPulses();
        Debug.Log("[Run] Listen: "+pulses.Count+" guards within "+ListenRange+"m");
        return true;
    }
    void RefreshPulses(){
        pulses.Clear();
        foreach(var g in guards){
            if(!g||!g.isActiveAndEnabled)continue;
            Vector2 delta=g.transform.position-transform.position;
            if(delta.sqrMagnitude>ListenRange*ListenRange)continue;
            float distance=delta.magnitude;
            // GUI y increases downwards in the side view.
            pulses.Add(new Pulse{
                direction=distance>.001f?new Vector2(delta.x,-delta.y)/distance:Vector2.zero,
                size=Mathf.Lerp(78,34,distance/ListenRange)
            });
        }
    }
    bool Free(Vector2 point,float size,int count){
        for(int i=0;i<count;i++){
            float gap=(size+pulses[i].size)*.5f+5;
            if((point-pulses[i].center).sqrMagnitude<gap*gap)return false;
        }
        return true;
    }
    void LayoutPulses(Vector2 origin,Vector2 bounds){
        for(int i=0;i<pulses.Count;i++){
            var pulse=pulses[i];
            var dir=pulse.direction;
            var axis=dir==Vector2.zero?Vector2.up:dir;
            var tangent=new Vector2(-axis.y,axis.x);
            float size=pulse.size;
            float pad=size*.55f+4;
            // Keep the indicator pointing along the real bearing even when
            // another source occupies the same lane or the view ends here.
            for(int slot=0;slot<=i*4+4;slot++){
                int lane=slot/2;
                int offset=lane%2==0?-lane/2:(lane+1)/2;
                Vector2 point=origin+axis*(112+slot%2*86)+tangent*(offset*86);
                point.x=Mathf.Clamp(point.x,pad,bounds.x-pad);
                point.y=Mathf.Clamp(point.y,pad,bounds.y-pad);
                pulse.center=point;
                if(Free(point,size,i))break;
            }
            pulses[i]=pulse;
        }
    }
    void DrawPulses(float scale){
        if(Event.current.type!=EventType.Repaint)return;
        if(!listenCamera)listenCamera=Camera.main;
        if(!listenCamera)return;
        Vector3 screen=listenCamera.WorldToScreenPoint(transform.position);
        Vector2 origin=new Vector2(screen.x,Screen.height-screen.y)/scale;
        float alpha=Mathf.Clamp01((until-Time.time)*3);
        var matrix=GUI.matrix;
        var previous=GUI.color;
        LayoutPulses(origin,new Vector2(Screen.width,Screen.height)/scale);
        for(int i=0;i<pulses.Count;i++){
            var pulse=pulses[i];
            var dir=pulse.direction;
            float size=pulse.size;
            GUI.matrix=matrix*Matrix4x4.TRS(pulse.center,
                Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg),Vector3.one*size);
            Color tint=Color.Lerp(new Color(.34f,.89f,1),new Color(1,.75f,.32f),(size-34)/44);
            tint.a=alpha;
            for(int j=0;j<waveform.Length;j++){
                float height=waveform[j]*(.53f+.12f*Mathf.Sin(Time.time*10-j*.85f));
                float x=(j-5.5f)*.074f;
                GUI.color=new Color(.04f,.08f,.13f,.9f*alpha);
                GUI.DrawTexture(new Rect(x-.026f,-height/2-.03f,.104f,height+.06f),Texture2D.whiteTexture);
                GUI.color=tint;
                GUI.DrawTexture(new Rect(x,-height/2,.052f,height),Texture2D.whiteTexture);
            }
            if(dir!=Vector2.zero){
                var local=GUI.matrix;
                for(int pass=0;pass<2;pass++){
                    float w=pass==0?.135f:.078f;
                    GUI.color=pass==0?new Color(.04f,.08f,.13f,.9f*alpha):tint;
                    for(int sign=-1;sign<=1;sign+=2){
                        GUI.matrix=local*Matrix4x4.TRS(new Vector3(.44f,0,0),Quaternion.Euler(0,0,sign*45),Vector3.one);
                        GUI.DrawTexture(new Rect(-.245f,-w/2,.245f+w/2,w),Texture2D.whiteTexture);
                    }
                }
            }
        }
        GUI.matrix=matrix;
        GUI.color=previous;
    }
    void End(string result){
        Result=result;Time.timeScale=0;
        Debug.Log("[Run] "+result);
    }
    public void Restart()=>Reload(gameObject.scene);
    public static void Reload(Scene scene){
        Time.timeScale=1;
        Debug.Log("[Run] Restart");
        #if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,new LoadSceneParameters(LoadSceneMode.Single));
        #else
        SceneManager.LoadScene(scene.buildIndex);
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
        if(Time.time<until)RefreshPulses();
        else pulses.Clear();
        if(Input.GetKeyDown(KeyCode.Q))Listen();
        if(Read&&Input.GetKeyDown(KeyCode.Tab)){reviewing=true;noteUntil=Time.time+7;}
        if(guards!=null)foreach(var g in guards){
            if(!g||!g.isActiveAndEnabled)continue;
            if(!warnedB&&g.name=="B1 entrance"){warnedB=true;Alert("院子里传来脚步声 · B 栋增援");}
            if(!warnedC&&g.name=="C1 entrance"){warnedC=true;Alert("后巷有人 · C 栋增援");}
        }
    }
    void Alert(string text){alert=text;alertUntil=Time.time+3;Debug.Log("[Run] "+text);}
    [System.Serializable]
    public sealed class PromptBars {
        public GameObject root,backdrop;
        public TMPro.TMP_Text status,quiet,warning,note,combat,controls,ending;
        public bool Ready=>root&&backdrop&&status&&quiet&&warning&&note&&combat&&controls&&ending;

        public static void Show(TMPro.TMP_Text label,bool visible,string value=null){
            var bar=label.transform.parent.gameObject;
            if(bar.activeSelf!=visible)bar.SetActive(visible);
            if(visible&&value!=null&&label.text!=value)label.text=value;
        }
    }
    public PromptBars prompts;
    bool useCanvas;
    void OnEnable(){
        useCanvas=prompts!=null&&prompts.Ready;
        if(useCanvas){
            prompts.root.SetActive(true);
            Debug.Log("[Run] Canvas prompt bars ready");
        }else if(gameObject.scene.name=="Level01_Playable")
            Debug.LogWarning("[Run] Missing prompt bindings, using legacy HUD");
    }
    void OnDisable(){
        if(useCanvas&&prompts.root)prompts.root.SetActive(false);
    }
    string StatusText(){
        float x=transform.position.x;
        string target=!Read&&x<8?"醒来 · E 阅读床边字条":!Knife&&x<8?"向右走到桌边 · E 拿刀":!Heard?"Q 聆听脚步":transform.position.y>10?"找楼梯上口 · E 进入，S 下楼":"向右穿过院落 · C 栋一楼绿色出口";
        if(GetComponent<GrayboxTraversal>().OnStairs)target="沿楼梯下行 · 到平台后继续向右";
        if(health.IsDown)target="已倒地 · 等待结局或 F9 重试";
        if(!Read&&Time.time-woke<3)target="A 栋 501 · 门外有人敲门。E 阅读字条";
        if(EscapeRules.Current&&EscapeRules.Current.AlertLevel>0)
            target=(EscapeRules.Current.AlertLevel==1?"[!] ":"[!!] ")+target;
        return target+"    |    "+(Knife?"已持刀":"徒手")+"    |    专注 "+(int)focus;
    }
    bool Quiet=>Time.time<until&&!health.IsDown&&pulses.Count==0;
    bool ShowingNote=>Time.time<noteUntil&&(transform.position.x<9||reviewing);
    void LateUpdate(){
        if(!useCanvas)return;
        bool playing=Result==null;
        var ui=prompts;
        if(ui.backdrop.activeSelf==playing)ui.backdrop.SetActive(!playing);
        PromptBars.Show(ui.ending,!playing,playing?null:Result+"\n按 Enter 再来一次");
        PromptBars.Show(ui.status,playing,playing?StatusText():null);
        PromptBars.Show(ui.quiet,playing&&Quiet);
        PromptBars.Show(ui.warning,playing&&!Quiet&&Time.time<alertUntil,alert);
        PromptBars.Show(ui.note,playing&&ShowingNote);
        PromptBars.Show(ui.combat,playing&&EscapeRules.Current);
        PromptBars.Show(ui.controls,playing);
    }
    void OnGUI(){
        GUI.depth=-50;
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if(scale<=0)return;
        var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        if(useCanvas){
            if(Result==null&&Time.time<until&&!health.IsDown)DrawPulses(scale);
            GUI.matrix=old;
            return;
        }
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
            Box(60,StatusText());
            if(Quiet)Box(110,"附近很安静");
            else if(Time.time<alertUntil)Box(110,alert);
            if(ShowingNote)Box(165,"我把你从楼道拖回来了。别开左边的窗，他们在楼下。\n刀在右手边。听脚步，穿过三栋楼，从 C 栋一楼后巷走。\n如果有人问起我，就说你从没醒过。",116);
            if(EscapeRules.Current)Box(612,"Ctrl \u6162\u8d70   Shift + \u9f20\u6807 \u7784\u51c6   S \u5411\u4e0b\u653b\u51fb   R \u6362\u5f39");
            Box(655,"E 互动   ↑↓ 切换   Q 聆听   左键近战 / 持枪时右键近战   Tab 字条   F9 重试");
            if(Time.time<until&&!health.IsDown)DrawPulses(scale);
        }
        GUI.matrix=old;
    }
}
