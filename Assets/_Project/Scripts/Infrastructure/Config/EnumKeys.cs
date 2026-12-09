using System;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>Enum values as lower-case keys in JSON files ("dlss", "high"), parsed without regard to case.</summary>
    public static class EnumKeys
    {
        public static string KeyOf<T>(T value) where T : struct, Enum
        {
            return value.ToString().ToLowerInvariant();
        }

        /// <exception cref="ArgumentException">The key names no value of <typeparamref name="T"/>.</exception>
        public static T Parse<T>(string key, string fieldName) where T : struct, Enum
        {
            if (string.IsNullOrWhiteSpace(key) || int.TryParse(key, out int _) || !Enum.TryParse(key, true, out T value))
            {
                string allowed = string.Join(", ", Array.ConvertAll(Enum.GetNames(typeof(T)), name => name.ToLowerInvariant()));
                throw new ArgumentException($"'{fieldName}' is '{key}'; use one of: {allowed}.");
            }

            return value;
        }
    }
}
