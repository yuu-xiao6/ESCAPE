using System;
using System.Collections.Generic;
using UnityEngine;
using M=TerrainBlock.MaterialKind;

// Original cutaway artwork. Rectangles in the blueprint are measured in cells.
// The small patterns below are measured in pixels within ONE tile, origin bottom left.
internal sealed class PixelEstateArt
{
    public const int W=64,H=36,N=16;
    const int Width=W*N,Height=H*N;
    internal struct Tile {
        public string style;
        public int paint;
        public M kind;
        public bool solid,deck;
        public Color32 debris;
    }
    public Tile[,] map=new Tile[W,H];
    public Color32[] front=new Color32[Width*Height],back=new Color32[Width*Height];
    Color32[] pixels;
    int ox,oy;
    readonly System.Random dice=new System.Random(1337);
    int R(int n)=>dice.Next(n);
    const int Ink=0x161527;
    static Color32 C(int n)=>new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
    static int Mix(int a,int b,float t){
        Color32 c=Color32.Lerp(C(a),C(b),t);
        return (c.r<<16)|(c.g<<8)|c.b;
    }
    static int Dark(int c,float t)=>Mix(c,0x100f28,t);
    static int Lit(int c,float t)=>Mix(c,0xffebbd,t);
    void Box(int x,int y,int w,int h,int color){
        x+=ox;y+=oy;
        var c=C(color);
        for(int j=Math.Max(y,0);j<Math.Min(Height,y+h);j++)
        for(int i=Math.Max(x,0);i<Math.Min(Width,x+w);i++)pixels[j*Width+i]=c;
    }
    void Dot(int x,int y,int c)=>Box(x,y,1,1,c);
    void Sky(){
        pixels=back;
        for(int y=0;y<Height;y++){
            float t=Mathf.Floor(y/4f)*4/Height;
            int c=t<.67f?Mix(0x35274d,0xf88868,t/.67f):Mix(0xf88868,0x31316a,(t-.67f)/.33f);
            Box(0,y,Width,1,c);
        }
        for(int i=0;i<165;i++){
            int x=R(Width),y=420+R(156);
            Dot(x,y,0xffdeae);
            if(i%9==0){Box(x-1,y,3,1,0xffdcad);Box(x,y-1,1,3,0xffdcad);}
        }
        for(int y=-22;y<=22;y++){
            int k=(int)Math.Sqrt(22*22-y*y);
            Box(879-k,528+y,k*2,1,0xffefbc);
        }
        for(int i=0;i<39;i++){
            int x=R(Width),y=390+R(123),w=30+R(85);
            Box(x,y,w,2,0xff9f7d);Box(x+14,y+2,w/2,2,0xff9f7d);
        }
        for(int d=0;d<3;d++){
            int color=new[]{0x77476a,0x40365b,0x20203f}[d];
            for(int x=-4;x<Width;){
                int w=18+R(42),h=235+R(192)-d*83;
                Box(x,0,w,h,color);Box(x+3,h,w/2,R(9),color);
                if(R(2)==0){Box(x+10,h,1,26,color);Dot(x+10,h+26,0xff695e);}
                for(int y=4;y<h-7;y+=8)for(int u=4;u<w-5;u+=7)
                    if(R(4)==0)Box(x+u,y,3,4,R(4)==0?0xffba72:Lit(color,.16f));
                x+=w+2;
            }
        }
        for(int i=0;i<Width;i++){
            float t=i/(float)Width;
            Dot(i,Mathf.RoundToInt(578-38*Mathf.Sin(t*3.14f)-34*t),0x23203d);
            Dot(i,Mathf.RoundToInt(589-43*Mathf.Sin(t*3.14f)-38*t),0x23203d);
        }
        Box(0,0,Width,42,0x101026);
        for(int i=0;i<300;i++)Box(R(Width),R(42),3+R(42),1,R(2)==0?0x202043:0x332541);
    }
    void Room(int x,int y,int w,int baseColor,bool ceramic=false){
        int h=11*N;
        for(int j=0;j<h;j++)for(int i=0;i<w*N;i++){
            float edge=Mathf.Min(Mathf.Min(i,w*N-i),Mathf.Min(j,h-j));
            int c=Dark(baseColor,.44f*Mathf.Clamp01(1-edge/24));
            if(ceramic){
                if(i%12==0||j%12==0)c=Dark(c,.15f);
                else if(i%12==1||j%12==11)c=Lit(c,.03f);
            }else{
                if(i%8<2)c=Dark(c,.08f);
                if(j<41)c=Dark(baseColor,i%16<2?.48f:.32f);
                if(j==41||j==38)c=Dark(baseColor,.64f);
                if(j==40)c=Lit(baseColor,.11f);
                if(j>44&&Math.Abs(i%16-8)+Math.Abs(j%20-10)==3)c=Lit(c,.045f);
            }
            Dot(x*N+i,y*N+j,c);
        }
        Box(x*N,y*N,w*N,5,0x21192a);
    }
    void Glow(int x,int y,int radius,int color,float strength){
        for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++){
            int u=x*N+8+i,v=y*N+8+j;
            if(u<0||v<0||u>=Width||v>=Height)continue;
            float f=1-Mathf.Sqrt(i*i+j*j)/radius;
            if(f<=0)continue;
            int k=v*Width+u;
            pixels[k]=Color32.Lerp(pixels[k],C(color),Mathf.Round(30*f*f*strength)/30);
        }
    }
    void Put(int x,int y,int w,int h,string style,int paint,M kind=M.Furniture,bool solid=false,bool deck=false){
        for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)
            map[i,j]=new Tile{style=style,paint=paint,kind=kind,solid=solid,deck=deck};
    }
    void T(int x,int y,string style,int c,M kind=M.Furniture)=>Put(x,y,1,1,style,c,kind);
    void Window(int x,int y,int w,int h){
        Put(x,y,w,h,"trim",0x795453,M.Wood);
        for(int j=1;j<h-1;j++)for(int i=1;i<w-1;i++){
            int c=Mix(0x345481,0x5cc4d6,(j-1f)/(h-3));
            T(x+i,y+j,(i-j+6)%3==0?"glass":"pane",c,M.Glass);
        }
        Put(x,y,w,1,"stone",0xd69b67,M.Concrete);
        Glow(x+w/2,y+h/2,94,0x65cbef,.39f);
    }
    void Door(int x,int y){
        Put(x,y,3,6,"trim",0x673e39,M.Wood);
        Put(x+1,y,1,5,"wood",0xb86237,M.Wood);
        T(x+1,y+2,"knob",0xb86237,M.Wood);
        T(x+1,y+4,"glass",0xd79145,M.Glass);
    }
    const int StairX=24,StairY=5,Steps=12;
    void Layout(){
        Sky();
        Room(6,5,17,0x654248);Room(6,17,17,0x56405a);
        Room(24,5,14,0x39415a);Room(24,17,14,0x39415a);
        Room(39,5,13,0x356069,true);Room(39,17,13,0x77504a,true);
        Room(52,5,6,0x252339);Room(52,17,6,0x252339);
        for(int row=0;row<2;row++){
            int y=5+12*row;
            for(int x=5;x<=58;x+=53){
                Put(x,y,1,11,"brick",0xc45c3c,M.Brick,true);
                Put(x,y+3,1,4,"glass",0x6ac4da,M.Glass,true);
                Put(x,y+2,1,1,"stone",0xde9866,M.Concrete,true);
                Put(x,y+7,1,1,"stone",0xde9866,M.Concrete,true);
            }
            foreach(int x in new[]{23,38}){
                Put(x,y,1,11,"brick",0xac5242,M.Brick,true);
                Put(x,y,1,5,"wood",0xa35b32,M.Wood,true);
                Put(x,y+4,1,1,"pane",0xf2a642,M.Glass,true);
                Put(x,y+2,1,1,"knob",0xab6235,M.Wood,true);
                Put(x,y+5,1,1,"iron",0x59657b,M.Metal,true);
            }
            Put(1,y-1,62,1,"stone",0xc69f82,M.Concrete,true,true);
            foreach(int x in new[]{1,59}){
                Put(x,y+2,4,1,"iron",0x65748a,M.Metal);
                for(int j=0;j<4;j+=3)Put(x+j,y,1,2,"iron",0x485369,M.Metal);
            }
        }
        Put(4,28,56,1,"stone",0xd29f76,M.Concrete,true,true);
        Put(5,3,54,1,"brick",0x693b45,M.Brick,true);
        Put(5,2,54,1,"iron",0x39384c,M.Metal,true);
        for(int i=7;i<57;i+=8)Put(i,3,2,1,"vent",0x574959,M.Metal);
        Put(27,29,2,3,"brick",0xb95340,M.Brick);
        Put(27,32,2,1,"stone",0xaf806c,M.Concrete);
        // Only the shell and its apertures are cells. Props are built by PixelLabProps.
        Window(9,21,7,6);
        Window(12,10,7,5);
        Window(47,21,5,5);
        Window(40,10,5,5);
        // Stair treads and handrail have independent hits.
        Door(25,17);
        Window(30,21,6,6);
        for(int i=0;i<Steps;i++){
            int x=StairX+i,y=StairY+i;
            if(i>0)Put(x,y-1,1,1,"iron",0x555167,M.Metal,true);
            Put(x,y,1,1,"step",0xd19a61,M.Wood,true);
            if(i%3==0)Put(x,y+1,1,2,"iron",0x6b7b90,M.Metal);
            T(x,y+3,"rail",0xe69c42,M.Metal);
            if(i>0&&i%3!=0)T(x,y+2,"rail",0xb57131,M.Metal);
        }
        Put(StairX,StairY+Steps-1,Steps-1,1,"stone",0xc69f82,M.Concrete,true,true);
    }
    void Pattern(Tile tile){
        string s=tile.style;
        int c=Mix(tile.paint,Ink,R(8)/100f),lo=Dark(c,.46f),hi=Lit(c,.45f);
        Box(0,0,16,16,Dark(c,.72f));
        Box(1,1,14,14,c);Box(1,14,14,1,hi);Box(1,2,1,12,Lit(c,.18f));
        Box(1,1,14,2,lo);Box(14,2,1,12,Dark(c,.32f));
        switch(s){
        case "stone":case "step":
            Box(1,11,14,3,Lit(c,.23f));Box(1,14,14,1,Lit(c,.68f));
            Box(1,10,14,1,Dark(c,.32f));Box(3,4,10,5,Dark(c,.12f));
            for(int i=0;i<6;i++)Box(2+R(10),4+R(6),1+R(3),1,R(3)==0?hi:lo);
            Box(3,6,2,2,lo);Dot(3,7,hi);Box(11,6,2,2,lo);Dot(11,7,hi);
            break;
        case "brick":
            Box(1,7,14,1,lo);Box(1,6,14,1,Lit(c,.22f));
            Box(5,8,1,6,lo);Box(10,2,1,5,lo);
            Box(6,9,1,5,hi);Box(11,3,1,4,hi);
            for(int i=0;i<7;i++)Box(2+R(11),3+R(11),2,1,R(2)==0?Lit(c,.17f):Dark(c,.18f));
            break;
        case "iron":case "rail":case "vent":
            Box(2,3,12,2,Dark(c,.2f));Box(2,12,12,1,Lit(c,.19f));
            foreach(int x in new[]{2,12})foreach(int y in new[]{3,11}){Box(x,y,2,2,lo);Dot(x,y+1,hi);}
            if(s=="vent")for(int j=4;j<13;j+=2)Box(3,j,10,1,Ink);
            break;
        case "wood":case "knob":case "trim":
            for(int i=0;i<12;i++)Box(2+R(8),3+R(11),1+R(5),1,R(2)==0?Dark(c,.24f):Lit(c,.17f));
            if(s=="trim"){Box(1,4,14,2,lo);Box(1,10,14,2,hi);}
            if(s=="knob"){
                Box(3,3,10,10,lo);Box(4,4,8,8,c);
                Box(5,7,6,3,Ink);Box(6,8,4,2,0xffc158);
            }
            break;
        case "pane":
            Box(2,3,12,3,Dark(c,.23f));Box(2,9,12,4,Lit(c,.09f));
            Box(2,13,10,1,0x99dcdd);
            for(int i=0;i<5;i++){Dot(i+2,8+i,hi);Dot(i+9,3+i,Lit(c,.26f));}
            break;
        case "glass":
            Box(2,3,12,3,lo);Box(2,9,12,4,Lit(c,.11f));
            for(int i=2;i<12;i++){
                Box(i,i+1,2,2,0xa1edee);
                if(i<8)Dot(i+5,i,hi);
            }
            Box(2,13,10,1,0xd2ffef);
            break;
        }
    }
    // One silhouette in flight-local pixels. The existing quads still mask
    // individual hits. Leave the deck in front wherever it crosses the rail.
    void Staircase(){
        const int Oak=0x995136, Light=0xe09551, Edge=0x211929;
        const int Deep=0x633039, Honey=0xffc272, Iron=0x40536a;
        const int Run=Steps*N;
        var art=new Color32[Run*(Run+3*N)];
        void Fill(int x,int y,int w,int h,int color){
            for(int j=Math.Max(0,y);j<y+h;j++)
            for(int i=x;i<x+w;i++)art[j*Run+i]=C(color);
        }
        // Steel balusters behind the wooden side beam.
        for(int x=6;x<Run;x+=3*N){
            Fill(x-4,x,8,46,Edge);
            Fill(x-2,x,4,43,Iron);
            Fill(x-2,x,1,43,0x97adb3);
        }
        for(int x=0;x<Run;x++){
            int top=(x/8+1)*8;
            Fill(x,x-15,1,top-x+15,Edge);
            if(x>0&&x<Run-1){
                Fill(x,x-12,1,top-x+10,Deep);
                Fill(x,x-10,1,10,Oak);
                Fill(x,x-4,1,3,Light);
                Fill(x,x-1,1,1,Honey);
                if(x%8>0){
                    Fill(x,top-5,1,3,Light);
                    Fill(x,top-3,1,2,Honey);
                }
            }
            int rail=Math.Min(x,Run-12)+39;
            Fill(x,rail,1,9,Edge);
            if(x>0&&x<Run-1){
                Fill(x,rail+2,1,5,Oak);
                Fill(x,rail+5,1,2,Light);
                Fill(x,rail+7,1,1,Honey);
            }
        }
        void Newel(int x,int y,int h){
            Fill(x,y,12,h,Edge);
            Fill(x+2,y+2,8,h-4,Oak);
            Fill(x+2,y+2,2,h-4,Light);
            Fill(x,y+h-6,13,9,Edge);
            Fill(x+2,y+h-4,9,5,Light);
            Fill(x+2,y+h-1,9,2,Honey);
        }
        Newel(0,0,52);
        Newel(Run-N-13,Run,27);
        for(int x=0;x<Run;x++){
            for(int y=0;y<Run+3*N;y++){
                int u=StairX+x/N,v=StairY+y/N;
                int band=y/N-x/N;
                if(band< -1||band>3||map[u,v].style==null||map[u,v].deck)continue;
                front[(StairY*N+y)*Width+StairX*N+x]=art[y*Run+x];
            }
        }
        Debug.Log("[PixelEstate] Painted continuous oak staircase on existing damage masks");
    }
    public PixelEstateArt(){
        Layout();
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            if(map[x,y].style==null)continue;
            ox=x*N;oy=y*N;
            pixels=front;
            Pattern(map[x,y]);
            // Preserve the material swatch before cutting out the stair profile.
            map[x,y].debris=front[(oy+5)*Width+ox+3];
        }
        // Paint last to preserve the seeded patterns on all other tiles.
        Staircase();
    }
}
