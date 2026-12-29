using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>One ruined house and the plots it is built for.</summary>
    [Serializable]
    public sealed class RuinedHouseModel
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private HouseStyle _style;
        [SerializeField] private float _frontageMetres;
        [SerializeField] private float _depthMetres;
        [SerializeField] private FreeCorner _fallenCorner;
        [SerializeField] private int _minStoreys;
        [SerializeField] private int _maxStoreys;

        public GameObject Prefab => _prefab;

        public RuinKind Kind => new RuinKind(_style, (_frontageMetres, _depthMetres), _fallenCorner).ForStoreys(_minStoreys, _maxStoreys);
    }
}
