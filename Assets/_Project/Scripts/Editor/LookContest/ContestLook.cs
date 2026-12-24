using System;

namespace Stilargo.Editor.LookContest
{
    /// <summary>Light, air, grade and wear of one view, tuned by eye in Tools/LookContest/looks.json. Read from JSON by <see cref="UnityEngine.JsonUtility"/>, which needs public fields.</summary>
    [Serializable]
    public sealed class ContestLook
    {
        public string name;
        public string sky;
        public float skyNits;
        public float skyRotationDegrees;
        public float ambientShare;
        public float reflectionShare;
        public ContestPoint sunFrom;
        public string sunColor;
        public float sunLux;
        public float sunSoftness;
        public float exposureEv;
        public string hazeColor;
        public float hazeNits;
        public float hazeMetres;
        public float hazeHeightMetres;
        public string airColor;
        public float airForwardScatter;
        public bool isAirVolumetric;
        public float airDepthMetres;
        public string lampColor;
        public float lampCandela;
        public float lampRangeMetres;
        public float lampAirShare;
        public string bulbColor;
        public float bulbNits;
        public string windowColor;
        public float windowNits;
        public string lanternColor;
        public float lanternCandela;
        public float lanternRangeMetres;
        public float mirrorShare;
        public float streetTone;
        public float dampShare;
        public float puddleShare;
        public float puddleSmoothness;
        public float rippleStrength;
        public float occlusion;
        public bool isBounceLightOn;
        public float bloom;
        public float bloomSpread;
        public float vignette;
        public float contrastPercent;
        public float saturationPercent;
        public float gradeStrength;
    }
}
