using System.Linq;
using Stilargo.Gameplay.City;
using UnityEngine;

namespace Stilargo.Editor.World
{
    /// <summary>The water stains on the first house's facade as prefabs, one per texture of <c>Tools/Art/make_stain_decals.py</c>.</summary>
    internal static class WallStainAssets
    {
        private const float Half = 0.5f;
        private static readonly Vector2 RoofRunoffMetres = new Vector2(2f, 3f);
        private static readonly Vector2 SillRunoffMetres = new Vector2(2f, 1.2f);

        // Wider than a wall model, so the faded edges of two neighbours overlap.
        private static readonly Vector2 FootDampMetres = new Vector2(2.5f, 1.4f);

        /// <summary>Assigns the stains to the fields of <c>WallStains</c> at <paramref name="field"/>.</summary>
        public static void AssignTo(CitySpawner spawner, string field)
        {
            Assign("_roofRunoff", (RoofRunoffMetres, -RoofRunoffMetres.y * Half), "wall_runoff_a", "wall_runoff_b");
            Assign("_sillRunoff", (SillRunoffMetres, -SillRunoffMetres.y * Half), "wall_sill_runoff");
            Assign("_footDamp", (FootDampMetres, FootDampMetres.y * Half), "wall_damp_a", "wall_damp_b");

            void Assign(string name, (Vector2 Size, float MiddleMetres) spot, params string[] textures)
            {
                SerializedFields.AssignArray(spawner, field + name, textures.Select(texture => (Object)Stain(texture, spot)).ToArray());
            }
        }

        private static GameObject Stain(string texture, (Vector2 Size, float MiddleMetres) spot)
        {
            // Its material takes the texture's name, so the prefab needs another.
            return RoomPropAssets.Prefab($"{texture}_stain", root => new RoomStains(RoomPropAssets.StainFolder).OnWall(root, texture, spot));
        }
    }
}
