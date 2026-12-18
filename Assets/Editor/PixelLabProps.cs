using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using M=TerrainBlock.MaterialKind;

// Lab-only colour studies. Coordinates are pixels, not terrain cells.
// An item uses a single sprite even when it has multiple colour bands.
internal sealed class PixelLabProps
{
    const int Side=512, Ppu=32, Ink=0x211929, Oak=0x995136, Light=0xe09551;
    const string Path="Assets/PixelEstateLab/Placeholders.asset";
    readonly Color32[] pixels=new Color32[Side*Side];
    readonly Transform parent=new GameObject("Furniture").transform;
    readonly Dictionary<string,Sprite> sprites;
    readonly Texture2D atlas;
    readonly List<(Transform root,float offset,float scale)> lamps=new List<(Transform,float,float)>();
    int u=1,v=1,row,w,h;
    PixelLabProps(){
        atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        if(!atlas){
            atlas=new Texture2D(Side,Side,TextureFormat.RGBA32,false);
            atlas.name="Lab colour blocks";
            atlas.filterMode=FilterMode.Point;atlas.wrapMode=TextureWrapMode.Clamp;
            AssetDatabase.CreateAsset(atlas,Path);
        }
        sprites=AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Sprite>().ToDictionary(s=>s.name);
    }
    static Color32 ColorOf(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    void Fill(int x,int y,int width,int height,int color){
        if(x<0||y<0||x+width>w||y+height>h)throw new System.Exception("Swatch outside footprint");
        for(int j=y;j<y+height;j++)for(int i=x;i<x+width;i++)pixels[(v+j)*Side+u+i]=ColorOf(color);
    }
    void Box(int x,int y,int width,int height,int color){
        Fill(x,y,width,height,Ink);
        Fill(x+2,y+2,width-4,height-4,color);
    }
    void Body(int color)=>Box(0,0,w,h,color);
    void Add(string name,int x,int y,int width,int height,M material,string style,bool hide=false){
        w=width;h=height;
        if(u+w>=Side){u=1;v+=row+2;row=0;}
        if(v+h>=Side)throw new System.Exception("Lab swatch sheet full");
        Draw(style);
        var rect=new Rect(u,v,w,h);
        if(!sprites.TryGetValue(name,out var sprite)||sprite.rect!=rect){
            sprite=Sprite.Create(atlas,rect,new Vector2(.5f,.5f),Ppu,0,SpriteMeshType.FullRect);
            sprite.name=name;AssetDatabase.AddObjectToAsset(sprite,atlas);
        }
        u+=w+2;row=Mathf.Max(row,h);
        var go=new GameObject(name);
        go.transform.SetParent(parent,false);
        go.transform.position=new Vector3((x+w*.5f)/Ppu,(y+h*.5f)/Ppu,0);
        var box=go.AddComponent<BoxCollider2D>();
        box.size=new Vector2(w,h)/Ppu;box.isTrigger=true;
        var item=go.AddComponent<PixelLabFurniture>();
        item.material=material;
        var visual=new GameObject("FurnitureVisual");
        visual.transform.SetParent(go.transform,false);
        item.visual=visual.AddComponent<SpriteRenderer>();
        item.visual.sortingOrder=2;
        item.SetSprite(sprite);
        if(style=="lamp")lamps.Add((go.transform,.16f,3.5f));
        if(style=="pendant")lamps.Add((go.transform,.22f-box.size.y/2,4.4f));
        if(hide)go.AddComponent<EstatePoint>().kind=EstatePoint.Kind.Hide;
    }
    // Keep the warm falloff with its fixture, never baked into the wallpaper.
    void Lamps(){
        const int n=48;
        int y0=v+row+2;
        if(y0+n>Side)throw new System.Exception("Lab lamp outside atlas");
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float a=Mathf.Clamp01(1-new Vector2(x-23.5f,y-23.5f).magnitude/24);
            pixels[(y0+y)*Side+x]=new Color32(255,144,55,(byte)(210*a*a));
        }
        if(!sprites.TryGetValue("Warm falloff",out var glow)){
            glow=Sprite.Create(atlas,new Rect(0,y0,n,n),Vector2.one*.5f,Ppu,0,SpriteMeshType.FullRect);
            glow.name="Warm falloff";AssetDatabase.AddObjectToAsset(glow,atlas);
        }
        foreach(var lamp in lamps){
            var light=new GameObject("Lamp glow").AddComponent<SpriteRenderer>();
            light.sprite=glow;light.sortingOrder=-5;
            light.transform.SetParent(lamp.root,false);
            light.transform.localPosition=Vector3.up*lamp.offset;
            light.transform.localScale=Vector3.one*lamp.scale;
        }
    }
    public static void Bake(){
        var sheet=new PixelLabProps();
        sheet.Layout();sheet.Lamps();
        sheet.atlas.SetPixels32(sheet.pixels);sheet.atlas.Apply();
        EditorUtility.SetDirty(sheet.atlas);
        Debug.Log("[PixelFurniture] Baked "+sheet.parent.childCount+" whole objects");
    }
    void Layout(){
        Add("Bed",111,272,143,51,M.Furniture,"bed",true);
        Add("Nightstand",257,272,34,31,M.Wood,"cabinet");
        Add("Reading lamp",264,303,20,24,M.Glass,"lamp");
        Add("Wardrobe",305,272,53,102,M.Wood,"wardrobe",true);
        Add("Clock",318,400,23,23,M.Metal,"clock");
        Add("Bookcase",111,80,50,100,M.Wood,"shelf");
        Add("Sofa",171,80,130,54,M.Furniture,"sofa",true);
        Add("End table",305,80,34,31,M.Wood,"cabinet");
        Add("Plant",303,111,38,42,M.Furniture,"plant");
        Add("Fridge",626,272,44,98,M.Metal,"fridge");
        Add("Oven",673,272,34,46,M.Metal,"oven");
        Add("Kitchen sink",708,272,43,54,M.Metal,"sink");
        Add("Wall cabinet",682,364,66,32,M.Wood,"cabinet");
        Add("Table",754,272,48,41,M.Wood,"table");
        Add("Chair",804,272,26,56,M.Wood,"chair");
        Add("Bath",625,80,68,43,M.Metal,"bath");
        Add("Washer",696,80,37,47,M.Metal,"washer");
        Add("Basin",736,80,36,52,M.Metal,"sink");
        Add("Mirror",737,142,34,46,M.Glass,"mirror");
        Add("Toilet",779,80,43,54,M.Metal,"toilet");
        Add("Lift 1",834,80,92,156,M.Metal,"lift");
        Add("Lift 2",834,272,92,156,M.Metal,"lift");
        Add("AC west",16,192,62,30,M.Metal,"ac");
        Add("AC east",946,384,62,30,M.Metal,"ac");
        Add("AC roof A",674,464,62,30,M.Metal,"ac");
        Add("AC roof B",752,464,62,30,M.Metal,"ac");
        Add("Water tank",129,464,141,92,M.Metal,"tank");
        Add("Roof vent",864,464,32,29,M.Metal,"vent");
        Add("Landing plant",450,272,38,42,M.Furniture,"plant");
        Add("Hall plant",564,80,38,42,M.Furniture,"plant");
        Add("Crate",462,80,48,38,M.Wood,"crate");
        Add("Hall sign",576,144,16,16,M.Metal,"sign");
        Add("Landing sign",576,368,16,16,M.Metal,"sign");
        Add("Bedroom light",110,402,20,46,M.Glass,"pendant");
        Add("Lounge light",318,210,20,46,M.Glass,"pendant");
        Add("Kitchen light",718,416,20,32,M.Glass,"pendant");
        Add("Bathroom light",782,210,20,46,M.Glass,"pendant");
        Add("Landing light",414,402,20,46,M.Glass,"pendant");
        Add("Stair light",576,210,16,46,M.Glass,"pendant");
    }
    void Draw(string style){
        const int Cream=0xffedc5,Metal=0xa1b5bb,Shade=0x40536a,Gold=0xffc25b;
        switch(style){
        case "bed":
            Box(0,0,13,h,Oak);Box(8,0,w-8,17,Oak);
            Box(10,14,w-10,18,Cream);Box(15,30,33,10,Cream);
            Box(46,11,w-46,23,0xcd3547);Fill(48,28,w-50,4,0xff7560);
            Fill(48,13,9,19,0xfab986);break;
        case "sofa":
            Box(7,3,w-14,h-3,0x207870);Box(1,0,w-2,18,0x154453);
            Box(14,15,w-28,12,0x56bdb1);
            Box(14,25,21,20,Gold);Box(w-35,25,21,20,0xe75c49);
            Box(0,6,17,26,0x32998f);Box(w-17,6,17,26,0x32998f);break;
        case "wardrobe":case "cabinet":
            Body(Oak);Fill(2,h-6,w-4,4,Light);
            if(style=="wardrobe"||w>50){
                Fill(w/2-1,3,2,h-8,0x542939);
                Fill(w/2-6,h/2,3,7,Gold);Fill(w/2+3,h/2,3,7,Gold);
            }else Fill(w/2-4,h/2,8,3,Gold);
            break;
        case "shelf":
            Body(Oak);
            for(int y=8;y<h-18;y+=22){
                Fill(4,y,w-8,17,0x432537);
                Fill(6,y,7,15,0xca5d45);Fill(14,y,9,13,0x6696a0);
                Fill(24,y,6,16,Gold);Fill(31,y,9,12,0x579478);
            }
            break;
        case "fridge":
            Body(0xc0d9d1);Fill(2,56,w-4,3,Shade);
            Fill(w-9,36,4,16,Shade);Fill(w-9,63,4,10,Shade);
            Fill(7,75,9,9,0xf59d4c);break;
        case "oven":case "washer":
            Body(style=="washer"?0xd2e0d8:Metal);
            Fill(3,h-10,w-6,6,Shade);Fill(6,h-8,8,2,Gold);
            if(style=="oven"){Box(4,5,w-8,25,Shade);Fill(9,10,w-18,4,0xe66d3b);}
            else{Box(6,9,25,18,Shade);Fill(9,6,19,24,Shade);Fill(12,11,13,14,0x76b6ce);}
            break;
        case "sink":
            Box(2,0,w-4,h-18,0x407d84);Box(0,h-21,w,11,Cream);
            Fill(w/2,h-10,4,10,Metal);Fill(w/2-6,h-4,8,4,Metal);break;
        case "table":
            Box(4,0,8,h,Oak);Box(w-12,0,8,h,Oak);Box(0,h-10,w,10,Light);break;
        case "chair":
            Box(2,0,7,23,Oak);Box(w-9,0,9,h,Oak);Box(0,17,w,10,0xc34d3b);break;
        case "toilet":
            Box(10,0,24,17,Metal);Box(w-16,21,16,h-21,Cream);
            Box(2,12,w-4,14,Cream);Box(0,24,w,7,Metal);break;
        case "bath":
            Box(4,0,w-8,23,Metal);Box(0,19,w,10,Cream);
            Fill(7,29,w-14,4,0x72cdd4);Fill(3,29,4,14,Metal);Fill(6,39,7,4,Metal);break;
        case "mirror":Body(0x6fc3ce);Fill(5,h-8,w-10,3,0xb1e7df);break;
        case "lift":
            Body(Shade);Box(11,0,w-22,h-21,Metal);
            Fill(w/2-2,1,4,h-24,Ink);Fill(13,2,w-26,6,0x73889b);
            Fill(23,h-17,w-46,12,Ink);
            Fill(31,h-13,10,4,0x71edce);Fill(51,h-13,10,4,Gold);
            Fill(3,53,7,15,Ink);Fill(5,62,3,4,Gold);break;
        case "ac":
            Body(0xc5cabc);Box(5,5,20,20,Shade);
            Fill(13,6,4,18,Metal);Fill(6,13,18,4,Metal);
            for(int y=6;y<h-4;y+=4)Fill(31,y,w-36,2,Shade);break;
        case "tank":
            Box(12,0,12,37,Shade);Box(w-24,0,12,37,Shade);
            Box(0,29,w,57,Oak);Box(8,83,w-16,9,Shade);
            Fill(2,39,w-4,5,Shade);Fill(2,71,w-4,5,Shade);break;
        case "vent":
            Body(Shade);for(int y=5;y<h-4;y+=5)Fill(4,y,w-8,2,Metal);break;
        case "plant":
            Box(8,0,22,17,0xc75f3b);Fill(17,17,5,25,0x96bc55);
            Fill(0,23,18,11,0x569a57);Fill(20,19,18,10,0x72a94d);break;
        case "lamp":case "pendant":
            if(style=="lamp"){Fill(w/2-2,0,4,14,Ink);Fill(2,0,w-4,3,Ink);}
            else Fill(w/2-1,10,2,h-10,Ink);
            int bottom=style=="lamp"?10:0;
            Box(0,bottom,w,14,Gold);Fill(2,bottom+2,w-4,4,Cream);break;
        case "crate":Body(Oak);Fill(2,h-8,w-4,5,Light);Fill(2,4,w-4,4,Light);break;
        case "sign":Body(0x196455);for(int i=0;i<5;i++)Fill(11-i*2,7-i,2,i*2+2,0x67ffb5);break;
        case "clock":Body(Cream);Fill(10,10,2,9,Ink);Fill(10,10,7,2,Ink);break;
        default:throw new System.ArgumentException(style);
        }
    }
}
