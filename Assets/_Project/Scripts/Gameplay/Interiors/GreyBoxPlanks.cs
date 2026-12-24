using System;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>The placeholder barricade: three tilted planks across the inside of an opening.</summary>
    public sealed class GreyBoxPlanks : IBoardsLook
    {
        private const float Half = 0.5f;
        private const float PlankThicknessMetres = 0.05f;
        private const float PlankHeightMetres = 0.18f;
        private const float PlankOverhangMetres = 0.2f;
        private const float PlankTiltDegrees = 7f;
        private static readonly float[] PlankHeightShares = { 0.2f, 0.5f, 0.8f };

        private readonly GameObject[] _planks = new GameObject[PlankHeightShares.Length];

        /// <param name="root">Turned so the opening runs along its local Z, with the foot of the opening at its origin.</param>
        /// <param name="opening">How wide and high the opening is.</param>
        /// <param name="offsetMetres">How far from the middle of the wall the inside face is, along local X.</param>
        public GreyBoxPlanks(Transform root, (float Width, float Height) opening, float offsetMetres, Material material)
        {
            Root = new GameObject("Barricade");
            Root.transform.SetParent(root, false);
            float x = offsetMetres + (Mathf.Sign(offsetMetres) * PlankThicknessMetres);
            for (int plank = 0; plank < _planks.Length; plank++)
            {
                float tilt = plank % 2 == 0 ? PlankTiltDegrees : -PlankTiltDegrees;
                Transform board = GreyBox.Create("Plank", Root.transform, new Vector3(x, opening.Height * PlankHeightShares[plank], 0f),
                    new Vector3(PlankThicknessMetres, PlankHeightMetres, opening.Width + PlankOverhangMetres), material);
                board.localRotation = Quaternion.Euler(tilt, 0f, 0f);
                _planks[plank] = board.gameObject;
            }
        }

        public GameObject Root { get; }

        public int BoardCount => _planks.Length;

        public void ShowBoards(int count)
        {
            for (int plank = 0; plank < _planks.Length; plank++)
            {
                _planks[plank].SetActive(plank < count);
            }
        }
    }
}
