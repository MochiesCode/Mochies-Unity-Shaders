using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Snapshot of a material's saved values, taken before an upgrade changes anything
    /// </summary>
    public class MaterialContext
    {
        public Material Material { get; private set; }

        /// <summary>
        /// Snapshot of the parent material, for variants
        /// </summary>
        public MaterialContext Parent { get; private set; }

        public bool IsVariant => Parent != null;

        /// <summary>
        /// Saved custom render queue, -1 for the shader's queue
        /// </summary>
        public int CustomRenderQueue { get; private set; } = -1;

        readonly Dictionary<string, float> _floats = new Dictionary<string, float>(StringComparer.Ordinal);
        readonly Dictionary<string, int> _ints = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<string, Color> _colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        readonly Dictionary<string, TextureContainer> _textures = new Dictionary<string, TextureContainer>(StringComparer.Ordinal);
        readonly HashSet<string> _keywords = new HashSet<string>(StringComparer.Ordinal);

        HashSet<string> _savedInFile;
        bool _savedInFileRead;

        private MaterialContext() {}

        public MaterialContext(Material material, MaterialContext parent = null)
        {
            if(material == null)
                throw new ArgumentNullException(nameof(material), "Material can't be null");

            Material = material;
            Parent = parent;

            var serializedMaterial = new SerializedObject(Material);

            var renderQueue = serializedMaterial.FindProperty("m_CustomRenderQueue");
            if(renderQueue != null)
                CustomRenderQueue = renderQueue.intValue;

            ExtractKeywords(serializedMaterial.FindProperty("m_ValidKeywords"));
            ExtractKeywords(serializedMaterial.FindProperty("m_InvalidKeywords"));
            var legacyKeywords = serializedMaterial.FindProperty("m_ShaderKeywords");
            if(legacyKeywords != null && legacyKeywords.propertyType == SerializedPropertyType.String)
                _keywords.UnionWith(legacyKeywords.stringValue.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));

            var savedProps = serializedMaterial.FindProperty("m_SavedProperties");
            if(savedProps == null)
                return;

            ExtractFloats(savedProps.FindPropertyRelative("m_Floats"));
            ExtractInts(savedProps.FindPropertyRelative("m_Ints"));
            ExtractColors(savedProps.FindPropertyRelative("m_Colors"));
            ExtractTextures(savedProps.FindPropertyRelative("m_TexEnvs"));
        }

        /// <summary>
        /// Snapshots <paramref name="root"/> and its variants, parents first
        /// </summary>
        public static List<KeyValuePair<Material, MaterialContext>> CaptureTree(Material root, IReadOnlyList<Material> variants)
        {
            var result = new List<KeyValuePair<Material, MaterialContext>>();
            var byMaterial = new Dictionary<Material, MaterialContext>();

            void Add(Material material)
            {
                MaterialContext parent = null;
                #if UNITY_2022_1_OR_NEWER
                if(material.parent != null)
                    byMaterial.TryGetValue(material.parent, out parent);
                #endif
                var context = new MaterialContext(material, parent);
                byMaterial[material] = context;
                result.Add(new KeyValuePair<Material, MaterialContext>(material, context));
            }

            Add(root);
            if(variants != null)
            {
                foreach(var variant in variants)
                {
                    if(variant != null && !byMaterial.ContainsKey(variant))
                        Add(variant);
                }
            }
            return result;
        }

        void ExtractKeywords(SerializedProperty keywords)
        {
            if(keywords == null || !keywords.isArray)
                return;

            for(int i = 0; i < keywords.arraySize; i++)
            {
                string keyword = keywords.GetArrayElementAtIndex(i).stringValue;
                if(!string.IsNullOrEmpty(keyword))
                    _keywords.Add(keyword);
            }
        }

        void ExtractFloats(SerializedProperty floatProperties)
        {
            if(floatProperties == null || !floatProperties.isArray)
                return;

            for(int i = 0; i < floatProperties.arraySize; i++)
            {
                var child = floatProperties.GetArrayElementAtIndex(i);
                string key = GetPropertyKey(child);
                if(string.IsNullOrEmpty(key))
                    continue;

                float val = child.type == "pair" ? child.FindPropertyRelative("second").floatValue : child.floatValue;
                _floats[key] = val;
            }
        }

        void ExtractInts(SerializedProperty intProperties)
        {
            if(intProperties == null || !intProperties.isArray)
                return;

            for(int i = 0; i < intProperties.arraySize; i++)
            {
                var child = intProperties.GetArrayElementAtIndex(i);
                string key = GetPropertyKey(child);
                if(string.IsNullOrEmpty(key))
                    continue;

                int val = child.type == "pair" ? child.FindPropertyRelative("second").intValue : child.intValue;
                _ints[key] = val;
            }
        }

        void ExtractColors(SerializedProperty colorProperties)
        {
            if(colorProperties == null || !colorProperties.isArray)
                return;

            for(int i = 0; i < colorProperties.arraySize; i++)
            {
                var child = colorProperties.GetArrayElementAtIndex(i);
                string key = GetPropertyKey(child);
                if(string.IsNullOrEmpty(key))
                    continue;

                Color val = child.type == "pair" ? child.FindPropertyRelative("second").colorValue : child.colorValue;
                _colors[key] = val;
            }
        }

        void ExtractTextures(SerializedProperty textureProperties)
        {
            if(textureProperties == null || !textureProperties.isArray)
                return;

            for(int i = 0; i < textureProperties.arraySize; i++)
            {
                var child = textureProperties.GetArrayElementAtIndex(i);
                string key = GetPropertyKey(child);
                if(string.IsNullOrEmpty(key))
                    continue;

                var valueContainer = child.FindPropertyRelative("second");
                if(valueContainer != null)
                {
                    var texProp = valueContainer.FindPropertyRelative("m_Texture");
                    var offsetProp = valueContainer.FindPropertyRelative("m_Offset");
                    var scaleProp = valueContainer.FindPropertyRelative("m_Scale");

                    _textures[key] = new TextureContainer
                    {
                        texture = texProp?.objectReferenceValue as Texture,
                        offset = offsetProp != null ? offsetProp.vector2Value : Vector2.zero,
                        scale = scaleProp != null ? scaleProp.vector2Value : Vector2.one
                    };
                }
            }
        }

        static string GetPropertyKey(SerializedProperty element)
        {
            var keyProp = element.FindPropertyRelative("first");
            if(keyProp != null && !string.IsNullOrEmpty(keyProp.stringValue))
                return keyProp.stringValue;

            return element.displayName;
        }

        /// <summary>
        /// Try to get the float value of <paramref name="propertyName"/>
        /// </summary>
        /// <param name="propertyName">Property to get value off</param>
        /// <param name="value">Value if true returned, otherwise default</param>
        /// <returns>True if value was found</returns>
        public bool TryGetFloat(string propertyName, out float value)
        {
            if(_floats.TryGetValue(propertyName, out value))
                return true;

            // Fallback: Check if serialized as integer
            if(_ints.TryGetValue(propertyName, out int intVal))
            {
                value = intVal;
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>
        /// Try to get the texture value of <paramref name="propertyName"/>
        /// </summary>
        /// <param name="propertyName">Property to get value off</param>
        /// <param name="value">Value if true returned, otherwise default</param>
        /// <returns>True if value was found</returns>
        public bool TryGetTexture(string propertyName, out TextureContainer value)
        {
            return _textures.TryGetValue(propertyName, out value);
        }
        
        /// <summary>
        /// Try to get the int value of <paramref name="propertyName"/>
        /// </summary>
        /// <param name="propertyName">Property to get value off</param>
        /// <param name="value">Value if true returned, otherwise default</param>
        /// <returns>True if value was found</returns>
        public bool TryGetInt(string propertyName, out int value)
        {
            if(_ints.TryGetValue(propertyName, out value))
                return true;

            // Fallback: Check if serialized as float (common in Unity ShaderLab)
            if(_floats.TryGetValue(propertyName, out float floatVal))
            {
                value = Mathf.RoundToInt(floatVal);
                return true;
            }

            value = default;
            return false;
        }
        
        /// <summary>
        /// Try to get the Color value of <paramref name="propertyName"/>. Also used for Vectors
        /// </summary>
        /// <param name="propertyName">Property to get value off</param>
        /// <param name="value">Value if true returned, otherwise default</param>
        /// <returns>True if value was found</returns>
        public bool TryGetColorOrVector(string propertyName, out Color value)
        {
            return _colors.TryGetValue(propertyName, out value);
        }

        /// <summary>
        /// Was <paramref name="keyword"/> enabled, including keywords the shader no longer declares
        /// </summary>
        public bool HasKeyword(string keyword) => _keywords.Contains(keyword);

        /// <summary>
        /// Did the material's .mat file save a value for <paramref name="propertyName"/>
        /// </summary>
        public bool WasSaved(string propertyName)
        {
            if(!_savedInFileRead)
            {
                _savedInFile = ReadSavedPropertyNames(Material);
                _savedInFileRead = true;
            }
            if(_savedInFile != null)
                return _savedInFile.Contains(propertyName);
            return _floats.ContainsKey(propertyName) || _ints.ContainsKey(propertyName) || _colors.ContainsKey(propertyName) || _textures.ContainsKey(propertyName);
        }

        /// <summary>
        /// Float value the material's .mat file saved for <paramref name="propertyName"/>, from before any step changed it
        /// </summary>
        public bool TryGetSavedFloat(string propertyName, out float value)
        {
            value = default;
            string assetPath = AssetDatabase.GetAssetPath(Material);
            if(string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || !AssetDatabase.IsMainAsset(Material))
                return false;

            string fullPath = FileUtil.GetPhysicalPath(assetPath);
            if(string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                return false;

            string prefix = "    - " + propertyName + ":";
            try
            {
                bool inProperties = false;
                foreach(string line in File.ReadLines(fullPath))
                {
                    if(!inProperties)
                    {
                        inProperties = line.TrimEnd() == "  m_SavedProperties:";
                        continue;
                    }

                    if(!line.StartsWith("    ", StringComparison.Ordinal))
                        break;
                    if(line.StartsWith(prefix, StringComparison.Ordinal))
                        return float.TryParse(line.Substring(prefix.Length).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value);
                }
            }
            catch(Exception)
            {
            }
            return false;
        }

        /// <summary>
        /// Names of the properties saved in the material's .mat file, null if it can't be read
        /// </summary>
        static HashSet<string> ReadSavedPropertyNames(Material material)
        {
            string assetPath = AssetDatabase.GetAssetPath(material);
            if(string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) || !AssetDatabase.IsMainAsset(material))
                return null;

            string fullPath = FileUtil.GetPhysicalPath(assetPath);
            if(string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                return null;

            try
            {
                HashSet<string> names = null;
                foreach(string line in File.ReadLines(fullPath))
                {
                    if(names == null)
                    {
                        if(line.TrimEnd() == "  m_SavedProperties:")
                            names = new HashSet<string>(StringComparer.Ordinal);
                        continue;
                    }

                    if(!line.StartsWith("    ", StringComparison.Ordinal))
                        break;
                    if(!line.StartsWith("    - ", StringComparison.Ordinal))
                        continue;

                    int colon = line.IndexOf(':', 6);
                    if(colon < 0)
                        continue;

                    string name = line.Substring(6, colon - 6);
                    if(name == "first")
                        return null;
                    names.Add(name);
                }
                return names;
            }
#if MOCHIE_DEV
            catch(Exception ex)
            {
                Debug.LogWarning($"Couldn't read material file '{fullPath}': {ex.Message}");
                return null;
            }
#else
            catch(Exception)
            {
                return null;
            }
#endif
        }

        /// <summary>
        /// Float value the material has: its own, its parent's, or the shader's default
        /// </summary>
        public float GetFloat(string propertyName, float fallback = 0f)
        {
            if(TryGetFloat(propertyName, out float value))
                return value;
            if(Parent != null)
                return Parent.GetFloat(propertyName, fallback);
            return Material.HasProperty(propertyName) ? Material.GetFloat(propertyName) : fallback;
        }

        /// <summary>
        /// Int value the material has: its own, its parent's, or the shader's default
        /// </summary>
        public int GetInt(string propertyName, int fallback = 0)
        {
            if(TryGetInt(propertyName, out int value))
                return value;
            if(Parent != null)
                return Parent.GetInt(propertyName, fallback);
            return Material.HasProperty(propertyName) ? Mathf.RoundToInt(Material.GetFloat(propertyName)) : fallback;
        }

        /// <summary>
        /// Color or Vector value the material has: its own, its parent's, or the shader's default
        /// </summary>
        public Color GetColorOrVector(string propertyName, Color fallback = default)
        {
            if(TryGetColorOrVector(propertyName, out Color value))
                return value;
            if(Parent != null)
                return Parent.GetColorOrVector(propertyName, fallback);
            return Material.HasProperty(propertyName) ? Material.GetColor(propertyName) : fallback;
        }

        /// <summary>
        /// Texture slot the material has: its own, its parent's, or the current material's
        /// </summary>
        public TextureContainer GetTexture(string propertyName)
        {
            if(TryGetTexture(propertyName, out var value))
                return value;
            if(Parent != null)
                return Parent.GetTexture(propertyName);
            if(Material.HasProperty(propertyName))
                return new TextureContainer { texture = Material.GetTexture(propertyName), offset = Material.GetTextureOffset(propertyName), scale = Material.GetTextureScale(propertyName) };
            return new TextureContainer { scale = Vector2.one };
        }
    }
}