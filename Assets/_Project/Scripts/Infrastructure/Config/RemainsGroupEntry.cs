using System;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.City.Remains;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>Remains.json</c> → <c>groups</c>; see <see cref="RemainsGroup"/>.</summary>
    [Serializable]
    public sealed class RemainsGroupEntry
    {
        [SerializeField] private string name = string.Empty;
        [SerializeField] private string place = nameof(RemainsPlace.HouseFront);
        [SerializeField] private float chancePerSpot;
        [SerializeField] private float offsetMetres;
        [SerializeField] private float spacingMetres;
        [SerializeField] private float radiusMetres;
        [SerializeField] private float lengthMetres;
        [SerializeField] private string[] uses = Array.Empty<string>();
        [SerializeField] private bool isBlocking;
        [SerializeField] private string[] models = Array.Empty<string>();

        public RemainsGroup ToGroup()
        {
            return new RemainsGroup(name, ParsedPlace(), models)
                .Strewn(chancePerSpot, offsetMetres, spacingMetres)
                .TakingUp(radiusMetres)
                .AsLongAs(lengthMetres)
                .OnlyOn(uses.Select(ParsedUse))
                .Blocking(isBlocking);
        }

        private PlotUse ParsedUse(string use)
        {
            return Enum.TryParse(use, false, out PlotUse parsed) && Enum.IsDefined(typeof(PlotUse), parsed)
                ? parsed
                : throw new ArgumentException($"Group '{name}': use '{use}' is not one of {string.Join(", ", Enum.GetNames(typeof(PlotUse)))}.");
        }

        private RemainsPlace ParsedPlace()
        {
            return Enum.TryParse(place, false, out RemainsPlace parsed) && Enum.IsDefined(typeof(RemainsPlace), parsed)
                ? parsed
                : throw new ArgumentException($"Group '{name}': place '{place}' is not one of {string.Join(", ", Enum.GetNames(typeof(RemainsPlace)))}.");
        }
    }
}
