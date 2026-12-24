using Stilargo.Gameplay.City.Remains;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>A dented first-aid case with a roll of bandage on its lid: a find that lies in plain sight.</summary>
    internal static class FirstAidCase
    {
        private const string CaseModel = "MedicalCase";
        private const string RollModel = "BandageRoll";
        private const float RollAsideMetres = 0.08f;

        /// <summary>Stands on <paramref name="point"/>.</summary>
        public static GameObject Create(Transform parent, Vector3 point, Quaternion rotation)
        {
            var holder = new GameObject("First-aid case");
            holder.transform.SetParent(parent, false);
            holder.transform.SetPositionAndRotation(point, rotation);
            RemainsCatalogue models = RemainsCatalogue.Load();
            RemainsModel lid = models.Find(CaseModel);
            Object.Instantiate(lid.Prefab, holder.transform, false);
            GameObject roll = Object.Instantiate(models.Find(RollModel).Prefab, holder.transform, false);
            roll.transform.localPosition = new Vector3(RollAsideMetres, lid.Bounds.max.y, 0f);
            return holder;
        }
    }
}
