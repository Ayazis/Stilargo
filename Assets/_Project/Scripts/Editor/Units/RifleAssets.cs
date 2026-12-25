using System;
using System.IO;
using System.Linq;
using Stilargo.Editor.Rendering;
using Stilargo.Gameplay.Animation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Editor.Units
{
    /// <summary>
    /// Builds the soldiers' rifle prefab from the model made by <c>Tools/Art/build_held_items.py</c> and puts it, with a
    /// <see cref="WeaponHold"/>, on the avatar prefabs.
    /// </summary>
    public static class RifleAssets
    {
        public const string RifleName = "Rifle";

        private const string ModelName = "HeldRifle";
        private const string MaterialFolder = "Assets/_Project/Art/Models/Rifle/Materials";
        private const string PrefabFolder = "Assets/_Project/Units";
        private const string PrefabPath = PrefabFolder + "/Rifle.prefab";
        private const string FlashMaterialName = "RifleMuzzleFlash";
        private const string MuzzleName = "Muzzle";
        private const string FlashName = "MuzzleFlash";
        private const string BurstName = "Burst";

        // Height of the bore above the grip origin; keep in step with build_held_items.py.
        private const float BoreHeightMetres = 0.055f;

        // A small burst, a little longer than wide, bright enough to read in full sun (see TurretPrefabParts).
        private static readonly Vector3 FlashSizeMetres = new Vector3(0.1f, 0.1f, 0.18f);
        private static readonly Color FlashColor = new Color(1f, 0.72f, 0.35f);
        private const float FlashLuminanceMultiplier = 60000f;
        private const float FlashLightLumen = 8000f;
        private const float FlashLightRangeMetres = 4f;
        private const float FlashTemperatureKelvin = 2200f;

        /// <summary>
        /// Rebuilds the rifle prefab and gives every existing avatar prefab a fresh rifle and <see cref="WeaponHold"/>;
        /// safe to run again, and the way to pick up a changed rifle model.
        /// </summary>
        [MenuItem("Stilargo/Arm Unit Avatars")]
        public static void ArmAvatars()
        {
            BuildRifle();
            foreach (string avatarName in UnitAvatars.AllAvatars)
            {
                string path = $"{PrefabFolder}/{avatarName}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogWarning($"No avatar prefab at {path}; it is armed when it is first built.");
                    continue;
                }

                ArmPrefab(path);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Adds the rifle and its <see cref="WeaponHold"/> under the avatar root, unless already there.</summary>
        public static void Arm(GameObject avatarRoot)
        {
            Disarm(avatarRoot);
            var rifle = (GameObject)PrefabUtility.InstantiatePrefab(LoadOrCreateRifle(), avatarRoot.transform);
            rifle.name = RifleName;
            Transform muzzle = rifle.transform.Find(MuzzleName);
            var hold = avatarRoot.AddComponent<WeaponHold>();
            var serialized = new SerializedObject(hold);
            serialized.FindProperty("_rifle").objectReferenceValue = rifle.transform;
            serialized.FindProperty("_muzzle").objectReferenceValue = muzzle;
            serialized.FindProperty("_flash").objectReferenceValue = muzzle.Find(FlashName).gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Loads the rifle prefab, building it from the imported model when missing.</summary>
        public static GameObject LoadOrCreateRifle()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            return existing != null ? existing : BuildRifle();
        }

        private static void Disarm(GameObject avatarRoot)
        {
            WeaponHold hold = avatarRoot.GetComponent<WeaponHold>();
            if (hold != null)
            {
                UnityEngine.Object.DestroyImmediate(hold, true);
            }

            Transform rifle = avatarRoot.transform.Find(RifleName);
            if (rifle != null)
            {
                UnityEngine.Object.DestroyImmediate(rifle.gameObject, true);
            }
        }

        private static GameObject BuildRifle()
        {
            Directory.CreateDirectory(PrefabFolder);
            var root = new GameObject(RifleName);
            try
            {
                AddMuzzle(root.transform, MuzzleTip(HeldItemAssets.Stand(ModelName, root.transform)));
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void ArmPrefab(string path)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Arm(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        // The barrel runs along +Z from the grip, so the muzzle is the front-most point on the bore line.
        private static Vector3 MuzzleTip(GameObject model)
        {
            float front = model.GetComponentsInChildren<Renderer>().Max(renderer => renderer.bounds.max.z);
            return new Vector3(0f, BoreHeightMetres, front);
        }

        private static void AddMuzzle(Transform rifle, Vector3 tip)
        {
            var muzzle = new GameObject(MuzzleName);
            muzzle.transform.SetParent(rifle, false);
            muzzle.transform.localPosition = tip;
            AddFlash(muzzle.transform);
        }

        private static void AddFlash(Transform muzzle)
        {
            var flash = new GameObject(FlashName);
            flash.transform.SetParent(muzzle, false);

            GameObject burst = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            UnityEngine.Object.DestroyImmediate(burst.GetComponent<Collider>());
            burst.name = BurstName;
            burst.transform.SetParent(flash.transform, false);
            burst.transform.localScale = FlashSizeMetres;
            burst.transform.localPosition = Vector3.forward * (FlashSizeMetres.z / 2f);
            var renderer = burst.GetComponent<Renderer>();
            renderer.sharedMaterial = LoadOrCreate(FlashMaterialName, () => HdrpMaterials.CreateUnlit(FlashColor * FlashLuminanceMultiplier));
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            AddFlashLight(flash);
            flash.SetActive(false);
        }

        private static void AddFlashLight(GameObject flash)
        {
            flash.AddHDLight(LightType.Point);
            Light light = flash.GetComponent<Light>();
            light.useColorTemperature = true;
            light.colorTemperature = FlashTemperatureKelvin;
            light.color = Color.white;
            light.lightUnit = LightUnit.Lumen;
            light.intensity = FlashLightLumen;
            light.range = FlashLightRangeMetres;
            light.shadows = LightShadows.None;
        }

        private static Material LoadOrCreate(string materialName, Func<Material> create)
        {
            string path = $"{MaterialFolder}/{materialName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(MaterialFolder);
            Material material = create();
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
