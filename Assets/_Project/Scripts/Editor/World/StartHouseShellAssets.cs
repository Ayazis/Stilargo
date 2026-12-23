using System.Linq;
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

            // Half a metre has no room for a large loss, so the narrowest broken wall is the calm one.
            AssignModules("_groundWall._broken", new[] { "GroundSpall_200" }, new[] { "GroundSpall_150" }, new[] { "GroundSpall_100" }, new[] { "GroundPier_050" });
            AssignModules("_upperWall._broken", new[] { "Spall_200", "Breach_200", "Fracture_200" }, new[] { "Spall_150" }, new[] { "Spall_100" }, new[] { "Pier_050" });
            AssignModules("_innerWall._broken", new[] { "InnerSpall_200A", "InnerSpall_200B" }, new[] { "InnerSpall_150A", "InnerSpall_150B" },
                new[] { "InnerSpall_100A", "InnerSpall_100B" }, new[] { "Inner_050A", "Inner_050B" });
            AssignModules("_innerWall._calm", new[] { "Inner_200A", "Inner_200B", "Inner_200C", "Inner_200D" }, new[] { "Inner_150A", "Inner_150B" },
                new[] { "Inner_100A", "Inner_100B" }, new[] { "Inner_050A", "Inner_050B" });
            foreach ((string field, string model) in new[]
            {
                ("_groundWall._calm", "GroundPier"), ("_groundWall._corner", "GroundCorner"), ("_upperWall._calm", "Pier"), ("_upperWall._corner", "Corner"),
                ("_cut", "Cut"), ("_stringCourse", "StringCourse"), ("_plinth", "Plinth")
            })
            {
                AssignModules(field, new[] { $"{model}_200" }, new[] { $"{model}_150" }, new[] { $"{model}_100" }, new[] { $"{model}_050" });
            }

            Assign("_openings._groundSill", "GroundSill_150");
            Assign("_openings._brokenGroundSill", "GroundSillSpall_150");
            Assign("_openings._groundShortHeader", "GroundLintel_150");
            Assign("_openings._groundTallHeader", "GroundDoorLintel_150");
            Assign("_openings._upperSill", "Sill_150");
            Assign("_openings._brokenUpperSill", "SillSpall_150");
            Assign("_openings._upperTallHeader", "Lintel_150");
            Assign("_openings._innerHeader", "InnerHeader_150A");
            Assign("_openings._brokenInnerHeader", "InnerHeader_150B");
            foreach ((string field, string model) in new[] { ("_start", "Start"), ("_middle", "Middle"), ("_finish", "Finish"), ("_single", "Single") })
            {
                AssignAll($"_boards.{field}", $"Floor{model}A", $"Floor{model}B");
            }

            SerializedFields.AssignArray(spawner, Field + "_wallFoot", new Object[] { ImportGround("WallFootA_200"), ImportGround("WallFootB_200") });
            SerializedFields.Assign(spawner, Field + "_wallFootCorner", ImportGround("WallFootCorner"));

            void Assign(string field, string model)
            {
                SerializedFields.Assign(spawner, Field + field, Import(model));
            }

            void AssignAll(string field, params string[] models)
            {
                SerializedFields.AssignArray(spawner, Field + field, models.Select(model => (Object)Import(model)).ToArray());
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
