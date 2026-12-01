using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TaninSokuJigoku
{
    // CPU close views. Both modes use the same projected architecture and the actual vertex-color prop mesh.
    public static class HellSchoolAnomalyPreview
    {
        [MenuItem("Tools/Haunted School/Phase 5 export CPU comparison sheets")]
        public static void Export()
        {
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Artifacts/SchoolAnomalies"));
            Directory.CreateDirectory(dir);
            foreach(var map in HellSchoolAnalysisExporter.BuildTestMaps())
            {
                var arch=HellSchoolArchitecturePlan.Build(map,HellSchoolScaleProfile.C);
                var layout=HellSchoolPropPlacementPlanner.Build(map,HellSchoolSpatialAnalyzer.Analyze(map),arch);
                var info=HellSchoolInstitutionPlan.Build(layout);
                // Curated viewpoints only; these IDs never enter the generation algorithm.
                var chosen=new Dictionary<uint,int>{{3785358400,6},{502563981,5},{184078831,3},
                    {1150508477,5},{1076344095,1},{2502877390,1}};
                int id;
                var r=chosen.TryGetValue(map.Seed,out id)?info.Records.First(q=>q.Prop.AnchorId==id):
                    info.Records.FirstOrDefault(q=>q.Severity>0)??info.Records.FirstOrDefault();
                if(r==null) continue;
                var witness=info.Records.FirstOrDefault(q=>q.Prop.AnchorId==r.ReferenceAnchor)??r;
                var svg=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='1200' height='278' viewBox='0 0 1200 278'><defs><clipPath id='panel'><rect width='399' height='215'/></clipPath></defs><rect width='1200' height='278' fill='#202825'/>");
                svg.AppendFormat("<text x='12' y='19' fill='white' font-family='sans-serif' font-size='14'>CPU mesh perspective | Seed {0} | {1} | profile C | eye 0.70 | horizontal FOV 72</text>",map.Seed,r.Prop.Kind);
                Panel(svg,arch,r,r.Normal,0,"NORMAL");
                Panel(svg,arch,r,r.Changed,400,"ANOMALOUS");
                Panel(svg,arch,witness,witness.Normal,800,"NORMAL REFERENCE");
                File.WriteAllText(Path.Combine(dir,map.Seed+".svg"),svg.Append("</svg>").ToString());
            }
        }

        static void Panel(StringBuilder svg,HellSchoolArchitecturePlan arch,HellSchoolInformation r,string key,int left,string label)
        {
            var prop=r.Prop;
            var forward=new Vector3(prop.Normal.x,0,-prop.Normal.y);
            var right=new Vector3(forward.z,0,-forward.x);
            var eye=prop.Position-forward*.86f;eye.y=arch.ScaleProfile.EyeHeight;
            float pitch=(float)Math.Atan2((prop.Min.y+prop.Max.y)*.5f-eye.y,.86f);
            float sn=(float)Math.Sin(pitch),cs=(float)Math.Cos(pitch);
            Func<Vector3,Vector3> camera=v=>{
                v-=eye;
                float depth=v.x*forward.x+v.z*forward.z;
                return new Vector3(v.x*right.x+v.z*right.z,v.y*cs-depth*sn,v.y*sn+depth*cs);
            };
            var faces=new List<KeyValuePair<float,string>>();
            foreach(var q in arch.Surfaces)
            {
                if(Math.Abs(q.AnchorX-prop.Cell.x)>3 || Math.Abs(q.AnchorY-prop.Cell.y)>3) continue;
                var color=q.MaterialIndex==0?arch.PaintColors[(int)(q.UvA.x*16)]:
                    q.MaterialIndex==1?new Color32(114,119,109,255):new Color32(176,180,169,255);
                Polygon(faces,new[]{camera(q.A),camera(q.B),camera(q.C),camera(q.D)},color);
            }
            svg.AppendFormat("<g transform='translate({0},27)' clip-path='url(#panel)' shape-rendering='crispEdges'><rect width='400' height='215' fill='#606963'/>",left);
            foreach(var face in faces.OrderByDescending(f=>f.Key)) svg.Append(face.Value);
            faces.Clear();
            var parameters=prop.Parameters;parameters.InformationKey=key;
            var mesh=HellSchoolPropFactory.Build(parameters);
            var points=mesh.Vertices.Select(v=>camera(prop.Position+right*v.x+Vector3.up*v.y+forward*v.z)).ToArray();
            for(int i=0;i<mesh.Triangles.Count;i+=3)
            {
                int a=mesh.Triangles[i],b=mesh.Triangles[i+1],c=mesh.Triangles[i+2];
                Polygon(faces,new[]{points[a],points[b],points[c]},mesh.Colors[a],(mesh.Vertices[a].z+mesh.Vertices[b].z+mesh.Vertices[c].z)/3);
            }
            foreach(var face in faces.OrderByDescending(f=>f.Key)) svg.Append(face.Value);
            svg.AppendFormat("</g><text x='{0}' y='262' fill='white' font-family='sans-serif' font-size='13'>{1} | Z{2} / A{3} | {4}</text>",left+8,label,prop.ZoneId,prop.AnchorId,key);
        }

        static void Polygon(List<KeyValuePair<float,string>> faces,Vector3[] input,Color32 color,float? localDepth=null)
        {
            var clipped=new List<Vector3>();
            for(int i=0;i<input.Length;i++)
            {
                var a=input[i];var b=input[(i+1)%input.Length];
                if(a.z>=.03f) clipped.Add(a);
                if((a.z>=.03f)!=(b.z>=.03f)) clipped.Add(a+(b-a)*((.03f-a.z)/(b.z-a.z)));
            }
            if(clipped.Count<3)return;
            var points=clipped.Select(v=>new Vector2(200+275.28f*v.x/v.z,107.5f-275.28f*v.y/v.z)).ToArray();
            if(points.All(p=>p.x<0)||points.All(p=>p.x>400)||points.All(p=>p.y<0)||points.All(p=>p.y>215))return;
            var s=string.Join(" ",points.Select(p=>string.Format(CultureInfo.InvariantCulture,"{0:F2},{1:F2}",p.x,p.y)).ToArray());
            var rgb=string.Format("#{0:x2}{1:x2}{2:x2}",color.r,color.g,color.b);
            faces.Add(new KeyValuePair<float,string>(localDepth??clipped.Average(v=>v.z),"<polygon points='"+s+"' fill='"+rgb+"'/>"));
        }
    }
}
