using System;
using Stilargo.Core.Mutants;
using Stilargo.Gameplay.Animation;
using UnityEngine;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Turns a cloned soldier body into a sickly mutant: greenish-grey skin and clothes, and no rifle.
    /// Fallback look for when no mutant model is assigned; <see cref="DarkenGroundRing"/> also suits mutant-model bodies.
    /// </summary>
    public static class MutantLook
    {
        private const string BaseColorProperty = "_BaseColor";
        private const string RifleChildName = "Rifle";
        // How far each colour is pulled towards the sickly tint; the rest keeps the original's light and dark parts.
        private const float TintStrength = 0.7f;

        private static readonly Color SicklyTint = new Color(0.42f, 0.48f, 0.36f);
        private static readonly int BaseColorId = Shader.PropertyToID(BaseColorProperty);
        private static readonly int UnlitColorId = Shader.PropertyToID(UnlitColorProperty);
        private const string UnlitColorProperty = "_UnlitColor";

        // The ring the rival's soldiers carry under them (see MainSceneCreator).
        private const string GroundRingName = "Enemy Marker";

        // Near-black but still within PBR range, so it never reads as a hole in the ground.
        private static readonly Color GroundRingColor = new Color(0.04f, 0.04f, 0.04f);
        private static readonly Color SearchingColor = new Color(0.98f, 0.68f, 0.09f);
        private static readonly Color ChasingColor = new Color(0.94f, 0.12f, 0.06f);
        private static readonly Color CalmSightColor = new Color(0.44f, 0.79f, 0.68f);

        public static void Apply(GameObject body)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            TintRenderers(body);
            DarkenGroundRing(body);
            HideRifles(body.transform);
            StopHoldingWeapons(body);
        }

        // The rival's red ring would mark a mutant as a soldier; a near-black one sets it apart from both teams.
        public static void DarkenGroundRing(GameObject body)
        {
            if (body == null)
            {
                throw new ArgumentNullException(nameof(body));
            }

            Material material = GroundRingOf(body).material;
            material.SetColor(UnlitColorId, GroundRingColor);
            material.SetColor(BaseColorId, GroundRingColor);
        }

        public static Renderer GroundRingOf(GameObject body)
        {
            Transform root = body.transform;
            Transform ring = root.Find(GroundRingName);
            if (ring == null)
            {
                throw new InvalidOperationException($"'{root.name}' has no '{GroundRingName}' child to darken.");
            }

            return ring.GetComponent<Renderer>();
        }

        public static void ShowAlertness(Renderer ring, MaterialPropertyBlock tint, MutantMind mind)
        {
            Color color = mind.IsChasing || mind.IsSearching ? SightColor(mind) : GroundRingColor;
            tint.SetColor(UnlitColorId, color);
            tint.SetColor(BaseColorId, color);
            ring.SetPropertyBlock(tint);
        }

        public static Color SightColor(MutantMind mind)
        {
            if (mind.IsChasing)
            {
                return ChasingColor;
            }

            return mind.IsSearching ? Color.Lerp(SearchingColor, ChasingColor, mind.Suspicion) : CalmSightColor;
        }

        private static void TintRenderers(GameObject body)
        {
            foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                // Reading .materials gives this body its own instances, so the shared soldier materials stay untouched.
                foreach (Material material in renderer.materials)
                {
                    TintMaterial(material);
                }
            }
        }

        private static void TintMaterial(Material material)
        {
            if (material == null || !material.HasProperty(BaseColorId))
            {
                return;
            }

            Color original = material.GetColor(BaseColorId);
            Color tinted = Color.Lerp(original, SicklyTint, TintStrength);
            tinted.a = original.a;
            material.SetColor(BaseColorId, tinted);
        }

        private static void StopHoldingWeapons(GameObject body)
        {
            foreach (WeaponHold hold in body.GetComponentsInChildren<WeaponHold>(true))
            {
                hold.enabled = false;
            }
        }

        private static void HideRifles(Transform root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child != root && child.name == RifleChildName)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }
    }
}
