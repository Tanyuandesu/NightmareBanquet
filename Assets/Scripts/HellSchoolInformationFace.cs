using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    // Original 5x7 glyphs. Each horizontal run is one quad in the existing prop mesh.
    internal static class HellSchoolInformationFace
    {
        static readonly Dictionary<char,byte[]> Glyph = new Dictionary<char,byte[]>
        {
            {'0',new byte[]{14,17,19,21,25,17,14}},
            {'1',new byte[]{4,12,4,4,4,4,14}},
            {'2',new byte[]{14,17,1,2,4,8,31}},
            {'3',new byte[]{30,1,1,14,1,1,30}},
            {'4',new byte[]{2,6,10,18,31,2,2}},
            {'5',new byte[]{31,16,16,30,1,1,30}},
            {'6',new byte[]{14,16,16,30,17,17,14}},
            {'7',new byte[]{31,1,2,4,8,8,8}},
            {'8',new byte[]{14,17,17,14,17,17,14}},
            {'9',new byte[]{14,17,17,15,1,1,14}},
            {'A',new byte[]{14,17,17,31,17,17,17}},
            {'B',new byte[]{30,17,17,30,17,17,30}},
            {'C',new byte[]{14,17,16,16,16,17,14}},
            {'D',new byte[]{30,17,17,17,17,17,30}},
            {'E',new byte[]{31,16,16,30,16,16,31}},
            {'K',new byte[]{17,18,20,24,20,18,17}},
            {'L',new byte[]{16,16,16,16,16,16,31}},
            {'M',new byte[]{17,27,21,21,17,17,17}},
            {'O',new byte[]{14,17,17,17,17,17,14}},
            {'R',new byte[]{30,17,17,30,20,18,17}},
            {'T',new byte[]{31,4,4,4,4,4,4}},
            {'U',new byte[]{17,17,17,17,17,17,14}},
            {'Y',new byte[]{17,17,10,4,4,4,4}},
            {'-',new byte[]{0,0,0,31,0,0,0}},
            {' ',new byte[]{0,0,0,0,0,0,0}},
        };
        internal static string[] Lines(string key)
        {
            switch (key)
            {
                case "rules.standard": return new[]{"BELL MUTE","ROLL TALK"};
                case "rules.reversed": return new[]{"BELL TALK","ROLL MUTE"};
                case "rules.rollMute": return new[]{"BELL MUTE","ROLL MUTE"};
                case "duty.standard": return new[]{"DUTY ABC","01 A","02 B","03 C"};
                case "duty.repeatAll": return new[]{"DUTY ABC","01 A","02 A","03 A"};
                case "duty.erased": return new[]{"DUTY ABC","01 A","02 -","03 C"};
                default: return new[]{key};
            }
        }
        internal static void Draw(HellSchoolPropMesh mesh,string key)
        {
            var d=mesh.Description;
            bool chalk=d.Kind==HellSchoolPropKind.Blackboard;
            var ink=new Color32(36,55,47,255);
            var paper=new Color32(218,215,188,255);
            var lines=Lines(key);
            float w=d.Width*.86f,h=d.Height*.74f;
            // The board tray protrudes beyond the writing face. Keep chalk on the slate.
            float z=chalk ? -d.Depth*(.45f+.50f)/(.45f+.95f) : -d.Depth;
            float cy=d.Height*.52f;
            Action<float,float,float,float,float,Color32> rect=(x,y,width,height,depth,color)=>
                mesh.Quad(new Vector3(x,y,depth),new Vector3(x,y+height,depth),
                    new Vector3(x+width,y+height,depth),new Vector3(x+width,y,depth),color);
            rect(-w/2,cy-h/2,w,h,z-.00035f,chalk?ink:paper);
            int longest=0;foreach(string line in lines) longest=Math.Max(longest,line.Length);
            float unit=Math.Min(w*.92f/(longest*6-1),h*.9f/(lines.Length*9-2));
            for(int j=0;j<lines.Length;j++)
            {
                string line=lines[j];float left=-(line.Length*6-1)*unit/2;
                float top=cy+((lines.Length*9-2)*.5f-j*9)*unit;
                for(int i=0;i<line.Length;i++)
                for(int y=0;y<7;y++)
                {
                    int bits=Glyph[line[i]][y];
                    for(int x=0;x<5;x++)
                    {
                        if((bits & (16>>x))==0) continue;
                        int start=x;
                        while(x+1<5 && (bits & (16>>(x+1)))!=0) x++;
                        int span=0;
                        for(int bit=start;bit<=x;bit++) span|=16>>bit;
                        int neighbours=(span<<1 | span>>1) & 31;
                        var rows=Glyph[line[i]];
                        if(y>0 && (rows[y-1] & (neighbours|span))==span) continue;
                        int bottom=y;
                        while(bottom+1<7 && (rows[bottom+1] & (neighbours|span))==span) bottom++;
                        rect(left+(6*i+start)*unit,top-(bottom+1)*unit,(x-start+1)*unit,
                            (bottom-y+1)*unit,z-.00065f,chalk?paper:ink);
                    }
                }
            }
        }
    }
}
