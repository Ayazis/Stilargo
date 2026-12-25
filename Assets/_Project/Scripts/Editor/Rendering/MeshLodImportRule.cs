using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Gameplay.City;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// Prepares the static town models on import. First <see cref="CoplanarFaceFix"/> removes z-fighting (bricks and
    /// mortar in one plane flickered). Then each mesh gets Mesh LODs: the buildings carry hundreds of thousands of
    /// triangles and were drawn at full detail into every shadow cascade, however far away. Models whose faces all
    /// meet at hard edges get their levels from <see cref="GeometryOnlyMeshLods"/>, as Unity's generator stops there.
    /// Trees with twig and bough cards show one set per level (<see cref="TreeCards"/>).
    /// Characters (skinned) are left alone; meshes with leaf cards (<see cref="FoliageCards"/>) get no LODs, the
    /// plants on houses (<see cref="HousePlants"/>) are drawn at full detail only, houses get lighter sooner than Unity
    /// would have it (<see cref="HouseMeshLods"/>), and a ruin's weeds and ivy
    /// (<see cref="WildPlants"/>) keep a smaller share of their cards at each level, the outline first. A ruin's ivy is
    /// objects of its own, which take the house's levels (<see cref="IvyMeshLods"/>).
    /// </summary>
    public sealed class MeshLodImportRule : AssetPostprocessor
    {
        private const string ModelsFolder = "Assets/_Project/Art/Models/";
        private const string CharactersFolder = "Assets/_Project/Art/Models/Units/";

        // Raise when the rule changes, so Unity re-imports the models it covers.
        private const uint RuleVersion = 16;

        public override uint GetVersion()
        {
            return RuleVersion;
        }

        private bool IsCovered => assetPath.StartsWith(ModelsFolder) && !assetPath.StartsWith(CharactersFolder) && !World.GrowthAssets.ModelFolders.Any(assetPath.StartsWith);

        // Unity's own import-time LODs would be built before the faces are fixed; this rule builds them afterwards.
        private void OnPreprocessModel()
        {
            if (IsCovered)
            {
                ((ModelImporter)assetImporter).generateMeshLods = false;
            }
        }

        private void OnPostprocessModel(GameObject model)
        {
            if (!IsCovered)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            Mesh house = null;
            // The ivy comes last: it takes the levels the house got.
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true).OrderBy(IsIvy))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                Mesh earlierGeometry = GeometryOnlyMeshLods.GeometryCopy(mesh);
                try
                {
                    FixFaces(mesh);
                    if (IsIvy(filter) && house != null)
                    {
                        IvyMeshLods.ShareLevels(mesh, house);
                        KeepWildPlants(filter);
                        continue;
                    }

                    if (HasLeafCards(filter))
                    {
                        continue;
                    }

                    GenerateLods(mesh, earlierGeometry, importer);
                    DropHousePlants(filter);
                    KeepWildPlants(filter);
                    LightenHouse(filter);
                    TreeCards.ShowOneSetPerLevel(mesh, SlotNamesOf(filter));
                    house = mesh;
                }
                finally
                {
                    Object.DestroyImmediate(earlierGeometry);
                }
            }
        }

        private static bool IsIvy(MeshFilter filter)
        {
            return filter.name.StartsWith(HouseIvy.NamePrefix, StringComparison.Ordinal);
        }

        // The simplifier collapses alpha-cut leaf cards first (each is a lone quad), leaving bare branches at a distance.
        // The trees that only have those are light enough to draw whole.
        private static bool HasLeafCards(MeshFilter filter)
        {
            Renderer renderer = filter.GetComponent<Renderer>();
            return renderer != null && FoliageCards.AreDrawnBy(renderer);
        }

        private void DropHousePlants(MeshFilter filter)
        {
            Renderer renderer = filter.GetComponent<Renderer>();
            if (renderer == null || !HousePlants.IsBuilding(assetPath))
            {
                return;
            }

            int dropped = HousePlants.DropBelowFullDetail(filter.sharedMesh, renderer.sharedMaterials);
            if (dropped > 0)
            {
                Debug.Log($"{assetPath}: {dropped} plant sub-meshes drawn at full detail only.");
            }
        }

        private void LightenHouse(MeshFilter filter)
        {
            if (!HousePlants.IsBuilding(assetPath))
            {
                return;
            }

            int panes = HouseMeshLods.KeepPanes(filter.sharedMesh, SlotNamesOf(filter));
            if (HouseMeshLods.LightenSooner(filter.sharedMesh))
            {
                Debug.Log($"{assetPath}: lighter model sooner, {panes} sub-meshes with panes kept in full.");
            }
        }

        private void KeepWildPlants(MeshFilter filter)
        {
            int thinned = WildPlants.ThinWithDistance(filter.sharedMesh, SlotNamesOf(filter));
            if (thinned > 0)
            {
                Debug.Log($"{assetPath}: {thinned} wild-plant sub-meshes thinned level by level.");
            }
        }

        // The material names, one per sub-mesh; empty for a mesh that is not drawn.
        private static IReadOnlyList<string> SlotNamesOf(MeshFilter filter)
        {
            Renderer renderer = filter.GetComponent<Renderer>();
            return renderer == null
                ? new List<string>()
                : renderer.sharedMaterials.Select(slot => slot == null ? null : slot.name).ToList();
        }

        private void FixFaces(Mesh mesh)
        {
            (int removed, int recessed) = CoplanarFaceFix.Apply(mesh);
            if (removed > 0 || recessed > 0)
            {
                Debug.Log($"{assetPath}: removed {removed} duplicate faces, moved {recessed} faces behind coplanar details.");
            }
        }

        // Unity's generator first; for hard-edged models a positions-only copy; and if even that gives up on the fixed
        // faces, coarse levels from the geometry as imported (far away, the fixed overlaps are smaller than a pixel).
        private static void GenerateLods(Mesh mesh, Mesh earlierGeometry, ModelImporter importer)
        {
            MeshLodUtility.GenerateMeshLods(mesh, importer.meshLodGenerationFlags, importer.maximumMeshLod);
            if (mesh.lodCount > 1 || GeometryOnlyMeshLods.TryGenerate(mesh, importer.meshLodGenerationFlags, importer.maximumMeshLod))
            {
                return;
            }

            GeometryOnlyMeshLods.TryGenerateCoarseFrom(mesh, earlierGeometry, importer.meshLodGenerationFlags, importer.maximumMeshLod);
        }
    }
}
