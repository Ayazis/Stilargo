using System;
using System.Collections.Generic;
using Stilargo.Core.Sound;
using Stilargo.Gameplay.Rendering;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Stilargo.Gameplay.Sound
{
    /// <summary>
    /// Shows every sound the player notices as faint waves over the floor, for as long as its recording is heard. They
    /// run out from the source, bend round corners, come weaker through shut doors and bounce off walls. Added at runtime and set up through <see cref="Construct"/>.
    /// </summary>
    public sealed class SoundWaveView : MonoBehaviour, IMarkerDisplay
    {
        // The shader sits in a Resources folder because nothing in the scene references it.
        private const string ShaderPath = "SoundWave";
        private const int MaxWaves = 48;
        private const int GroundStorey = 0;

        // A noise and its recording may be a reach apart: the soldier makes the noise, the drawer plays the sound.
        private const float SameSoundMetres = 2.5f;
        private const float SameSpotMetres = 0.01f;

        private readonly List<SoundWaveMesh> _running = new List<SoundWaveMesh>();
        private readonly List<SoundWaveMesh> _started = new List<SoundWaveMesh>();
        private readonly List<PlayedSound> _played = new List<PlayedSound>();
        private readonly LoudnessTrack _pulse = LoudnessTrack.Pulse();
        private readonly Stack<SoundWaveMesh> _spare = new Stack<SoundWaveMesh>();

        private SoundField _sounds;
        private SoundAudience _audience;
        private SoundEchoes _echoes;
        private SoundWavePass _pass;
        private Func<int> _viewedStorey = () => GroundStorey;

        /// <summary>Draws the waves; whoever owns the fog of war runs it after the fog.</summary>
        public CustomPass Pass => _pass;

        public void HideMarkers()
        {
            _pass.enabled = false;
        }

        public void ShowMarkers()
        {
            _pass.enabled = true;
        }

        public void Construct(SoundField sounds, SoundAudience audience, SoundEchoes echoes, SoundTravelSettings settings)
        {
            if (_pass != null)
            {
                throw new InvalidOperationException($"{nameof(SoundWaveView)} is already constructed.");
            }

            _sounds = sounds ?? throw new ArgumentNullException(nameof(sounds));
            _audience = audience ?? throw new ArgumentNullException(nameof(audience));
            _echoes = echoes ?? throw new ArgumentNullException(nameof(echoes));
            Shader shader = Resources.Load<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new InvalidOperationException($"The sound wave shader is missing from Resources/{ShaderPath}.");
            }

            _pass = new SoundWavePass(shader, settings, _running);
            _sounds.SoundMade += OnSoundMade;
        }

        /// <summary>How far along <paramref name="forward"/> the waves on screen reach from <paramref name="eye"/>; zero without any.</summary>
        public float FarthestDepth(System.Numerics.Vector3 eye, System.Numerics.Vector3 forward)
        {
            float farthest = 0f;
            foreach (SoundWaveMesh wave in _running)
            {
                farthest = Mathf.Max(farthest, System.Numerics.Vector3.Dot(wave.Source - eye, forward) + wave.RadiusMetres);
            }

            return farthest;
        }

        /// <summary>Storeys above the viewed one are cut away, so waves up there would hang in the air.</summary>
        public void UseViewedStorey(Func<int> viewedStorey)
        {
            _viewedStorey = viewedStorey ?? throw new ArgumentNullException(nameof(viewedStorey));
        }

        /// <summary>Tells the view a recording starts, so the wave of the noise it belongs to lasts as long.</summary>
        public void Follow(PlayedSound played)
        {
            _played.Add(played);
        }

        // A noise and its recording are reported in either order, so they are paired once the frame's events are done.
        private void LateUpdate()
        {
            foreach (SoundWaveMesh wave in _started)
            {
                int nearest = NearestPlayed(wave.Source, SameSoundMetres);
                if (nearest < 0)
                {
                    wave.ShowAsPulse(_pulse);
                    continue;
                }

                wave.Follow(_played[nearest]);
                _played.RemoveAt(nearest);
            }

            _started.Clear();
            ContinueRunningWaves();
            _played.Clear();
        }

        // A second recording from the very same spot belongs to the same noise: first the lock, then the creak.
        private void ContinueRunningWaves()
        {
            foreach (SoundWaveMesh wave in _running)
            {
                int next = wave.RecordingPoint.HasValue ? NearestPlayed(wave.RecordingPoint.Value, SameSpotMetres) : -1;
                if (next >= 0)
                {
                    wave.Follow(_played[next]);
                    _played.RemoveAt(next);
                }
            }
        }

        private int NearestPlayed(System.Numerics.Vector3 point, float withinMetres)
        {
            int nearest = -1;
            float nearestMetres = withinMetres;
            for (int i = 0; i < _played.Count; i++)
            {
                float metres = System.Numerics.Vector3.Distance(point, _played[i].Point);
                if (metres <= nearestMetres)
                {
                    nearest = i;
                    nearestMetres = metres;
                }
            }

            return nearest;
        }

        private void Update()
        {
            for (int i = _running.Count - 1; i >= 0; i--)
            {
                SoundWaveMesh wave = _running[i];
                wave.Age(Time.deltaTime);
                if (wave.AgeSeconds >= _pass.LifeSecondsOf(wave))
                {
                    _running.RemoveAt(i);
                    _spare.Push(wave);
                }
            }
        }

        private void OnDestroy()
        {
            if (_sounds != null)
            {
                _sounds.SoundMade -= OnSoundMade;
            }

            foreach (SoundWaveMesh wave in _running)
            {
                wave.Dispose();
            }

            foreach (SoundWaveMesh wave in _spare)
            {
                wave.Dispose();
            }
        }

        private void OnSoundMade(SoundWave sound)
        {
            if (!_audience.Notices(sound))
            {
                return;
            }

            SoundWaveMesh wave = TakeMesh();
            wave.Restart(sound, _echoes.Trace(sound), Math.Max(GroundStorey, _viewedStorey()));
            _running.Add(wave);
            _started.Add(wave);
        }

        // In a firefight the oldest wave makes room for the newest.
        private SoundWaveMesh TakeMesh()
        {
            if (_running.Count >= MaxWaves)
            {
                SoundWaveMesh oldest = _running[0];
                _running.RemoveAt(0);
                _started.Remove(oldest);
                return oldest;
            }

            return _spare.Count > 0 ? _spare.Pop() : new SoundWaveMesh();
        }
    }
}
