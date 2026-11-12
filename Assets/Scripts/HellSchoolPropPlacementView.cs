using System;
using System.Collections.Generic;
using UnityEngine;
namespace TaninSokuJigoku
{
    public sealed class HellSchoolPropPlacementView : IDisposable
    {
        private readonly List<HellSchoolPropInstance> items=new List<HellSchoolPropInstance>();
        public HellSchoolPropPlacementPlan Plan {get;private set;}
        public int VertexCount {get;private set;}
        public int Count => items.Count;
        public static HellSchoolPropPlacementView Create(HellSchoolPropPlacementPlan plan,Transform parent)
        {
            var view=new HellSchoolPropPlacementView{Plan=plan};
            try{
                foreach(var p in plan.Items){
                    var item=HellSchoolPropInstance.Create(p.Parameters,parent);view.items.Add(item);
                    item.Root.transform.SetPositionAndRotation(p.Position,Quaternion.Euler(0,p.Yaw,0));
                    view.VertexCount+=item.VertexCount;
                }
                return view;
            }catch{view.Dispose();throw;}
        }
        public void Dispose(){foreach(var item in items)item.Dispose();items.Clear();VertexCount=0;}
    }
}
