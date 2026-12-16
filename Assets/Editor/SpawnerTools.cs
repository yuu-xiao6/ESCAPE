using UnityEditor;
using UnityEngine;
public static class SpawnerTools
{
    [MenuItem("GameObject/ESCAPE/Enemy Spawn Point",false,10)]
    static void Create(MenuCommand cmd){
        var point=new GameObject("Enemy Spawn Point");
        Undo.RegisterCreatedObjectUndo(point,"Create enemy spawn point");
        GameObjectUtility.SetParentAndAlign(point,cmd.context as GameObject);
        Vector3 p=SceneView.lastActiveSceneView?SceneView.lastActiveSceneView.pivot:Vector3.zero;
        point.transform.position=new Vector3(p.x,Mathf.Clamp(Mathf.Round(p.y/6),1,8)*6+.77f);
        point.AddComponent<EnemySpawner>();
        Selection.activeGameObject=point;
    }
}
