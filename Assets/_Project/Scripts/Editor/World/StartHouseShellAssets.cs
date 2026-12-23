using System.Linq;
using Stilargo.Core.Interiors.Layout;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stilargo.Editor.World
{
    public static class StartHouseShellAssets
    {
        private const string ModelFolder = "Assets/_Project/Art/Models/StartHouse";
        private const string GroundFolder = "Assets/_Project/Art/Models/StartHouseGround";
        private const string Script = "Tools/Art/build_start_house_shell.py";
        private const string GroundScript = "Tools/Art/build_start_house_ground.py";
        private const string Field = "_startHouseShell.";

        public static void AssignTo(CitySpawner spawner)
        {
            Assign("_groundWindow", "GroundWindow");
            Assign("_upperWindow", "UpperWindow");
            Assign("_balcony", "Balcony");
            Assign("_roof", "StartHouseRoof");
            Assign("_stairs", "Stairs");
            Assign("_ivy", "Ivy");

            foreach ((string wall, string model) in new[] { ("_groundWall", "Ground"), ("_upperWall", "Upper"), ("_innerWall", "Inner") })
            {
                AssignWorn($"{wall}._held", $"{model}Held");
                AssignWorn($"{wall}._edge", $"{model}Edge");
                AssignWorn($"{wall}._island", $"{model}Island");
                AssignWorn($"{wall}._bare", $"{model}Bare");
            }

            AssignHoled("_groundWall._holed", ("GroundHoled", "ABC"), "GroundBare_050A");
            AssignHoled("_upperWall._holed", ("UpperHoled", "ABC"), "UpperBare_050A");
            AssignHoled("_innerWall._holed", ("InnerHoled", "ABCDE"), "InnerBare_050A");
            AssignHoled("_innerWall._heldHoled", ("InnerHeldHoled", "ABCD"), "InnerHeld_050A");
            AssignHoled("_innerWall._edgeHoled", ("InnerEdgeHoled", "ABCD"), "InnerEdge_050A");
            AssignWorn("_upperWall._ruined", "UpperRuin");
            AssignWorn("_innerWall._ruined", "InnerRuin");
            foreach ((string field, string model) in new[] { ("_cut", "Cut"), ("_stringCourse", "StringCourse"), ("_plinth", "Plinth") })
            {
                AssignModules(field, new[] { $"{model}_200" }, new[] { $"{model}_150" }, new[] { $"{model}_100" }, new[] { $"{model}_050" });
            }

            Assign("_openings._groundSill", "GroundSill_150");
            Assign("_openings._groundShortHeader", "GroundLintel_150");
            Assign("_openings._groundTallHeader", "GroundDoorLintel_150");
            Assign("_openings._upperSill", "Sill_150");
            Assign("_openings._upperTallHeader", "Lintel_150");
            Assign("_openings._ruinedTallHeader", "RuinLintel_150");
            Assign("_openings._innerHeader", "InnerHeader_150");
            Assign("_openings._ruinedInnerHeader", "InnerRuinHeader_150");
            foreach ((string field, string model) in new[] { ("_start", "Start"), ("_middle", "Middle"), ("_finish", "Finish"), ("_single", "Single") })
            {
                AssignAll($"_boards.{field}._whole", $"Floor{model}A", $"Floor{model}B", $"Floor{model}C", $"Floor{model}D");
                AssignAll($"_boards.{field}._holed", FloorHoleShape.All.Select(shape => $"Floor{model}Hole{shape.Index + 1}").ToArray());
            }

            SerializedFields.AssignArray(spawner, Field + "_wallFoot", new Object[] { ImportGround("WallFootA_200"), ImportGround("WallFootB_200") });
            SerializedFields.Assign(spawner, Field + "_wallFootCorner", ImportGround("WallFootCorner"));
            WallStainAssets.AssignTo(spawner, Field + "_stains.");

            void Assign(string field, string model)
            {
                SerializedFields.Assign(spawner, Field + field, Import(model));
            }

            void AssignAll(string field, params string[] models)
            {
                SerializedFields.AssignArray(spawner, Field + field, models.Select(model => (Object)Import(model)).ToArray());
            }

            void AssignWorn(string field, string model)
            {
                AssignModules(field, new[] { $"{model}_200A", $"{model}_200B", $"{model}_200C" }, new[] { $"{model}_150A", $"{model}_150B" },
                    new[] { $"{model}_100A", $"{model}_100B" }, new[] { $"{model}_050A" });
            }

            // Half a metre has no room for a hole.
            void AssignHoled(string field, (string Model, string Variants) longest, string shortest)
            {
                string[] four = longest.Variants.Select(variant => $"{longest.Model}_200{variant}").ToArray();
                AssignModules(field, four, new[] { $"{longest.Model}_150A", $"{longest.Model}_150B" }, new[] { $"{longest.Model}_100A" }, new[] { shortest });
            }

            void AssignModules(string field, string[] four, string[] three, string[] two, string[] one)
            {
                AssignAll($"{field}._fourCells", four);
                AssignAll($"{field}._threeCells", three);
                AssignAll($"{field}._twoCells", two);
                AssignAll($"{field}._oneCell", one);
            }
        }

        [MenuItem("Stilargo/Rebuild Start House Shell")]
        public static void Rebuild()
        {
            WorldPrefabEdit.Apply(AssignTo);
        }

        private static GameObject Import(string name)
        {
            return StartHouseLooks.Import($"{ModelFolder}/{name}.fbx", Script);
        }

        private static GameObject ImportGround(string name)
        {
            return StartHouseLooks.Import($"{GroundFolder}/{name}.fbx", GroundScript);
        }
    }
}
