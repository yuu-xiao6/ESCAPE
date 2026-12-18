using UnityEngine;
public class GrayboxCamera : MonoBehaviour
{
    public GrayboxTraversal player;
    public GrayboxExit exit;
    public EstateMover estate;
    Vector3 velocity;
    EstateSpace space;
    Camera lens;
    Vector2 mapSize;
    public void FollowLab(GrayboxTraversal actor,EstateSpace coordinates,Vector2 size){
        player=actor;
        space=coordinates;
        mapSize=size;
        lens=GetComponent<Camera>();
        transform.position=LabTarget();
    }
    Vector3 LabTarget(){
        lens.orthographicSize=Mathf.Min(5f,mapSize.y*.5f,mapSize.x*.5f/lens.aspect);
        float h=lens.orthographicSize,w=h*lens.aspect;
        Vector2 foot=space.Foot(player.transform.position);
        return new Vector3(Mathf.Clamp(foot.x,w,mapSize.x-w),
            Mathf.Clamp(foot.y+2.35f,h,mapSize.y-h),-10);
    }
    void LateUpdate(){
        var target=space!=null?LabTarget():new Vector3(player.transform.position.x,(estate?player.transform.position.y-.77f:player.FloorY)+2.35f,-10);
        transform.position=Vector3.SmoothDamp(transform.position,target,ref velocity,.16f);
    }
    void OnGUI(){
        if(space!=null)return;
        var style=new GUIStyle(GUI.skin.box){fontSize=18,alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=Color.white;
        string hint=player.Hint;
        GUI.Box(new Rect(12,12,Mathf.Min(560,Screen.width-24),38),
            exit.Escaped?(estate?"ESCAPED    /    C1":"ESCAPED    /    B1 ALLEY"):estate&&estate.Hidden?"HIDDEN     E   LEAVE":estate&&estate.Riding?"A / D   SLIDE     SPACE   JUMP":hint!=""?hint:"A / D   WALK      W / SPACE   JUMP      E   STAIRS",style);
    }
}
