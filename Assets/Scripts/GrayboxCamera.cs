using UnityEngine;
public class GrayboxCamera : MonoBehaviour
{
    public GrayboxTraversal player;
    public GrayboxExit exit;
    public EstateMover estate;
    Vector3 velocity;
    void LateUpdate(){
        var target=new Vector3(player.transform.position.x,(estate?player.transform.position.y-.77f:player.FloorY)+2.35f,-10);
        transform.position=Vector3.SmoothDamp(transform.position,target,ref velocity,.16f);
    }
    void OnGUI(){
        var style=new GUIStyle(GUI.skin.box){fontSize=18,alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=Color.white;
        string hint=player.Hint;
        GUI.Box(new Rect(12,12,Mathf.Min(560,Screen.width-24),38),
            exit.Escaped?(estate?"ESCAPED    /    C1":"ESCAPED    /    B1 ALLEY"):estate&&estate.Hidden?"HIDDEN     E   LEAVE":estate&&estate.Riding?"A / D   SLIDE     SPACE   JUMP":hint!=""?hint:"A / D   WALK      W / SPACE   JUMP      E   STAIRS",style);
    }
}
