using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City.Growth;
using Stilargo.Core.City.Remains;
using UnityEngine;

namespace Stilargo.Gameplay.City
{
    /// <summary>
    /// Where a building model has bare wall and where windows and doors, side by side, baked from its mesh in the editor
    /// (the meshes aren't readable in the player), so climbers find their place without rebuilding the house.
    /// </summary>
    public sealed class WallProfile : MonoBehaviour
    {
        [SerializeField] private float _cellMetres;
        [SerializeField] private Side[] _sides = Array.Empty<Side>();

        public void Bake(float cellMetres, IEnumerable<Side> sides)
        {
            _cellMetres = cellMetres;
            _sides = sides.ToArray();
        }

        /// <summary>The building's sides where it stands now.</summary>
        public IReadOnlyList<WallFace> InWorld()
        {
            Vector3 foot = transform.position;
            float yaw = transform.eulerAngles.y;
            return _sides.Select(side => side.PlacedAt(new GroundPose(foot.x, foot.z, yaw + side.YawDegrees), _cellMetres)).ToList();
        }

        /// <summary>One side in the model's own space.</summary>
        [Serializable]
        public sealed class Side
        {
            [SerializeField] private float _yawDegrees;
            [SerializeField] private int _columns;
            [SerializeField] private float _firstColumnMetres;
            [SerializeField] private byte[] _cells;
            [SerializeField] private float[] _reachMetres;

            public Side(float yawDegrees, (int Columns, float FirstColumnMetres) grid, WallCell[] cells, float[] reachMetres)
            {
                _yawDegrees = yawDegrees;
                _columns = grid.Columns;
                _firstColumnMetres = grid.FirstColumnMetres;
                _cells = cells.Select(cell => (byte)cell).ToArray();
                _reachMetres = reachMetres;
            }

            public float YawDegrees => _yawDegrees;

            internal WallFace PlacedAt(GroundPose middle, float cellMetres)
            {
                return new WallFace(middle, (cellMetres, _columns, _firstColumnMetres), _cells.Select(cell => (WallCell)cell).ToArray(), _reachMetres);
            }
        }
    }
}
