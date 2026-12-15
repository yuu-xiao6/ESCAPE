using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using K=BuildingModule.Kind;

public class BuildingTools : EditorWindow
{
    public const string Library="Assets/Prefabs/Building/";
    public const string Demo="Assets/Scenes/Building_Test.unity";
    static readonly string[] Labels={"地板","墙壁","门墙","窗墙","门","窗户","楼梯","阳台","天花板","柱子"};
    enum Mode { Select, Place, Floor, Wall, Erase }
    Mode mode;
    K kind;
    bool snap=true,drag,mirror;
    float grid=.5f,angle;
    Vector2 scroll,anchor;
    [MenuItem("ESCAPE/Building Designer")]
    public static void Open()=>GetWindow<BuildingTools>("建筑工坊");
    void OnEnable()=>SceneView.duringSceneGui+=SceneGUI;
    void OnDisable()=>SceneView.duringSceneGui-=SceneGUI;
    static BuildingModule Selected => Selection.activeGameObject?Selection.activeGameObject.GetComponentInParent<BuildingModule>():null;
    void OnSelectionChange()=>Repaint();
    void OnGUI(){
        scroll=EditorGUILayout.BeginScrollView(scroll);
        GUILayout.Label("ESCAPE    /    建筑工坊",EditorStyles.boldLabel);
        if(Application.isPlaying){
            EditorGUILayout.HelpBox("退出 Play 模式后再编辑关卡。",MessageType.Info);
            EditorGUILayout.EndScrollView();return;
        }
        GUILayout.BeginHorizontal();
        if(GUILayout.Button("新建起步关卡"))NewLevel(true);
        if(GUILayout.Button("复制示例"))NewLevel(false);
        GUILayout.EndHorizontal();
        if(GUILayout.Button("检查楼梯与出生点"))ValidateLayout();
        EditorGUILayout.Space();
        snap=EditorGUILayout.Toggle("网格吸附",snap);
        grid=Mathf.Clamp(EditorGUILayout.FloatField("网格大小",grid),.05f,10);
        EditorGUI.BeginChangeCheck();
        mode=(Mode)GUILayout.Toolbar((int)mode,new[]{"编辑","放置","铺地","画墙","删除"});
        if(EditorGUI.EndChangeCheck())drag=false;
        EditorGUI.BeginChangeCheck();
        kind=(K)GUILayout.SelectionGrid((int)kind,Labels,2,GUILayout.Height(138));
        if(EditorGUI.EndChangeCheck()){mode=Mode.Place;drag=false;}
        angle=EditorGUILayout.FloatField("单件旋转 Z",angle);
        mirror=EditorGUILayout.Toggle("单件左右镜像",mirror);
        if(kind==K.Stair)EditorGUILayout.HelpBox("起点是楼梯底端，默认向右 8、向上 6。镜像后向左。两端须有水平楼板。",MessageType.Info);
        EditorGUILayout.HelpBox("Scene 视图左键放置，拖动铺地或画墙。Esc 返回编辑。选中后拖动青色手柄可吸附；Unity 原生 W/E/R 可自由移动、旋转和缩放。",MessageType.Info);
        var m=Selected;
        if(m&&!EditorUtility.IsPersistent(m)){
            GUILayout.Label("选中  /  "+m.name,EditorStyles.boldLabel);
            var t=m.transform;
            EditorGUI.BeginChangeCheck();
            var pos=EditorGUILayout.Vector2Field("位置",t.position);
            var scale=EditorGUILayout.Vector2Field("缩放",t.localScale);
            float z=EditorGUILayout.FloatField("旋转 Z",t.localEulerAngles.z);
            if(EditorGUI.EndChangeCheck()){
                Undo.RecordObject(t,"Edit module");
                t.position=Point(pos);t.localEulerAngles=new Vector3(0,0,z);
                t.localScale=new Vector3(scale.x,scale.y,1);Record(t);
            }
            var sg=m.GetComponent<SortingGroup>();
            EditorGUI.BeginChangeCheck();
            int order=EditorGUILayout.IntField("排序顺序",sg.sortingOrder);
            if(EditorGUI.EndChangeCheck()){Undo.RecordObject(sg,"Sort");sg.sortingOrder=order;Record(sg);}
            if(order>=5)EditorGUILayout.HelpBox("可能遮挡示例玩家，建议建筑排序小于 5。",MessageType.Warning);
            if(m.kind==K.Stair&&!m.ValidStair)EditorGUILayout.HelpBox("楼梯高度需大于 1 且不超过水平跨度。",MessageType.Warning);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("复制"))Duplicate(m,grid);
            if(GUILayout.Button("镜像")){Undo.RecordObject(t,"Mirror");var s=t.localScale;s.x=-s.x;t.localScale=s;Record(t);}
            if(GUILayout.Button("删除"))Remove(m);
            GUILayout.EndHorizontal();
        }
        if(GUILayout.Button("保存当前场景"))EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorGUILayout.EndScrollView();
    }
    static void Record(Object o){PrefabUtility.RecordPrefabInstancePropertyModifications(o);EditorUtility.SetDirty(o);}
    public static Vector2 Snap(Vector2 v,float step)=>new Vector2(Mathf.Round(v.x/step),Mathf.Round(v.y/step))*step;
    Vector2 Point(Vector2 v)=>snap?Snap(v,grid):v;
    public static void Move(Transform t,Vector2 p){
        Undo.RecordObject(t,"Move module");t.position=p;Record(t);
    }
    public static void Duplicate(BuildingModule m,float step){
        var copy=Object.Instantiate(m.gameObject,m.transform.parent);
        copy.name=m.name;copy.transform.position+=Vector3.right*step;
        Undo.RegisterCreatedObjectUndo(copy,"Copy module");Selection.activeGameObject=copy;
        Debug.Log("[Building] Copied "+copy.name);
    }
    public static void Remove(BuildingModule m){
        Debug.Log("[Building] Removed "+m.name);Undo.DestroyObjectImmediate(m.gameObject);
    }
    public static BuildingModule Place(K k,Vector2 at,float rotation=0,bool flip=false){
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Library+k+".prefab");
        if(!prefab)throw new FileNotFoundException("Building prefab "+k);
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetPositionAndRotation(at,Quaternion.Euler(0,0,rotation));
        if(flip)obj.transform.localScale=new Vector3(-1,1,1);
        Record(obj.transform);Undo.RegisterCreatedObjectUndo(obj,"Place "+k);
        return obj.GetComponent<BuildingModule>();
    }
    static Vector2 Step(K k,Vector2 delta)=>k==K.Floor?Vector2.right*(2*Mathf.Sign(delta.x)):Vector2.up*(3*Mathf.Sign(delta.y));
    static int Count(K k,Vector2 delta)=>Mathf.Clamp(1+Mathf.FloorToInt(k==K.Floor?Mathf.Abs(delta.x)/2:Mathf.Abs(delta.y)/3),1,256);
    public static void Paint(K k,Vector2 a,Vector2 b){
        Undo.IncrementCurrentGroup();int id=Undo.GetCurrentGroup();
        int n=Count(k,b-a);var step=Step(k,b-a);
        for(int i=0;i<n;i++)Place(k,a+step*i);
        Undo.CollapseUndoOperations(id);Debug.Log("[Building] Placed "+n+" "+k);
    }
    void SceneGUI(SceneView view){
        if(Application.isPlaying)return;
        var e=Event.current;
        if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){mode=Mode.Select;drag=false;e.Use();Repaint();}
        if(e.alt)return;
        if(mode==Mode.Select){
            var m=Selected;
            if(!m||EditorUtility.IsPersistent(m))return;
            var t=m.transform;Handles.color=Color.cyan;
            EditorGUI.BeginChangeCheck();
            Vector3 v=Handles.FreeMoveHandle(t.position,HandleUtility.GetHandleSize(t.position)*.11f,Vector3.zero,Handles.DotHandleCap);
            if(EditorGUI.EndChangeCheck())Move(t,Point(v));
            return;
        }
        var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if(!new Plane(Vector3.forward,0).Raycast(ray,out float distance))return;
        var p=Point(ray.GetPoint(distance));
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        if(e.type==EventType.MouseMove||e.type==EventType.MouseDrag)view.Repaint();
        if(e.type==EventType.Repaint && mode!=Mode.Erase){
            if(snap){
                Handles.color=new Color(.5f,.85f,1,.19f);
                for(int i=-12;i<=12;i++){
                    Handles.DrawLine(p+new Vector2(i,-12)*grid,p+new Vector2(i,12)*grid);
                    Handles.DrawLine(p+new Vector2(-12,i)*grid,p+new Vector2(12,i)*grid);
                }
            }
            var k=mode==Mode.Floor?K.Floor:mode==Mode.Wall?K.Wall:kind;
            var start=drag?anchor:p;
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Library+k+".prefab");
            if(prefab){
                int count=drag?Count(k,p-start):1;
                Handles.color=Color.cyan;
                var renderers=prefab.GetComponentsInChildren<SpriteRenderer>();
                for(int i=0;i<count;i++){
                    var frame=Matrix4x4.TRS(start+i*Step(k,p-start),Quaternion.Euler(0,0,mode==Mode.Place?angle:0),new Vector3(mode==Mode.Place&&mirror?-1:1,1,1));
                    foreach(var r in renderers)using(new Handles.DrawingScope(frame*r.transform.localToWorldMatrix))
                        Handles.DrawWireCube(Vector3.zero,Vector3.one);
                }
            }
        }
        if(e.button!=0)return;
        if(e.type==EventType.MouseDown){
            drag=false;
            if(mode==Mode.Place){
                var m=Place(kind,p,angle,mirror);
                Selection.activeGameObject=m.gameObject;
                Debug.Log("[Building] "+kind+" at "+p);
            }else if(mode==Mode.Erase){
                var go=HandleUtility.PickGameObject(e.mousePosition,false);
                var m=go?go.GetComponentInParent<BuildingModule>():null;
                if(m)Remove(m);
            }else{drag=true;anchor=p;}
            e.Use();
        }else if(drag&&e.type==EventType.MouseUp){
            Paint(mode==Mode.Floor?K.Floor:K.Wall,anchor,p);drag=false;e.Use();
        }
    }
    void NewLevel(bool blank){
        string path=EditorUtility.SaveFilePanelInProject("新关卡","Level_New","unity","请使用新文件名","Assets/Scenes");
        if(path.Length==0)return;
        if(File.Exists(path)){ShowNotification(new GUIContent("已存在，请改名"));return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        CreateLevel(path,blank);mode=Mode.Select;drag=false;
    }
    public static void CreateLevel(string path,bool blank){
        if(File.Exists(path)||!AssetDatabase.CopyAsset(Demo,path))throw new IOException("Cannot create "+path);
        var scene=EditorSceneManager.OpenScene(path);
        if(blank){
            foreach(var o in scene.GetRootGameObjects())
                if(o.GetComponent<BuildingModule>())Object.DestroyImmediate(o);
            Paint(K.Floor,new Vector2(-3,6),new Vector2(7,6));
            foreach(var o in scene.GetRootGameObjects())if(o.GetComponent<GrayboxExit>())o.transform.position=new Vector3(6,7);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if(SceneView.lastActiveSceneView){
            SceneView.lastActiveSceneView.in2DMode=true;
            SceneView.lastActiveSceneView.Frame(new Bounds(new Vector3(3,8),new Vector3(18,12,1)),true);
        }
        Debug.Log("[Building] Created "+path);
    }
    public static int ValidateLayout(){
        Physics2D.SyncTransforms();
        var tiles=new List<BuildingModule>();
        BuildingLayout player=null;
        foreach(var o in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()){
            tiles.AddRange(o.GetComponentsInChildren<BuildingModule>());
            if(o.GetComponentInChildren<BuildingLayout>())player=o.GetComponentInChildren<BuildingLayout>();
        }
        int issues=0;
        bool Covered(Vector2 p){
            float edge=p.x-1;
            for(int i=0;i<tiles.Count;i++){
                float old=edge;
                foreach(var m in tiles){
                    if(!m.IsDeck||!m.deck||!m.deck.enabled||Mathf.Abs(m.deck.transform.right.y)>.0001f)continue;
                    var b=m.deck.bounds;
                    if(Mathf.Abs(b.max.y-p.y)<.015f&&b.min.x<=edge+.001f)edge=Mathf.Max(edge,b.max.x);
                }
                if(edge>=p.x+1)return true;
                if(edge==old)break;
            }
            return false;
        }
        if(!player||!Covered(new Vector2(player.transform.position.x,6))||Mathf.Abs(player.transform.position.y-6.77f)>.12f){
            issues++;Debug.LogWarning("[Building] 请从起步关卡创建，玩家出生 Y=6.77，脚下楼板 Y=6。",player);
        }
        foreach(var m in tiles)if(m.kind==K.Stair&&(!m.ValidStair||!Covered(m.bottom.position)||!Covered(m.top.position))){
            issues++;Debug.LogWarning("[Building] 检查楼梯坡度及两端楼板，各端至少向左右延伸 1 单位。",m);
        }
        Debug.Log("[Building] 模块 "+tiles.Count+"，待检查 "+issues+" 项。");
        return issues;
    }
}
