using System;
using Stilargo.Core.City;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>Places trees, each with the heading and size <see cref="TreeVariation"/> gives its spot.</summary>
    internal sealed class TreePlanter
    {
        private readonly PropModels _models;
        private readonly TreeVariation _variation;

        public TreePlanter(PropModels models, VegetationSettings vegetation)
        {
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _variation = new TreeVariation(vegetation);
        }

        public void Plant(PropFactory props, PropKind tree, Vector3 foot)
        {
            Quaternion heading = Quaternion.Euler(0f, _variation.HeadingDegrees(foot.x, foot.z), 0f);
            GameObject planted = props.Model(_models[tree], foot, heading);
            planted.transform.localScale *= _variation.Scale(foot.x, foot.z);
        }
    }
}
