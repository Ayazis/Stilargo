using Stilargo.Gameplay.City.Remains;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>A dented first-aid case with what it is about on its lid: a find that lies in plain sight.</summary>
    internal static class FirstAidCase
    {
        private const string CaseModel = "MedicalCase";
        private const string RollModel = "BandageRoll";
        private const string PillModel = "PillBottles";
        private const float AsideMetres = 0.08f;

        /// <summary>Stands on <paramref name="point"/>.</summary>
        public static GameObject CreateWithBandage(Transform parent, Vector3 point, Quaternion rotation)
        {
            return Create(parent, (point, rotation), "First-aid case", RollModel);
        }

        /// <summary>Stands on <paramref name="point"/>.</summary>
        public static GameObject CreateWithMedicine(Transform parent, Vector3 point, Quaternion rotation)
        {
            return Create(parent, (point, rotation), "Medicine", PillModel);
        }

        private static GameObject Create(Transform parent, (Vector3 Point, Quaternion Rotation) place, string name, string onLid)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.SetPositionAndRotation(place.Point, place.Rotation);
            RemainsCatalogue models = RemainsCatalogue.Load();
            RemainsModel lid = models.Find(CaseModel);
            Object.Instantiate(lid.Prefab, holder.transform, false);
            GameObject sign = Object.Instantiate(models.Find(onLid).Prefab, holder.transform, false);
            sign.transform.localPosition = new Vector3(AsideMetres, lid.Bounds.max.y, 0f);
            return holder;
        }
    }
}
