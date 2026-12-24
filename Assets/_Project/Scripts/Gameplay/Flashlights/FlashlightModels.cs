using Stilargo.Gameplay.Rendering;
using UnityEngine;

namespace Stilargo.Gameplay.Flashlights
{
    /// <summary>
    /// Makes flashlights: copies of the Blender-built prefab, or a plain stand-in while that prefab is missing. The
    /// prefab sits in a Resources folder because nothing in the scene references it, and the build would otherwise
    /// leave it out.
    /// </summary>
    public sealed class FlashlightModels
    {
        /// <summary>The prefab's path below a Resources folder; <c>FlashlightAssets</c> in the editor puts it there.</summary>
        public const string ResourcePath = "Flashlight";

        private const string BodyMaterialName = "FlashlightBody";
        private const float BodySmoothness = 0.35f;
        private const float LensSmoothness = 0.9f;

        // Unity's cylinder primitive is 2 m tall along Y at scale 1.
        private const float CylinderPrimitiveMetres = 2f;

        private static readonly Color BodyColour = new Color(0.12f, 0.13f, 0.08f);
        private static readonly Color LensColour = new Color(0.8f, 0.78f, 0.7f);
        private static readonly Quaternion Forward = Quaternion.Euler(90f, 0f, 0f);

        private readonly GameObject _prefab;
        private Material _body;
        private Material _lens;

        /// <param name="prefab">Null for the stand-in.</param>
        public FlashlightModels(GameObject prefab)
        {
            _prefab = prefab;
        }

        public static FlashlightModels Load()
        {
            var prefab = Resources.Load<GameObject>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"No flashlight model in Resources/{ResourcePath}; showing a stand-in. Run Stilargo → Build Flashlight Prefab.");
            }

            return new FlashlightModels(prefab);
        }

        public FlashlightModel Create(Transform parent)
        {
            if (_prefab != null)
            {
                return new FlashlightModel(Object.Instantiate(_prefab, parent));
            }

            return new FlashlightModel(CreateStandIn(parent));
        }

        private GameObject CreateStandIn(Transform parent)
        {
            if (_body == null)
            {
                _body = LitMaterial.Create(BodyMaterialName, BodyColour, BodySmoothness);
                _lens = LitMaterial.Create(FlashlightModel.LensMaterialName, LensColour, LensSmoothness);
            }

            var root = new GameObject("Flashlight");
            root.transform.SetParent(parent, false);
            AddCylinder(root.transform, _body, (-0.097f, 0.08f), 0.034f);
            AddCylinder(root.transform, _body, (0.08f, 0.126f), 0.055f);
            AddCylinder(root.transform, _lens, (0.126f, 0.128f), 0.046f);
            return root;
        }

        private static void AddCylinder(Transform root, Material material, (float From, float To) metres, float diameter)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(root, false);
            part.transform.localPosition = Vector3.forward * ((metres.From + metres.To) / 2f);
            part.transform.localRotation = Forward;
            part.transform.localScale = new Vector3(diameter, (metres.To - metres.From) / CylinderPrimitiveMetres, diameter);
            part.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
