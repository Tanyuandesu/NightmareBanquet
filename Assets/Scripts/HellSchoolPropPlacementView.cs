using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    public sealed class HellSchoolPropPlacementView : IDisposable
    {
        private readonly List<HellSchoolPropInstance> items = new List<HellSchoolPropInstance>();
        private readonly Dictionary<int,int> indexByAnchor = new Dictionary<int,int>();
        private Transform parent;
        public HellSchoolPropPlacementPlan Plan {get; private set;}
        public HellSchoolInstitutionPlan Institution {get; private set;}
        public bool IsAnomalous {get; private set;}
        public int VertexCount {get; private set;}
        public int Count => items.Count;

        public static HellSchoolPropPlacementView Create(HellSchoolPropPlacementPlan plan,Transform parent)
        {
            if(plan.IsOrdered)
            {
                try {return Build(plan,parent,HellSchoolInstitutionPlan.Build(plan));}
                catch(Exception error) {Debug.LogError("School information unavailable: "+error.Message);}
            }
            return Build(plan,parent,null);
        }

        private static HellSchoolPropPlacementView Build(HellSchoolPropPlacementPlan plan,Transform parent,
            HellSchoolInstitutionPlan institution)
        {
            var view=new HellSchoolPropPlacementView {Plan=plan,parent=parent,Institution=institution};
            try
            {
                var normal=new Dictionary<int,string>();
                if(institution!=null)
                    foreach(var record in institution.Records) normal.Add(record.Prop.AnchorId,record.Normal);
                foreach(var p in plan.Items)
                {
                    if(institution!=null) view.indexByAnchor.Add(p.AnchorId,view.items.Count);
                    normal.TryGetValue(p.AnchorId,out var key);
                    var item=view.Make(p,key);
                    view.items.Add(item);
                    view.VertexCount+=item.VertexCount;
                }
                return view;
            }
            catch {view.Dispose();throw;}
        }

        private HellSchoolPropInstance Make(HellSchoolPlacedProp p,string key)
        {
            var parameters=p.Parameters;
            parameters.InformationKey=key;
            var item=HellSchoolPropInstance.Create(parameters,parent);
            try {item.Root.transform.SetPositionAndRotation(p.Position,Quaternion.Euler(0,p.Yaw,0));return item;}
            catch {item.Dispose();throw;}
        }

        public bool SetAnomalous(bool enabled)
        {
            return Institution!=null && (enabled==IsAnomalous || Apply(enabled));
        }

        private bool Apply(bool enabled)
        {
            var replacements=new Dictionary<int,HellSchoolPropInstance>();
            try
            {
                foreach(var record in Institution.Records)
                {
                    if(record.Severity==0) continue;
                    int index=indexByAnchor[record.Prop.AnchorId];
                    replacements.Add(index,Make(record.Prop,enabled?record.Changed:record.Normal));
                }
            }
            catch(Exception error)
            {
                foreach(var item in replacements.Values) item.Dispose();
                Debug.LogError("School information retained previous layout: "+error);
                return false;
            }
            foreach(var pair in replacements)
            {
                var old=items[pair.Key];
                VertexCount+=pair.Value.VertexCount-old.VertexCount;
                items[pair.Key]=pair.Value;
                old.Dispose();
            }
            IsAnomalous=enabled;
            return true;
        }
        public void Dispose()
        {
            foreach(var item in items) item.Dispose();
            items.Clear();indexByAnchor.Clear();Institution=null;VertexCount=0;
        }
    }
}
