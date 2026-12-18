using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using U=UnityEngine.Object;

public static class PixelPlayerSetup
{
    public const string Path="Assets/Scenes/PixelEstateLab.unity";

    // Called in a disposable copy. Do not rebuild artwork to install the actor.
    public static void Install(){
        if(!Application.isBatchMode)throw new System.InvalidOperationException();
        var scene=EditorSceneManager.OpenScene(Path);
        Configure(U.FindObjectOfType<PixelEstateLab>());
        if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Lab save failed");
        Debug.Log("[PixelEstate] Saved playable entrance");
    }
    public static void Configure(PixelEstateLab lab){
        lab.promptFont=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/Noto Sans SC SDF.asset");
        if(!lab.promptFont)throw new System.Exception("Missing Chinese interaction font");
        EditorUtility.SetDirty(lab);
        if(lab.player)return;
        var source=EditorSceneManager.OpenScene("Assets/Scenes/Level01_Playable.unity",OpenSceneMode.Additive);
        try{
            var original=source.GetRootGameObjects().Single(o=>o.GetComponent<PlayerController>());
            var actor=U.Instantiate(original);
            SceneManager.MoveGameObjectToScene(actor,lab.gameObject.scene);
            actor.name=original.name;
            actor.SetActive(false);
            // Keep the authored movement, visuals, attack point and body.
            // Exclude mission-specific scripts and the production building layout.
            foreach(var c in actor.GetComponents<MonoBehaviour>())
                if(c is BuildingLayout||c is EscapeRun||c is Lighter)U.DestroyImmediate(c);
            var visual=actor.transform.Find("Visual").GetComponent<SpriteRenderer>();
            visual.sortingOrder=5;
            lab.player=actor.GetComponent<GrayboxTraversal>();
            lab.player.flights=new GrayboxTraversal.Flight[0];
            lab.spawn=new GameObject("Spawn | 1F").transform;
            lab.spawn.position=new Vector2(16.75f,2.5f);
            actor.transform.position=lab.spawn.position+Vector3.up*actor.GetComponent<BoxCollider2D>().size.y*.5f;
            var goal=new GameObject("Goal | 1F");
            goal.transform.position=new Vector2(26.25f,3.25f);
            goal.transform.localScale=new Vector3(.4f,1.5f,1);
            lab.goal=goal.AddComponent<GrayboxExit>();
            goal.AddComponent<BoxCollider2D>().isTrigger=true;
            var marker=goal.AddComponent<SpriteRenderer>();
            marker.sprite=visual.sprite;
            marker.sortingOrder=4;
            marker.color=new Color(.2f,1,.55f,.85f);
            goal.SetActive(false);
            EditorUtility.SetDirty(lab);
            Debug.Log("[PixelEstate] Copied "+string.Join(", ",actor.GetComponents<Component>().Select(c=>c.GetType().Name)));
        }finally{
            EditorSceneManager.CloseScene(source,true);
        }
    }
}
