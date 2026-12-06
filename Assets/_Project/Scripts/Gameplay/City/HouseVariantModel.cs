using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>One house model variant and the plot size it is built for.</summary>
    [Serializable]
    public sealed class HouseVariantModel
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private float _frontageMetres;
        [SerializeField] private int _storeys;

        public GameObject Prefab => _prefab;

        public HouseVariant Size => new HouseVariant(_frontageMetres, _storeys);
    }
}
