using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Moves materials off a shader by its GUID, which also works once that shader has been deleted
    /// </summary>
    public class ChangeShaderUpgradeInfo : ShaderUpgradeInfo
    {
        const string ErrorShaderName = "Hidden/InternalErrorShader";

        public string OldShaderGuid { get; private set; }
        public string NewShaderGuid { get; private set; }

        /// <summary>
        /// Encoded release the upgrades bring materials to, or 0 if they aren't stamped
        /// </summary>
        public int ToVersion { get; private set; }

        public ChangeShaderUpgradeInfo(string shaderName, string oldShaderGuid, string newShaderGuid, params MochieMaterialUpgradeBase[] upgrades) : base(shaderName, upgrades)
        {
            OldShaderGuid = oldShaderGuid;
            NewShaderGuid = newShaderGuid;
        }

        public ChangeShaderUpgradeInfo(string shaderName, string oldShaderGuid, string newShaderGuid, string version, params MochieMaterialUpgradeBase[] upgrades)
            : this(shaderName, oldShaderGuid, newShaderGuid, upgrades)
        {
            ToVersion = MaterialVersionStamp.Encode(version);
        }

        protected override bool IsValidUpgrade(Material material)
        {
            if(material == null || material.shader == null)
                return false;

            string shaderGuid = null;
            if(material.shader.name == ErrorShaderName)
            {
                shaderGuid = GetErrorShaderGuid(material);
            }
            else
            {
                string shaderPath = AssetDatabase.GetAssetPath(material.shader);
                shaderGuid = AssetDatabase.AssetPathToGUID(shaderPath);
            }

            // If it already has the new shader, do not upgrade again
            if(!string.IsNullOrEmpty(NewShaderGuid) && shaderGuid == NewShaderGuid)
                return false;

            // Direct match with the old shader GUID
            if(!string.IsNullOrEmpty(OldShaderGuid) && shaderGuid == OldShaderGuid)
                return true;

            return false;
        }
        
        public override bool RunUpgrade(Material material, IReadOnlyList<Material> variants)
        {
            if(!IsValidUpgrade(material))
                return false;

            Shader newShader = null;
            if(!string.IsNullOrEmpty(NewShaderGuid))
            {
                string path = AssetDatabase.GUIDToAssetPath(NewShaderGuid);
                if(!string.IsNullOrEmpty(path))
                    newShader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            }

            if(newShader == null)
                newShader = Shader.Find(ShaderName);

            if(newShader == null)
            {
                Debug.LogError($"Couldn't upgrade material: Shader <b>{ShaderName}</b> with Guid <b>{NewShaderGuid}</b> not found.");
                return false;
            }

            var tree = MaterialContext.CaptureTree(material, variants);
            foreach(var member in tree)
                Undo.RecordObject(member.Key, "Upgrade Mochie Material");

            material.shader = newShader;
            foreach(var member in tree)
            {
                MaterialVariantIndex.SyncWithParent(member.Key);
                foreach(var upgrade in Upgrades)
                    upgrade.RunUpgrade(member.Key, member.Value);

                // Reset and apply keywords
                MochieShaderMaterialAutoUpgrade.ApplyShaderEditorSetup(member.Key, newShader);

                if(ToVersion > 0)
                    MaterialVersionStamp.SetVersion(member.Key, ToVersion);
            }

            return true;
        }
        
        static Regex YamlGuidExtractor
        {
            get
            {
                if(_yamlGuidExtractor == null)
                    _yamlGuidExtractor = new Regex(@"m_Shader:\s*\{fileID:\s*\d+,\s*guid:\s*([a-zA-Z0-9]+)");
                return _yamlGuidExtractor;
            }
        }

        static Regex _yamlGuidExtractor;

        static string GetErrorShaderGuid(Material material)
        {
            string materialPath = AssetDatabase.GetAssetPath(material);
            if(string.IsNullOrEmpty(materialPath))
                return null;

            string fullMaterialPath = FileUtil.GetPhysicalPath(materialPath);
            if(string.IsNullOrEmpty(fullMaterialPath) || !File.Exists(fullMaterialPath))
                return null;

            // Open material as text and extract expected shader guid from it
            try
            {
                using(var reader = new StreamReader(fullMaterialPath))
                {
                    string line;
                    while((line = reader.ReadLine()) != null)
                    {
                        var match = YamlGuidExtractor.Match(line);
                        if(match.Success)
                            return match.Groups[1].Value;
                    }
                }
            }
#if MOCHIE_DEV
            catch(Exception ex)
            {
                Debug.LogWarning($"Couldn't read material file '{fullMaterialPath}': {ex.Message}");
            }
#else
            catch(Exception) {}
#endif

            return null;
        }
    }
}