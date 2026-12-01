using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolPropMesh
    {
        public HellSchoolPropDescription Description { get; internal set; }
        public IReadOnlyList<Vector3> Vertices => vertices;
        public IReadOnlyList<int> Triangles => triangles;
        public IReadOnlyList<Color32> Colors => colors;
        internal readonly List<Vector3> vertices=new List<Vector3>();
        internal readonly List<int> triangles=new List<int>();
        internal readonly List<Color32> colors=new List<Color32>();
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 color)
        {
            int first=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int i=0;i<4;i++) colors.Add(color);
            triangles.AddRange(new[] {first,first+1,first+2,first,first+2,first+3});
        }
    }

    public static class HellSchoolPropFactory
    {
        public static HellSchoolPropMesh Build(HellSchoolPropParameters p)
        {
            var result=new HellSchoolPropMesh {Description=HellSchoolPropCatalog.DescribeNominal(p)};
            new Builder(result,p).Build();
            var min=new Vector3(float.MaxValue,float.MaxValue,float.MaxValue);
            var max=new Vector3(float.MinValue,float.MinValue,float.MinValue);
            foreach(var v in result.vertices) {min=Vector3.Min(min,v);max=Vector3.Max(max,v);}
            var shift=new Vector3((min.x+max.x)*.5f,min.y,
                result.Description.AnchorType==HellSchoolPropAnchor.Wall?max.z:(min.z+max.z)*.5f);
            for(int i=0;i<result.vertices.Count;i++) result.vertices[i]-=shift;
            result.Description.Width=max.x-min.x;
            result.Description.Height=max.y-min.y;
            result.Description.Depth=max.z-min.z;
            result.Description.MountMax=p.Profile.WallHeight-result.Description.Height-.025f;
            if(result.Description.MountMax<result.Description.MountMin)
                throw new ArgumentOutOfRangeException(nameof(p.HeightScale),"Measured asset does not fit mounting range.");
            if (p.InformationKey != null && p.Kind != HellSchoolPropKind.Clock)
                HellSchoolInformationFace.Draw(result,p.InformationKey);
            return result;
        }

        private sealed class Builder
        {
            private readonly HellSchoolPropMesh mesh;
            private readonly HellSchoolPropParameters p;
            private readonly Color32 wood=new Color32(142,111,69,255), metal=new Color32(67,77,74,255);
            private readonly Color32 paper=new Color32(211,205,175,255), dark=new Color32(38,48,43,255);
            private readonly Color32 accent;
            private readonly float depthOffset;
            public Builder(HellSchoolPropMesh mesh,HellSchoolPropParameters p)
            {
                this.mesh=mesh; this.p=p;
                accent=p.Accent??new Color32((byte)(99+12*p.Variant),(byte)(124+4*p.Variant),(byte)(108-8*p.Variant),255);
                depthOffset=mesh.Description.AnchorType==HellSchoolPropAnchor.Wall?-.5f:0;
            }
            // Normalised model coordinates, y in [0,1], x/z in [-.5,.5].
            private Vector3 V(float x,float y,float z)
            {
                var d=mesh.Description;
                return new Vector3(x*d.Width,y*d.Height,(z+depthOffset)*d.Depth);
            }
            private void Box(float x,float y,float z,float w,float h,float d,Color32 color)
            {
                Vector3 a=V(x-w/2,y-h/2,z-d/2), b=V(x+w/2,y+h/2,z+d/2);
                mesh.Quad(new Vector3(a.x,a.y,a.z),new Vector3(a.x,b.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,a.y,a.z),color);
                var shade=new Color32((byte)(color.r*.83f),(byte)(color.g*.83f),(byte)(color.b*.83f),255);
                mesh.Quad(new Vector3(b.x,a.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,a.y,b.z),shade);
                mesh.Quad(new Vector3(a.x,a.y,b.z),new Vector3(a.x,b.y,b.z),new Vector3(a.x,b.y,a.z),new Vector3(a.x,a.y,a.z),shade);
                mesh.Quad(new Vector3(b.x,a.y,a.z),new Vector3(b.x,b.y,a.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,a.y,b.z),shade);
                mesh.Quad(new Vector3(a.x,b.y,a.z),new Vector3(a.x,b.y,b.z),new Vector3(b.x,b.y,b.z),new Vector3(b.x,b.y,a.z),color);
                mesh.Quad(new Vector3(a.x,a.y,b.z),new Vector3(a.x,a.y,a.z),new Vector3(b.x,a.y,a.z),new Vector3(b.x,a.y,b.z),shade);
            }
            private void Legs(float top)
            {
                foreach(float x in new[]{-.41f,.41f})
                    foreach(float z in new[]{-.39f,.39f}) Box(x,top/2,z,.06f,top,.07f,metal);
            }
            private void Disc(float x,float y,float z,float radius,Color32 color)
            {
                const int sides=24;
                for(int i=0;i<sides;i++)
                {
                    double a=i*2*Math.PI/sides,b=(i+1)*2*Math.PI/sides;
                    // Ellipse in normalised coordinates becomes a circular clock for equal W/H.
                    var center=V(x,y,z);
                    int first=mesh.vertices.Count;
                    mesh.vertices.Add(center);
                    mesh.vertices.Add(V(x+(float)Math.Cos(b)*radius,y+(float)Math.Sin(b)*radius,z));
                    mesh.vertices.Add(V(x+(float)Math.Cos(a)*radius,y+(float)Math.Sin(a)*radius,z));
                    mesh.colors.Add(color);mesh.colors.Add(color);mesh.colors.Add(color);
                    mesh.triangles.Add(first);mesh.triangles.Add(first+1);mesh.triangles.Add(first+2);
                }
            }
            private void Hand(float angle,float length,float z)
            {
                float x=(float)Math.Sin(angle)*length,y=(float)Math.Cos(angle)*length;
                var center=V(0,.5f,z);var end=V(x,.5f+y,z);
                var along=end-center;
                var side=new Vector3(-along.y,along.x,0).normalized*.003f;
                mesh.Quad(center-side,center+side,end+side,end-side,dark);
            }
            public void Build()
            {
                int variant=p.Variant;
                switch(p.Kind)
                {
                    case HellSchoolPropKind.Blackboard:
                        Box(0,.5f,0,1,1,.8f,wood);
                        Box(0,.52f,-.43f,.94f,.84f,.12f,variant==1?dark:new Color32(39,75,58,255));
                        Box(0,.045f,-.25f,.98f,.07f,1.4f,metal);
                        for(int i=0;i<3+variant;i++) Box(-.25f+i*.11f,.1f,-.45f,.06f,.025f,.18f,paper);
                        // Broad wipe streaks with low contrast, no words or lesson content.
                        for(int i=0;i<4;i++) Box(-.2f+i*.12f,.35f+i*.09f,-.498f,.24f,.014f,.003f,new Color32(57,84,66,255));
                        break;
                    case HellSchoolPropKind.TeacherDesk:
                        Legs(.9f); Box(0,.94f,0,1,.12f,1,wood);
                        Box(0,.55f,-.35f,.88f,.63f,.06f,accent);
                        for(int i=0;i<variant+1;i++){float x=.28f;float y=.76f-i*.18f;Box(x,y,-.41f,.28f,.15f,.08f,wood);Box(x,y,-.46f,.12f,.02f,.02f,metal);}
                        break;
                    case HellSchoolPropKind.StudentDesk:
                        Legs(.89f);Box(0,.94f,0,1,.12f,1,wood);
                        Box(0,.74f,.08f,.83f,.12f,.71f,accent);
                        Box(0,.71f,-.3f,.70f,.02f,.04f,dark);
                        if(variant>0)Box(.47f,.72f,0,.04f,.12f,.12f,metal);
                        if(variant==2)Box(0,.38f,.35f,.87f,.05f,.07f,metal);
                        break;
                    case HellSchoolPropKind.Chair:
                        Legs(.52f); Box(0,.54f,0,1,.10f,1,wood);
                        foreach(float x in new[]{-.39f,.39f})Box(x,.75f,.37f,.065f,.48f,.065f,metal);
                        Box(0,.88f,.38f,.97f,.23f,.12f,wood);
                        if(variant==1)Box(0,.88f,.30f,.45f,.04f,.02f,metal);
                        if(variant==2)Box(0,.36f,.30f,.85f,.05f,.06f,accent);
                        break;
                    case HellSchoolPropKind.RoomPlate:
                        Box(0,.5f,0,1,1,1,metal); Box(0,.5f,-.52f,.92f,.82f,.04f,paper);
                        Box(-.29f,.5f,-.55f,.27f,.63f,.02f,accent);
                        // Separated type field and simple geometric ordinal placeholders.
                        for(int i=0;i<variant+1;i++)Box(.02f+i*.13f,.5f,-.55f,.045f,.42f,.02f,dark);
                        break;
                    case HellSchoolPropKind.Noticeboard:
                        Box(0,.5f,0,1,1,.7f,wood); Box(0,.5f,-.40f,.94f,.91f,.10f,accent);
                        for(int i=0;i<3+variant;i++){
                            float x=-.31f+(i%3)*.3f,y=.69f-(i/3)*.40f;
                            Box(x,y,-.48f,.23f,.32f,.025f,paper);
                            Box(x,y+.12f,-.505f,.025f,.025f,.015f,metal);
                        }break;
                    case HellSchoolPropKind.Lockers:
                        for(int i=0;i<p.Repeat;i++){
                            float span=p.Repeat*.17f+(p.Repeat-1)*p.Spacing;
                            float cell=.17f/span,x=(i-(p.Repeat-1)*.5f)*(.17f+p.Spacing)/span;
                            Box(x,.5f,0,cell,1,1,accent);
                            int rows=variant+1;
                            for(int j=0;j<rows;j++){
                                float y=(j+.5f)/rows;
                                Box(x,y,-.507f,cell*.86f,.91f/rows,.015f,metal);
                                Box(x,y,-.521f,cell*.79f,.87f/rows,.012f,accent);
                                Box(x+cell*.25f,y,-.535f,cell*.07f,.07f,.015f,dark);
                                for(int k=0;k<3;k++)Box(x,y+.27f/rows-k*.035f,cell*.0f-.537f,cell*.5f,.012f,.008f,dark);
                            }
                        }break;
                    case HellSchoolPropKind.Clock:
                        Disc(0,.5f,0,.5f,metal);Disc(0,.5f,-.45f,.45f,paper);
                        for(int i=0;i<12;i++){
                            float angle=i*(float)Math.PI/6;
                            Box((float)Math.Sin(angle)*.38f,.5f+(float)Math.Cos(angle)*.38f,-.47f,.035f,.04f,.03f,dark);
                        }
                        int minutes=p.InformationKey==null?p.ClockMinutes:int.Parse(p.InformationKey);
                        int offset=p.InformationKey==null?variant:0;
                        Hand((minutes/60f+offset)*(float)Math.PI/6,.25f,-.49f);
                        Hand((minutes%60+offset*10)*(float)Math.PI/30,.35f,-.50f);
                        Disc(0,.5f,-.51f,.035f,dark);break;
                    case HellSchoolPropKind.Speaker:
                        Box(0,.5f,0,1,1,1,wood);
                        Box(0,.49f,-.515f,.85f,.80f,.02f,dark);
                        for(int i=0;i<6+variant*2;i++)Box(0,.16f+i*.65f/(5+variant*2),-.53f,.75f,.025f,.02f,accent);
                        if(variant==2)Box(0,.92f,-.52f,.3f,.035f,.025f,metal);
                        break;
                    case HellSchoolPropKind.FireCabinet:
                        var red=new Color32(144,57,47,255);
                        Box(0,.5f,0,1,1,1,red);
                        Box(0,.63f,-.515f,.70f,.48f,.02f,dark);
                        Box(0,.65f,-.53f,.43f,.30f,.015f,paper);
                        Box(.33f,.3f,-.53f,.06f,.13f,.035f,metal);
                        for(int i=0;i<variant+1;i++)Box(-.23f+i*.22f,.17f,-.53f,.12f,.045f,.02f,paper);
                        break;
                    case HellSchoolPropKind.Washbasin:
                        Box(0,.39f,.12f,.98f,.62f,.62f,paper);
                        Box(0,.70f,0,1,.12f,1,metal);
                        for(int i=0;i<p.Repeat;i++){
                            float span=p.Repeat*.23f+(p.Repeat-1)*p.Spacing;
                            float cell=.23f/span,x=(i-(p.Repeat-1)*.5f)*(.23f+p.Spacing)/span;
                            Box(x,.77f,-.05f,cell*.83f,.08f,.70f,paper);
                            Box(x,.815f,-.08f,cell*.60f,.015f,.48f,dark);
                            Box(x,.89f,.29f,.025f,.22f,.06f,metal);
                            Box(x,.98f,.15f,.028f,.035f,.34f,metal);
                        }
                        if(variant>0)Box(0,.44f,-.23f,.94f,.15f,.04f,accent);
                        if(variant==2)Box(0,.20f,-.23f,.94f,.10f,.04f,accent);
                        break;
                    default:
                        Box(0,.8f,.05f,1,.27f,.8f,wood);
                        for(int i=0;i<p.Repeat;i++){
                            float span=p.Repeat*.10f+(p.Repeat-1)*p.Spacing;
                            float x=(i-(p.Repeat-1)*.5f)*(.10f+p.Spacing)/span;
                            Box(x,.53f,-.1f,.025f,.42f,.16f,metal);
                            Box(x,.34f,-.28f,.025f,.08f,.4f,metal);
                            Box(x,.40f,-.47f,.025f,.17f,.04f,metal);
                            if(variant>0)Box(x,.15f,-.2f,.045f,.28f,.14f,accent);
                        }break;
                }
                // Seed controls only subtle broad material ageing, never shape/RNG streams.
                for(int i=0;i<mesh.colors.Count;i++){
                    var c=mesh.colors[i];
                    int drift=(int)(HellSchoolArchitecturePlan.Hash(0,0,p.Seed,19)%5)-2;
                    mesh.colors[i]=new Color32((byte)Math.Min(255,Math.Max(0,c.r+drift)),(byte)Math.Min(255,Math.Max(0,c.g+drift)),(byte)Math.Min(255,Math.Max(0,c.b+drift)),255);
                }
            }
        }
    }
}
