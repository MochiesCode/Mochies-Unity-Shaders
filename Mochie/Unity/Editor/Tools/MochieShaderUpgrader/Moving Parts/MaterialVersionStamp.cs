using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Reads the material version stamp
    /// </summary>
    public static class MaterialVersionStamp
    {
        public const string PropertyName = "_MochieMaterialVersion";

        static readonly Dictionary<string, int> PendingSaveVersions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public enum ReadResult
        {
            /// <summary>The file has a stamp</summary>
            Found,
            /// <summary>The file has no stamp (before v1.78)</summary>
            Missing,
            /// <summary>No text .mat file to read, treated as up to date</summary>
            Unreadable
        }

        static readonly Regex StampExtractor = new Regex($@"^\s*-\s*{PropertyName}:\s*(-?\d+(?:\.\d+)?)\s*$");
        static readonly Regex VersionParser = new Regex(@"^v?(\d+)\.(\d+)(?:\.(\d+)|-beta\.(\d+))?$");

        /// <summary>
        /// Encodes a package version as <c>major * 10000 + minor * 100 + patch</c>
        /// </summary>
        public static int Encode(string version)
        {
            var match = VersionParser.Match(version ?? "");
            bool valid = match.Success;
            int major = valid ? int.Parse(match.Groups[1].Value) : 0;
            int minor = valid ? int.Parse(match.Groups[2].Value) : 0;
            int patch = valid && match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : 0;
            if(valid && match.Groups[4].Success)
            {
                int beta = int.Parse(match.Groups[4].Value);
                valid = beta >= 1 && (minor > 0 ? beta <= 49 : major >= 1);
                if(minor > 0)
                {
                    minor--;
                    patch = 50 + beta;
                }
                else
                {
                    major--;
                    minor = 99;
                    patch = beta;
                }
            }
            if(!valid || minor > 99 || patch > 99)
                throw new ArgumentException($"'{version}' isn't a version like 2.0, 2.0.1 or 2.0-beta.1", nameof(version));

            return major * 10000 + minor * 100 + patch;
        }

        /// <summary>
        /// Current package version, from the stamp property's default in the shader
        /// </summary>
        public static bool TryGetCurrentVersion(Shader shader, out int version)
        {
            version = 0;
            if(shader == null)
                return false;

            int index = shader.FindPropertyIndex(PropertyName);
            if(index < 0)
                return false;

            version = Mathf.RoundToInt(shader.GetPropertyDefaultFloatValue(index));
            return true;
        }

        /// <summary>
        /// Version the material is at: an unsaved upgrade's version, else the stamp on disk
        /// </summary>
        public static bool TryGetVersion(Material material, out int version)
        {
            version = 0;
            string assetPath = AssetDatabase.GetAssetPath(material);
            if(!string.IsNullOrEmpty(assetPath) && PendingSaveVersions.TryGetValue(assetPath, out version))
                return true;

            switch(ReadFromDisk(material, out version))
            {
                case ReadResult.Found:
                    return true;
                case ReadResult.Missing:
                    #if UNITY_2022_1_OR_NEWER
                    if(material.parent != null)
                        return TryGetVersion(material.parent, out version);
                    #endif
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Stamps <paramref name="version"/> on the material in memory until it's saved
        /// </summary>
        public static void SetVersion(Material material, int version)
        {
            material.SetFloat(PropertyName, version);

            #if UNITY_2022_1_OR_NEWER
            if(material.parent != null && material.IsPropertyOverriden(PropertyName) && Mathf.RoundToInt(material.parent.GetFloat(PropertyName)) == version)
                material.RevertPropertyOverride(PropertyName);
            #endif

            string assetPath = AssetDatabase.GetAssetPath(material);
            if(!string.IsNullOrEmpty(assetPath))
                PendingSaveVersions[assetPath] = version;
        }

        /// <summary>
        /// Forgets the unsaved upgrade of <paramref name="assetPath"/>
        /// </summary>
        public static bool ConsumePendingSave(string assetPath) => PendingSaveVersions.Remove(assetPath);

        /// <summary>
        /// Version stamped in the material's .mat file on disk
        /// </summary>
        public static ReadResult ReadFromDisk(Material material, out int version)
        {
            version = 0;
            string assetPath = AssetDatabase.GetAssetPath(material);
            if(string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || !AssetDatabase.IsMainAsset(material))
                return ReadResult.Unreadable;

            string fullPath = FileUtil.GetPhysicalPath(assetPath);
            if(string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                return ReadResult.Unreadable;

            try
            {
                using(var reader = new StreamReader(fullPath))
                {
                    string line = reader.ReadLine();
                    if(line == null || !line.StartsWith("%YAML", StringComparison.Ordinal))
                        return ReadResult.Unreadable;

                    while((line = reader.ReadLine()) != null)
                    {
                        var match = StampExtractor.Match(line);
                        if(match.Success)
                        {
                            version = Mathf.RoundToInt(float.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
                            return ReadResult.Found;
                        }
                    }
                }
            }
#if MOCHIE_DEV
            catch(Exception ex)
            {
                Debug.LogWarning($"Couldn't read material file '{fullPath}': {ex.Message}");
                return ReadResult.Unreadable;
            }
#else
            catch(Exception)
            {
                return ReadResult.Unreadable;
            }
#endif

            return ReadResult.Missing;
        }
    }
}
