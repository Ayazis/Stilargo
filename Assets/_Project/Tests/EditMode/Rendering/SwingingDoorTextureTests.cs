using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Tests.EditMode.Rendering
{
    /// <summary>Grain fixed to the world slides over a door while it swings; it must be fixed to the door.</summary>
    public sealed class SwingingDoorTextureTests
    {
        private const string MappingSpace = "_ObjectSpaceUVMapping";
        private const string HingePrefix = "Hinge_";
        private const float ObjectSpace = 1f;
        private const float Tolerance = 0.001f;

        [TestCase("DoorInside_W3")]
        [TestCase("DoorOutside_W3")]
        public void EveryMaterialOnAHinge_IsFixedToTheDoor(string door)
        {
            Material[] materials = HingedParts(door).SelectMany(part => part.sharedMaterials).Distinct().ToArray();

            Assert.IsNotEmpty(materials);
            foreach (Material material in materials)
            {
                Assert.AreEqual(ObjectSpace, material.GetFloat(MappingSpace), material.name);
            }
        }

        // In object space the model's own scale would stretch the tiles.
        [TestCase("DoorInside_W3")]
        [TestCase("DoorOutside_W3")]
        public void HingedParts_AreModelledAtFullSize(string door)
        {
            foreach (Renderer part in HingedParts(door))
            {
                Assert.Less(Vector3.Distance(Vector3.one, part.transform.lossyScale), Tolerance, part.name);
            }
        }

        private static Renderer[] HingedParts(string door)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/World/Doors/{door}.prefab");
            return prefab.GetComponentsInChildren<Transform>(true)
                .Where(part => part.name.StartsWith(HingePrefix, System.StringComparison.Ordinal))
                .SelectMany(hinge => hinge.GetComponentsInChildren<Renderer>(true))
                .ToArray();
        }
    }
}
