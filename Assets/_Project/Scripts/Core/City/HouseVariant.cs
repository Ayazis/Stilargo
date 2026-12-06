using System;

namespace Stilargo.Core.City
{
    /// <summary>The size of one house model: how wide its front is and how many storeys it has.</summary>
    public readonly struct HouseVariant
    {
        public HouseVariant(float frontageMetres, int storeys)
        {
            if (frontageMetres <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(frontageMetres), frontageMetres, "Must be positive.");
            }

            if (storeys <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(storeys), storeys, "Must be positive.");
            }

            FrontageMetres = frontageMetres;
            Storeys = storeys;
        }

        public float FrontageMetres { get; }

        public int Storeys { get; }
    }
}
