using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Stilargo.Editor.Rendering;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.LookContest
{
    /// <summary>
    /// Stands the exported scene up in the open Unity scene: the game's own models, the meshes the web version makes in
    /// code, and the canal. <see cref="Show"/> switches between the town and the start house as the game opens it.
    /// </summary>
    internal sealed class ContestStage
    {
        private const string ModelFolder = "Assets/_Project/Art/Models";
        private const string ScannedFolder = "/Scanned/";
        public const float WaterHeightMetres = -1.15f;
        public const float StreetHeightMetres = -0.02f;

        private const float PlaneMeshMetres = 10f;
        private const float RingHeightMetres = 0.03f;
        private const int FullDetail = 0;

        private static readonly Vector2 CanalMetres = new Vector2(200f, 14.2f);
        private static readonly Color RingColour = new Color(0.573f, 0.937f, 0.882f);

        // Variants the game swaps in when something breaks; build.mjs leaves them out too.
        private static readonly Regex DamagedPart = new Regex("Damaged|Broken|Floor_Boards");

        private readonly ContestMaterials _materials;
        private readonly Dictionary<string, GameObject> _models = new Dictionary<string, GameObject>();
        private readonly List<GameObject> _townOnly = new List<GameObject>();
        private readonly List<GameObject> _houseOnly = new List<GameObject>();

        public ContestStage(ContestLayout layout)
        {
            _materials = new ContestMaterials(layout.surfaces);
            foreach (ContestPlacement placement in layout.placements)
            {
                Sort(Place(placement), placement.town, placement.house);
            }

            foreach (ContestMesh mesh in layout.meshes)
            {
                Sort(Add(mesh.material, ContestMeshes.Create(mesh), _materials.For(mesh.material, null)), mesh.town, mesh.house);
            }

            AddCanal();
            AddRing(layout.ring);
            Debug.Log($"[LookContest] materials kept from the game: {string.Join(", ", _materials.Kept)}");
        }

        public Material LampGlass => _materials.For("LampGlow", null);

        public Material Paving => _materials.For("Paving", null);

        public Material Water { get; private set; }

        public void Show(bool isHouse)
        {
            _townOnly.ForEach(item => item.SetActive(!isHouse));
            _houseOnly.ForEach(item => item.SetActive(isHouse));
        }

        private void Sort(GameObject item, bool isInTown, bool isInHouse)
        {
            if (!isInHouse)
            {
                _townOnly.Add(item);
            }
            else if (!isInTown)
            {
                _houseOnly.Add(item);
            }
        }

        private GameObject Place(ContestPlacement placement)
        {
            var holder = new GameObject(placement.model);
            GameObject source = ModelNamed(placement.model);
            GameObject model = UnityEngine.Object.Instantiate(source, holder.transform, false);
            holder.transform.SetPositionAndRotation(
                new Vector3(-placement.x, placement.y, placement.z), ContestSpace.Turn(placement.turnRadians));
            holder.transform.localScale = new Vector3(placement.scaleX, placement.scaleY, placement.scaleZ);
            bool isScan = AssetDatabase.GetAssetPath(source).Contains(ScannedFolder);
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (DamagedPart.IsMatch(renderer.name))
                {
                    renderer.gameObject.SetActive(false);
                    continue;
                }

                renderer.forceMeshLod = FullDetail;
                Dress(renderer, isScan ? placement.model : null);
            }

            return holder;
        }

        // Scanned props carry one material that is named after the model in the web version.
        private void Dress(MeshRenderer renderer, string scanName)
        {
            Material[] slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                string name = scanName ?? (slots[i] != null ? slots[i].name : renderer.name);
                slots[i] = _materials.For(name, slots[i]);
            }

            renderer.sharedMaterials = slots;
        }

        private GameObject ModelNamed(string name)
        {
            if (_models.TryGetValue(name, out GameObject model))
            {
                return model;
            }

            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Model", new[] { ModelFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name)
                {
                    model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    _models.Add(name, model);
                    return model;
                }
            }

            throw new InvalidOperationException($"No model named {name} under {ModelFolder}.");
        }

        private static GameObject Add(string name, Mesh mesh, Material material)
        {
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.GetComponent<MeshFilter>().sharedMesh = mesh;
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
            return item;
        }

        private void AddCanal()
        {
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Canal";
            water.transform.position = Vector3.up * WaterHeightMetres;
            water.transform.localScale = new Vector3(CanalMetres.x / PlaneMeshMetres, 1f, CanalMetres.y / PlaneMeshMetres);
            Water = _materials.Water();
            water.GetComponent<MeshRenderer>().sharedMaterial = Water;
        }

        private void AddRing(ContestPoint at)
        {
            GameObject ring = Add("Selection ring", ContestMeshes.CreateRing(), HdrpMaterials.CreateUnlit(RingColour));
            ring.transform.position = ContestSpace.Point(at) + (Vector3.up * RingHeightMetres);
            ring.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _houseOnly.Add(ring);
        }
    }
}
