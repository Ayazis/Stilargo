using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Rendering;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// The lantern light over a soldier in the start house in the evening, so the room they are in can be read. It follows
    /// the first living soldier on the storey in view and goes out when nobody is inside.
    /// </summary>
    public sealed class RoomLantern : MonoBehaviour
    {
        private const float HeightMetres = 2.9f;

        // A little towards the camera, so the side of the soldier that is seen is the lit one.
        private const float TowardsCameraMetres = 1f;
        private const int ShadowFacePixels = 512;

        private LightingOptions _lighting;
        private StartHouse _house;
        private Transform _camera;
        private IReadOnlyList<ICombatTarget> _soldiers;
        private Light _lantern;

        public void Construct(LightingOptions lighting, StartHouse house, IReadOnlyList<ICombatTarget> soldiers, Transform camera)
        {
            _lighting = lighting ?? throw new ArgumentNullException(nameof(lighting));
            _house = house ?? throw new ArgumentNullException(nameof(house));
            _soldiers = soldiers ?? throw new ArgumentNullException(nameof(soldiers));
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _lantern = PointLamp.Create("Lantern light", transform, transform.position);
            PointLamp.CastShadows(_lantern, ShadowFacePixels, ShadowUpdateMode.EveryFrame);
        }

        private void LateUpdate()
        {
            if (_lantern == null)
            {
                return;
            }

            EveningLight evening = _lighting.Current.Evening;
            Vector3? soldier = evening == null ? null : SoldierInView();
            PointLamp.Set(_lantern, soldier.HasValue ? evening.Lantern : LampLight.Off);
            if (soldier.HasValue)
            {
                Vector3 towardsCamera = Vector3.ProjectOnPlane(-_camera.forward, Vector3.up).normalized;
                _lantern.transform.position = soldier.Value + (Vector3.up * HeightMetres) + (towardsCamera * TowardsCameraMetres);
            }
        }

        private Vector3? SoldierInView()
        {
            foreach (ICombatTarget soldier in _soldiers)
            {
                if (soldier == null || !soldier.IsAlive)
                {
                    continue;
                }

                var position = new Vector3(soldier.Position.X, soldier.Position.Y, soldier.Position.Z);
                if (_house.Frame.Contains(position) && _house.Frame.FloorOf(position) == _house.ViewedFloor)
                {
                    position.y = _house.Frame.LevelHeight(_house.ViewedFloor);
                    return position;
                }
            }

            return null;
        }
    }
}
