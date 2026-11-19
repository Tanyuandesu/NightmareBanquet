using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    public enum HellSchoolLightingProfile { Baseline, A, B, C }
    public struct HellSchoolLightingParameters
    {
        public float Radius, Ambient, Gain, Occlusion, MinimumEnemyVisibility;
        public static HellSchoolLightingParameters For(HellSchoolLightingProfile profile)
        {
            switch(profile){
                case HellSchoolLightingProfile.A:return new HellSchoolLightingParameters{Radius=3.8f,Ambient=.68f,Gain=.65f,Occlusion=.12f,MinimumEnemyVisibility=.90f};
                case HellSchoolLightingProfile.B:return new HellSchoolLightingParameters{Radius=3.2f,Ambient=.46f,Gain=1f,Occlusion=.22f,MinimumEnemyVisibility=.80f};
                case HellSchoolLightingProfile.C:return new HellSchoolLightingParameters{Radius=2.7f,Ambient=.28f,Gain=1.35f,Occlusion=.30f,MinimumEnemyVisibility=.72f};
                default:return new HellSchoolLightingParameters{Ambient=1,MinimumEnemyVisibility=1};
            }
        }
    }
    // World grid x/-z. RGB stores additive irradiance / 8 for A/B/C, alpha stores proximity AO.
    public sealed class HellSchoolLightingField
    {
        public const int Resolution=2;
        public int Size {get;}
        public int Width => Size*Resolution;
        public IReadOnlyList<Color32> Pixels => pixels;
        readonly Color32[] pixels;
        internal Color32[] PixelData => pixels;
        readonly HellMapGenerator map;
        public HellSchoolLightingField(HellMapGenerator map,HellSchoolArchitecturePlan architecture)
        {
            this.map=map;Size=map.Size;
            var sums=new float[Width*Width*3];
            foreach(var lamp in architecture.Lamps)Accumulate(lamp.Cell,sums,0,0,Size);
            pixels=new Color32[Width*Width];
            for(int y=0;y<Width;y++)for(int x=0;x<Width;x++){
                int i=y*Width+x;
                pixels[i]=new Color32(Encode(sums[i*3]),Encode(sums[i*3+1]),Encode(sums[i*3+2]),
                    (byte)(255*WallProximity((x+.5f)/Resolution,(y+.5f)/Resolution)));
            }
        }
        static byte Encode(float value){return (byte)Math.Min(255,Math.Max(0,Math.Round(value*255/8)));}
        public Color32[] CopyPixels(){return (Color32[])pixels.Clone();}
        public Color32[] LampPixels(Vector2Int lamp,out int originX,out int originY,out int cells)
        {
            cells=Math.Min(9,Size);
            originX=Math.Max(0,Math.Min(Size-cells,lamp.x-4));originY=Math.Max(0,Math.Min(Size-cells,lamp.y-4));
            var sums=new float[cells*cells*Resolution*Resolution*3];
            Accumulate(lamp,sums,originX,originY,cells);
            var data=new Color32[sums.Length/3];
            for(int i=0;i<data.Length;i++)data[i]=new Color32(Encode(sums[i*3]),Encode(sums[i*3+1]),Encode(sums[i*3+2]),0);
            return data;
        }
        void Accumulate(Vector2Int lamp,float[] sums,int ox,int oy,int cells)
        {
            int w=cells*Resolution;
            int x0=Math.Max(ox*Resolution,(lamp.x-4)*Resolution),x1=Math.Min((ox+cells)*Resolution,(lamp.x+5)*Resolution);
            int y0=Math.Max(oy*Resolution,(lamp.y-4)*Resolution),y1=Math.Min((oy+cells)*Resolution,(lamp.y+5)*Resolution);
            for(int y=y0;y<y1;y++)for(int x=x0;x<x1;x++){
                float wx=(x+.5f)/Resolution,wy=(y+.5f)/Resolution;
                if(map.IsWall(x/Resolution,y/Resolution)||!Visible(lamp,wx,wy))continue;
                int i=((y-oy*Resolution)*w+x-ox*Resolution)*3;
                float d2=(wx-lamp.x-.5f)*(wx-lamp.x-.5f)+(wy-lamp.y-.5f)*(wy-lamp.y-.5f);
                for(int p=1;p<=3;p++){
                    float radius=HellSchoolLightingParameters.For((HellSchoolLightingProfile)p).Radius;
                    float falloff=Math.Max(0,1-d2/(radius*radius));
                    sums[i+p-1]+=falloff*falloff;
                }
            }
        }
        // Supercover grid traversal. A ray exactly grazing a closed corner cannot illuminate the next room.
        public bool Visible(Vector2Int lamp,float x,float y)
        {
            int cx=lamp.x,cy=lamp.y,tx=(int)Math.Floor(x),ty=(int)Math.Floor(y);
            float dx=x-cx-.5f,dy=y-cy-.5f;
            int sx=Math.Sign(dx),sy=Math.Sign(dy);
            float stepX=sx==0?float.PositiveInfinity:1/Math.Abs(dx);
            float stepY=sy==0?float.PositiveInfinity:1/Math.Abs(dy);
            float nextX=.5f*stepX,nextY=.5f*stepY;
            while(cx!=tx || cy!=ty){
                if(Math.Abs(nextX-nextY)<.000001f){
                    if(map.IsWall(cx+sx,cy)||map.IsWall(cx,cy+sy))return false;
                    cx+=sx;cy+=sy;nextX+=stepX;nextY+=stepY;
                }else if(nextX<nextY){cx+=sx;nextX+=stepX;}
                else{cy+=sy;nextY+=stepY;}
                if(map.IsWall(cx,cy))return false;
            }
            return !map.IsWall(cx,cy);
        }
        float WallProximity(float x,float y)
        {
            int cx=(int)x,cy=(int)y;float distance=2;
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                int wx=cx+dx,wy=cy+dy;if(!map.IsWall(wx,wy))continue;
                float ax=Math.Max(0,Math.Max(wx-x,x-wx-1)),ay=Math.Max(0,Math.Max(wy-y,y-wy-1));
                distance=Math.Min(distance,(float)Math.Sqrt(ax*ax+ay*ay));
            }
            return Math.Max(0,1-distance/.8f);
        }
        public float Sample(Vector3 world,HellSchoolLightingProfile profile,bool actor=false,bool boss=false)
        {
            if(profile==HellSchoolLightingProfile.Baseline)return 1;
            var p=HellSchoolLightingParameters.For(profile);
            float light=Channel(SamplePixels(pixels,Size,0,0,world),(int)profile-1)*8;
            float ao=SamplePixels(pixels,Size,0,0,world).a/255f;
            float value=(p.Ambient+p.Gain*Response(light))*(1-p.Occlusion*ao);
            return actor?ProtectActor(value,boss?.88f:p.MinimumEnemyVisibility):value;
        }
        internal static float Response(float light){return 1.4f*(1-(float)Math.Exp(-Math.Max(0,light)*1.2f));}
        internal static float ProtectActor(float value,float minimum)
        {
            // Smooth highlight compression keeps the lamp response visible under overlapping light pools.
            if(value>1)value=1+.3f*(value-1)/(value-1+.3f);
            return Math.Max(minimum,value);
        }
        public static float Channel(Color32 c,int p){return (p==0?c.r:p==1?c.g:c.b)/255f;}
        public static Color32 SamplePixels(Color32[] data,int cells,int ox,int oy,Vector3 world)
        {
            float x=world.x-ox,y=-world.z-oy;
            int cx=(int)Math.Floor(x),cy=(int)Math.Floor(y);
            if(cx<0||cy<0||cx>=cells||cy>=cells)return new Color32();
            float u=Math.Max(0,Math.Min(1,(x-cx)*2-.5f)),v=Math.Max(0,Math.Min(1,(y-cy)*2-.5f));
            int i=cy*2*cells*2+cx*2,w=cells*2;
            var a=data[i];var b=data[i+1];var c=data[i+w];var d=data[i+w+1];
            return new Color32(Lerp(a.r,b.r,c.r,d.r,u,v),Lerp(a.g,b.g,c.g,d.g,u,v),
                Lerp(a.b,b.b,c.b,d.b,u,v),Lerp(a.a,b.a,c.a,d.a,u,v));
        }
        static byte Lerp(byte a,byte b,byte c,byte d,float u,float v)
        {return (byte)Math.Round((a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v);}
    }
}
