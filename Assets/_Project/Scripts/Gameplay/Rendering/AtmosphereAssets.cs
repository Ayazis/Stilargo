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
        [SerializeField] private Material _wallFoot;
        [SerializeField] private Material _smoke;
        [SerializeField] private Material _dust;
        [SerializeField] private Material _hills;
        [SerializeField] private OvercastSky _overcastSky = new OvercastSky();
        [SerializeField] private Cubemap _duskSky;
        [SerializeField] private Material _canalMirror;

        public Material WallGrime => _wallGrime;

        public Material Puddle => _puddle;

        public Material Stain => _stain;

        public Material Moss => _moss;

        public Material RoofMoss => _roofMoss;

        /// <summary>Dirt and moss on the ground at the foot of a wall, fading out from it (wall side at the texture's top).</summary>
        public Material WallFoot => _wallFoot;

        public Material Smoke => _smoke;

        public Material Dust => _dust;

        public Material Hills => _hills;

        public OvercastSky OvercastSky => _overcastSky;

        /// <summary>The painted sky of the blue hour.</summary>
        public Cubemap DuskSky => _duskSky;

        /// <summary>The canal's water when it mirrors the town (<see cref="Rendering.CanalMirror"/>).</summary>
        public Material CanalMirror => _canalMirror;

        public bool IsComplete => _wallGrime != null && _puddle != null && _stain != null && _moss != null && _roofMoss != null && _wallFoot != null && _smoke != null && _dust != null && _hills != null && _overcastSky.IsComplete && _duskSky != null && _canalMirror != null;

        public void Assign(Material wallGrime, Material puddle, Material stain, Material moss)
        {
            _wallGrime = wallGrime;
            _puddle = puddle;
            _stain = stain;
            _moss = moss;
        }

        public void AssignEvening(Cubemap duskSky, Material canalMirror)
        {
            _duskSky = duskSky;
            _canalMirror = canalMirror;
        }

        public void AssignBuildingWear(Material roofMoss, Material wallFoot)
        {
            _roofMoss = roofMoss;
            _wallFoot = wallFoot;
        }

        public void AssignEffects(Material smoke, Material dust, Material hills)
        {
            _smoke = smoke;
            _dust = dust;
            _hills = hills;
        }
    }
}
