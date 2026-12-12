using System;
using System.IO;
using System.Linq;
using Stilargo.Editor.Rendering;
using UnityEditor;
using UnityEngine;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Turns the avatars under <c>Art/Models/Units/&lt;name&gt;/</c> into HDRP prefabs: the Rocketbox soldiers
    /// (Humanoid, armed with a rifle by <see cref="RifleAssets"/>) and the unarmed Mixamo zombie (see <see cref="MutantAnimatorAsset"/>).
    /// Each FBX material <c>&lt;m&gt;</c> is remapped to an HDRP/Lit material built from
    /// <c>Textures/&lt;m&gt;_albedo.png</c> and, when present, <c>_normal.png</c> and <c>_mask.png</c>.
    /// </summary>
    public static class UnitAvatars
    {
        public const string PlayerAvatarA = "Military_Male_01";
        public const string PlayerAvatarB = "Military_Male_03";
        public const string PlayerAvatarC = "Military_Female_01";
        public const string EnemyAvatar = "Military_Male_02";

        // The prefab keeps its first name, so the scene's reference to it survives a change of model.
        public const string MutantAvatar = "Mutant_01";
        private const string MutantModel = "Warzombie";

        public static readonly string[] AllAvatars = { PlayerAvatarA, PlayerAvatarB, PlayerAvatarC, EnemyAvatar };

        private const string ArtRoot = "Assets/_Project/Art/Models/Units";
        private const string PrefabFolder = "Assets/_Project/Units";

        // Average soldier height; the model is scaled to it so its source units don't matter.
        private const float StandingHeightMetres = 1.8f;

        /// <summary>Loads the soldier avatar prefab, building it (armed, Humanoid) from the imported FBX when missing.</summary>
        public static GameObject LoadOrCreate(string avatarName)
        {
            return LoadOrCreatePrefab(avatarName, () => BuildSoldier(avatarName));
        }

        /// <summary>Loads the unarmed mutant avatar prefab, building it from the zombie model and clips when missing.</summary>
        public static GameObject LoadOrCreateMutant()
        {
            return LoadOrCreatePrefab(MutantAvatar, BuildMutant);
        }

        /// <summary>Builds the mutant prefab again over the old one, after its model or clips changed.</summary>
        [MenuItem("Stilargo/Rebuild Mutant")]
        public static void RebuildMutant()
        {
            SavePrefab(MutantAvatar, BuildMutant);
        }

        private static GameObject LoadOrCreatePrefab(string avatarName, Func<GameObject> build)
        {
            string prefabPath = $"{PrefabFolder}/{avatarName}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null)
            {
                return existing;
            }

            return SavePrefab(avatarName, build);
        }

        private static GameObject SavePrefab(string avatarName, Func<GameObject> build)
        {
            Directory.CreateDirectory(PrefabFolder);
            GameObject root = build();
            try
            {
                return PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{avatarName}.prefab");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildSoldier(string avatarName)
        {
            // Humanoid, so the Mixamo rifle clips retarget onto the Rocketbox skeleton.
            GameObject model = ImportModel(avatarName, ConfigureHumanoid);
            GameObject root = CreateRoot(avatarName, model, UnitAnimatorAsset.LoadOrCreate());
            RifleAssets.Arm(root);
            return root;
        }

        private static GameObject BuildMutant()
        {
            GameObject model = ImportModel(MutantModel, ConfigureHumanoid);
            GameObject root = CreateRoot(MutantAvatar, model, MutantAnimatorAsset.Create());
            MutantAnimatorAsset.AddView(root, root.GetComponentInChildren<Animator>());
            return root;
        }

        // The model sits under a plain root, so its scale and feet offset survive placing the prefab anywhere.
        private static GameObject CreateRoot(string avatarName, GameObject model, RuntimeAnimatorController controller)
        {
            var root = new GameObject(avatarName);
            var modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            FitToStandingHeight(modelInstance);
            AttachAnimator(modelInstance, controller);
            return root;
        }

        private static void ConfigureHumanoid(ModelImporter importer)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        private static GameObject ImportModel(string avatarName, Action<ModelImporter> configureRig)
        {
            string folder = $"{ArtRoot}/{avatarName}";
            string modelPath = $"{folder}/{avatarName}.fbx";
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter importer))
            {
                throw new InvalidOperationException($"No avatar model at {modelPath}.");
            }

            foreach (string materialName in SourceMaterialNames(modelPath))
            {
                Material material = LoadOrCreateMaterial(folder, materialName);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), materialName), material);
            }

            configureRig(importer);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        }

        private static void AttachAnimator(GameObject model, RuntimeAnimatorController controller)
        {
            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
            {
                throw new InvalidOperationException($"{model.name} imported without an Animator; is its rig set to Humanoid or Generic?");
            }

            animator.runtimeAnimatorController = controller;
            // The NavMeshAgent moves the unit; root motion from the clips would fight it.
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        private static string[] SourceMaterialNames(string modelPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(modelPath)
                .OfType<Renderer>()
                .SelectMany(renderer => renderer.sharedMaterials)
                .Where(material => material != null)
                .Select(material => material.name)
                .Distinct()
                .ToArray();
        }

        private static Material LoadOrCreateMaterial(string folder, string materialName)
        {
            string materialFolder = $"{folder}/Materials";
            string path = $"{materialFolder}/{materialName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(materialFolder);
            Material material = HdrpMaterials.CreateLit(Color.white);
            HdrpMaterials.ApplyUvTextures(material, SurfaceTextures.LoadPngWithOptionalMaps($"{folder}/Textures", materialName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void FitToStandingHeight(GameObject avatar)
        {
            Bounds bounds = ActiveBounds(avatar);
            float scale = StandingHeightMetres / bounds.size.y;
            avatar.transform.localScale *= scale;

            // Feet on the pivot, so placing the avatar at ground height stands it on the ground.
            Bounds scaled = ActiveBounds(avatar);
            avatar.transform.localPosition -= new Vector3(0f, scaled.min.y, 0f);
        }

        private static Bounds ActiveBounds(GameObject avatar)
        {
            Renderer[] active = avatar.GetComponentsInChildren<Renderer>(false);
            Bounds bounds = active[0].bounds;
            foreach (Renderer renderer in active.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }
    }
}
