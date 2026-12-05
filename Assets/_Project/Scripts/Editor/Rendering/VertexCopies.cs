using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Stilargo.Editor.Rendering
{
    /// <summary>
    /// A mesh's vertex attributes as lists, so vertices can be copied with every attribute and the copy moved, then
    /// written back. Texture coordinates keep their dimension.
    /// </summary>
    internal sealed class VertexCopies
    {
        private const int TexCoordChannels = 8;

        private readonly List<Vector3> _positions = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector4> _tangents = new List<Vector4>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector4>[] _texCoords = new List<Vector4>[TexCoordChannels];
        private readonly int[] _texCoordDimensions = new int[TexCoordChannels];

        public VertexCopies(Mesh mesh)
        {
            mesh.GetVertices(_positions);
            mesh.GetNormals(_normals);
            mesh.GetTangents(_tangents);
            mesh.GetColors(_colors);
            for (int channel = 0; channel < TexCoordChannels; channel++)
            {
                if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0 + channel))
                {
                    continue;
                }

                _texCoordDimensions[channel] = mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0 + channel);
                _texCoords[channel] = new List<Vector4>();
                mesh.GetUVs(channel, _texCoords[channel]);
            }
        }

        public int Count => _positions.Count;

        /// <summary>Adds a copy of vertex <paramref name="source"/> moved by <paramref name="offset"/>; returns its index.</summary>
        public int AddMovedCopy(int source, Vector3 offset)
        {
            _positions.Add(_positions[source] + offset);
            CopyLast(_normals, source);
            CopyLast(_tangents, source);
            CopyLast(_colors, source);
            foreach (List<Vector4> channel in _texCoords)
            {
                if (channel != null)
                {
                    channel.Add(channel[source]);
                }
            }

            return _positions.Count - 1;
        }

        public void WriteTo(Mesh mesh)
        {
            mesh.SetVertices(_positions);
            SetIfPresent(_normals, mesh.SetNormals);
            SetIfPresent(_tangents, mesh.SetTangents);
            SetIfPresent(_colors, mesh.SetColors);
            for (int channel = 0; channel < TexCoordChannels; channel++)
            {
                if (_texCoords[channel] != null)
                {
                    WriteTexCoords(mesh, channel);
                }
            }
        }

        private static void CopyLast<T>(List<T> attribute, int source)
        {
            if (attribute.Count > 0)
            {
                attribute.Add(attribute[source]);
            }
        }

        private static void SetIfPresent<T>(List<T> attribute, System.Action<List<T>> set)
        {
            if (attribute.Count > 0)
            {
                set(attribute);
            }
        }

        private void WriteTexCoords(Mesh mesh, int channel)
        {
            List<Vector4> values = _texCoords[channel];
            switch (_texCoordDimensions[channel])
            {
                case 2:
                    mesh.SetUVs(channel, values.ConvertAll(value => (Vector2)value));
                    break;
                case 3:
                    mesh.SetUVs(channel, values.ConvertAll(value => (Vector3)value));
                    break;
                default:
                    mesh.SetUVs(channel, values);
                    break;
            }
        }
    }
}
