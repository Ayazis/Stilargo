using UnityEngine;

namespace Stilargo.Gameplay.Rendering
{
    /// <summary>
    /// The authored materials the town's atmosphere is drawn with: street and facade decals, smoke and dust
    /// particles, and the distant hills. Built by <c>Stilargo → Build Atmosphere Assets</c>; swap any material for an
    /// authored one in the inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Stilargo/Atmosphere Assets")]
    public sealed class AtmosphereAssets : ScriptableObject
    {
        [SerializeField] private Material _wallGrime;
        [SerializeField] private Material _puddle;
        [SerializeField] private Material _stain;
        [SerializeField] private Material _moss;
        [SerializeField] private Material _roofMoss;
        [SerializeField] private Material _smoke;
        [SerializeField] private Material _dust;
        [SerializeField] private Material _hills;

        public Material WallGrime => _wallGrime;

        public Material Puddle => _puddle;

        public Material Stain => _stain;

        public Material Moss => _moss;

        public Material RoofMoss => _roofMoss;

        public Material Smoke => _smoke;

        public Material Dust => _dust;

        public Material Hills => _hills;

        public bool IsComplete => _wallGrime != null && _puddle != null && _stain != null && _moss != null && _roofMoss != null && _smoke != null && _dust != null && _hills != null;

        public void Assign(Material wallGrime, Material puddle, Material stain, Material moss)
        {
            _wallGrime = wallGrime;
            _puddle = puddle;
            _stain = stain;
            _moss = moss;
        }

        public void AssignBuildingWear(Material roofMoss)
        {
            _roofMoss = roofMoss;
        }

        public void AssignEffects(Material smoke, Material dust, Material hills)
        {
            _smoke = smoke;
            _dust = dust;
            _hills = hills;
        }
    }
}
