using UnityEditor;
using UnityEngine;
using System.IO;

public static class BuildSidearm {
    const string folder="Assets/Resources/EscapeWeapons/";
    static Sprite Pixel(string name,string[] rows) {
        var t=new Texture2D(rows[0].Length,rows.Length);
        for(int y=0;y<rows.Length;y++)
        for(int x=0;x<t.width;x++){
            char c=rows[y][x];
            t.SetPixel(x,t.height-1-y,c==' '?Color.clear:c=='#'?new Color(.09f,.115f,.16f):
                c=='='?new Color(.51f,.63f,.71f):c=='+'?new Color(1,.57f,.12f):Color.white);
        }
        string file=folder+name+".png";
        File.WriteAllBytes(file,t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(file);
        var importer=(TextureImporter)AssetImporter.GetAtPath(file);
        importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Single;
        importer.spritePixelsPerUnit=32;
        importer.filterMode=FilterMode.Point;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled=false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(file);
    }
    static Transform Child(Transform parent,string name,float x,float y) {
        var obj=new GameObject(name).transform;
        obj.SetParent(parent,false);
        obj.localPosition=new Vector3(x,y);
        return obj;
    }
    static SpriteRenderer Draw(Transform o,Sprite s,int order) {
        var r=o.gameObject.AddComponent<SpriteRenderer>();
        r.sprite=s;r.sortingOrder=order;return r;
    }
    [MenuItem("ESCAPE/Build Sidearm Prefabs")]
    public static void Run() {
        Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();
        var sprite=Pixel("SidearmIcon",new[]{
            "  ##            ##  ",
            " ###################",
            " #==##============W#",
            " #==##=============#",
            " ###################",
            "  #+++# ## #        ",
            "  #+++#    #        ",
            " #+++######         ",
            " #+++#              ",
            " #####              "});
        var flash=Pixel("Spark",new[]{"  +    +   ","  ++ ++    ","++WWWW+++++","  ++ ++    ","  +    +   "});
        string wav=folder+"Shot.wav";
        using(var w=new BinaryWriter(File.Create(wav))) {
            int n=6400;
            w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746d66);
            w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(32000);w.Write(64000);
            w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(n*2);
            var rng=new System.Random(27);
            for(int i=0;i<n;i++){
                float t=i/32000f;
                w.Write((short)(16000*Mathf.Exp(-28*t)*(rng.NextDouble()*2-1+
                    .8*Mathf.Sin(6.283f*(190-650*t)*t))));
            }
        }
        AssetDatabase.ImportAsset(wav);
        var item=new GameObject("GroundSidearm");
        Draw(item.transform,sprite,12);
        item.AddComponent<BoxCollider2D>().size=new Vector2(.61f,.28f);
        var body=item.AddComponent<Rigidbody2D>();
        body.gravityScale=2;body.freezeRotation=true;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        item.AddComponent<WeaponPickup>();
        PrefabUtility.SaveAsPrefabAsset(item,folder+"GroundSidearm.prefab");
        Object.DestroyImmediate(item);
        var root=new GameObject("Sidearm");
        var gun=root.AddComponent<PlayerWeapon>();
        gun.display=Child(root.transform,"Facing",0,.08f);
        Draw(Child(gun.display,"Held",.37f,0),sprite,14);
        gun.muzzle=Child(gun.display,"Muzzle",.685f,.07f);
        gun.flash=Draw(Child(gun.muzzle,"Flash",.15f,0),flash,15);
        gun.flash.enabled=false;
        gun.display.gameObject.SetActive(false);
        gun.sound=root.AddComponent<AudioSource>();
        gun.sound.playOnAwake=false;gun.sound.volume=.52f;
        gun.sound.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(wav);
        gun.bullet=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyBullet.prefab").GetComponent<EnemyBullet>();
        if(!gun.bullet || !gun.sound.clip || !sprite || !flash)throw new System.Exception("Unbound asset");
        PrefabUtility.SaveAsPrefabAsset(root,folder+"Sidearm.prefab");
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[Weapon] Prefabs built");
    }
}
