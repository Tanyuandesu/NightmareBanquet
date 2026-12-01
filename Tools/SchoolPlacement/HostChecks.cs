using System.Collections.Generic;namespace TaninSokuJigoku { public static class HellSchoolAnalysisExporter{static readonly uint[,] Seeds = {
            {1908776287u,3796174271u,4159992305u,1150508477u,1483504453u,672368043u,1968272180u,1348277520u,3441081158u,2796210413u},
            {3785358400u,2502877390u,474753180u,779709637u,3235421126u,317089695u,184078831u,2037198181u,2051476960u,1076344095u},
            {607727843u,3704617479u,1235008246u,1556150079u,502563981u,2921199537u,2630916504u,1169011962u,2385038841u,840118659u}
        };
        static readonly int[] Sizes = {36, 50, 72};
        public static IEnumerable<HellMapGenerator> BuildTestMaps()
        {
            for (int group = 0; group < Sizes.Length; group++)
                for (int i = 0; i < Seeds.GetLength(1); i++)
                    yield return HellMapGenerator.Build(Sizes[group], Seeds[group,i]);
            yield return HellMapGenerator.BuildTraining(0);
        }

        }}
class Run{static void Main(){TaninSokuJigoku.HellSchoolPlacementDiagnostics.Audit();TaninSokuJigoku.HellSchoolAnomalyAudit.Audit();TaninSokuJigoku.HellSchoolAnomalyPreview.Export();}}