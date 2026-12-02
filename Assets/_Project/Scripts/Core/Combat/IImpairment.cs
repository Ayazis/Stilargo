namespace Stilargo.Core.Combat
{
    /// <summary>Something that makes a unit worse at fighting or moving, such as an injury or incoming fire. 1 means no effect.</summary>
    public interface IImpairment
    {
        /// <summary>Multiplies hit chance, 0 to 1.</summary>
        float HitChanceMultiplier { get; }

        /// <summary>Multiplies move speed, above 0 and at most 1.</summary>
        float MoveSpeedMultiplier { get; }
    }
}
