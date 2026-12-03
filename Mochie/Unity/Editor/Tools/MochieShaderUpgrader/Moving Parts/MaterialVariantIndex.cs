using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Finds material variants, from the m_Parent line of every .mat file
    /// </summary>
    public static class MaterialVariantIndex
    {
        static readonly Regex ParentGuidExtractor = new Regex(@"^\s*m_Parent:\s*\{fileID:\s*-?\d+,\s*guid:\s*([0-9a-fA-F]{32})");

        static Dictionary<string, List<string>> _childPathsByParentGuid;

        public static void Invalidate() => _childPathsByParentGuid = null;

        /// <summary>
        /// The material at the top of <paramref name="material"/>'s variant chain
        /// </summary>
        public static Material GetRoot(Material material)
        {
            #if UNITY_2022_1_OR_NEWER
            var seen = new HashSet<Material>();
            while(material != null && material.parent != null && seen.Add(material))
                material = material.parent;
            #endif
            return material;
        }

        /// <summary>
        /// Every variant below <paramref name="root"/>, parents first
        /// </summary>
        public static List<Material> GetDescendants(Material root)
        {
            var result = new List<Material>();
            #if UNITY_2022_1_OR_NEWER
            if(root == null)
                return result;

            var index = GetIndex();
            var queue = new Queue<Material>();
            var seen = new HashSet<Material> { root };
            queue.Enqueue(root);

            while(queue.Count > 0)
            {
                var parent = queue.Dequeue();
                string parentGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(parent));
                if(string.IsNullOrEmpty(parentGuid) || !index.TryGetValue(parentGuid, out var childPaths))
                    continue;

                foreach(string childPath in childPaths)
                {
                    var child = AssetDatabase.LoadAssetAtPath<Material>(childPath);
                    if(child == null || child.parent != parent || !seen.Add(child))
                        continue;
                    result.Add(child);
                    queue.Enqueue(child);
                }
            }
            #endif
            return result;
        }

        /// <summary>
        /// Makes a variant pick up its parent's current shader
        /// </summary>
        public static void SyncWithParent(Material variant)
        {
            #if UNITY_2022_1_OR_NEWER
            if(variant != null && variant.parent != null)
                variant.SetFloat(MaterialVersionStamp.PropertyName, variant.GetFloat(MaterialVersionStamp.PropertyName));
            #endif
        }

        static Dictionary<string, List<string>> GetIndex()
        {
            if(_childPathsByParentGuid != null)
                return _childPathsByParentGuid;

            _childPathsByParentGuid = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach(string guid in AssetDatabase.FindAssets("t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if(!path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                    continue;

                string parentGuid = ReadParentGuid(path);
                if(string.IsNullOrEmpty(parentGuid))
                    continue;

                if(!_childPathsByParentGuid.TryGetValue(parentGuid, out var children))
                    _childPathsByParentGuid[parentGuid] = children = new List<string>();
                children.Add(path);
            }
            return _childPathsByParentGuid;
        }

        static string ReadParentGuid(string assetPath)
        {
            string fullPath = FileUtil.GetPhysicalPath(assetPath);
            if(string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                return null;

            try
            {
                using(var reader = new StreamReader(fullPath))
                {
                    string line = reader.ReadLine();
                    if(line == null || !line.StartsWith("%YAML", StringComparison.Ordinal))
                        return null;

                    while((line = reader.ReadLine()) != null && !line.Contains("m_SavedProperties"))
                    {
                        var match = ParentGuidExtractor.Match(line);
                        if(match.Success)
                            return match.Groups[1].Value;
                    }
                }
            }
            catch(Exception) {}

            return null;
        }
    }
}
