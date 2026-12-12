using System;
using System.Collections.Generic;
using Stilargo.Core.Interiors.Layout;
using UnityEngine;

namespace Stilargo.Gameplay.Interiors
{
    /// <summary>
    /// Starts the match inside the start house: puts the starting characters on the start room's floor and opens the
    /// house up for the camera around them. Characters keep their height above the ground, so a capsule whose pivot
    /// is its middle still stands on the floor.
    /// </summary>
    public sealed class StartHouseOpening
    {
        // Neighbouring start cells are half a metre apart; skipping some keeps characters from standing in each other.
        private const int CellsBetweenCharacters = 3;

        private readonly StartHouse _house;

        public StartHouseOpening(StartHouse house)
        {
            _house = house ?? throw new ArgumentNullException(nameof(house));
        }

        /// <summary>Moves the characters into the start room; returns the room point the camera should look at.</summary>
        public Vector3 PlaceCharacters(IReadOnlyList<Transform> characters)
        {
            if (characters == null)
            {
                throw new ArgumentNullException(nameof(characters));
            }

            IReadOnlyList<Vector3> points = _house.StartPoints();
            if (points.Count == 0 || (characters.Count - 1) * CellsBetweenCharacters >= points.Count)
            {
                throw new InvalidOperationException($"The start room has no space for {characters.Count} characters; make the rooms bigger in StartHouse.json.");
            }

            for (int index = 0; index < characters.Count; index++)
            {
                Transform character = characters[index];
                character.position = points[index * CellsBetweenCharacters] + (Vector3.up * character.position.y);
            }

            return points[0];
        }

        /// <summary>Adds the cutaway to the house; it opens up once it is given soldiers to watch.</summary>
        public StartHouseCutaway OpenUp(StartHouseLook look, Transform camera)
        {
            StartHouseCutaway cutaway = _house.Parts.Root.gameObject.AddComponent<StartHouseCutaway>();
            cutaway.Construct(_house, look, camera);
            return cutaway;
        }
    }
}
