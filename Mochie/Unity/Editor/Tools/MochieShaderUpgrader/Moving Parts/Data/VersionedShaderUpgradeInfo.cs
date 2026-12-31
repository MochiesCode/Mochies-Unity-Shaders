using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// In-place upgrades for a shader family that shares its properties
    /// </summary>
    public class VersionedShaderUpgradeInfo : ShaderUpgradeInfo
    {
        public string[] ShaderNames { get; private set; }
        public VersionStep[] Steps { get; private set; }

        static Dictionary<string, VersionStep[]> _stepsByShader;

        // Shaders renamed after their steps shipped, which the shipped registrations can't list
        static readonly Dictionary<string, string> RenamedShaders = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Hidden/Mochie/Underwater", "Mochie/Underwater" },
            { "Hidden/Mochie/Underwater Pro", "Mochie/Underwater Pro" },
            { "Hidden/Mochie/Glass (Two Pass)", "Mochie/Glass (Two Pass)" }
        };

        /// <summary>
        /// The name <paramref name="shaderName"/> is registered under
        /// </summary>
        static string RegisteredName(string shaderName)
        {
            return shaderName != null && RenamedShaders.TryGetValue(shaderName, out string registered) ? registered : shaderName;
        }

        public VersionedShaderUpgradeInfo(string[] shaderNames, params VersionStep[] steps)
        {
            ShaderNames = shaderNames ?? Array.Empty<string>();
            Steps = (steps ?? Array.Empty<VersionStep>()).OrderBy(step => step.ToVersion).ToArray();
        }

        protected override bool IsValidUpgrade(Material material)
        {
            var root = MaterialVariantIndex.GetRoot(material);
            return root != null && root.shader != null && ShaderNames.Contains(RegisteredName(root.shader.name)) && HasPendingSteps(material);
        }

        public override bool RunUpgrade(Material root, IReadOnlyList<Material> variants)
        {
            if(root == null || root.shader == null || !ShaderNames.Contains(RegisteredName(root.shader.name)))
                return false;
            return RunPendingSteps(root, variants);
        }

        /// <summary>
        /// Every registered step for <paramref name="shaderName"/>, oldest first
        /// </summary>
        public static VersionStep[] GetSteps(string shaderName)
        {
            if(_stepsByShader == null)
                _stepsByShader = new Dictionary<string, VersionStep[]>(StringComparer.Ordinal);

            if(!_stepsByShader.TryGetValue(shaderName, out var steps))
            {
                string registered = RegisteredName(shaderName);
                steps = MochieShaderMaterialAutoUpgrade.ShaderUpgrades
                    .OfType<VersionedShaderUpgradeInfo>()
                    .Where(info => info.ShaderNames.Contains(registered))
                    .SelectMany(info => info.Steps)
                    .OrderBy(step => step.ToVersion)
                    .ToArray();
                _stepsByShader[shaderName] = steps;
            }
            return steps;
        }

        /// <summary>
        /// Forgets the steps collected by <see cref="GetSteps"/>
        /// </summary>
        internal static void ClearStepCache()
        {
            _stepsByShader = null;
        }

        /// <summary>
        /// Shader names that share steps with <paramref name="shaderName"/>, including itself
        /// </summary>
        public static HashSet<string> GetFamily(string shaderName)
        {
            var family = new HashSet<string>(StringComparer.Ordinal) { shaderName };
            string registered = RegisteredName(shaderName);
            foreach(var info in MochieShaderMaterialAutoUpgrade.ShaderUpgrades.OfType<VersionedShaderUpgradeInfo>())
            {
                if(info.ShaderNames.Contains(registered))
                    family.UnionWith(info.ShaderNames);
            }
            return family;
        }

        /// <summary>
        /// Does <paramref name="material"/> have steps it hasn't run yet
        /// </summary>
        public static bool HasPendingSteps(Material material)
        {
            var root = MaterialVariantIndex.GetRoot(material);
            if(root == null || root.shader == null)
                return false;

            var steps = GetSteps(root.shader.name);
            if(steps.Length == 0 || !MaterialVersionStamp.TryGetCurrentVersion(root.shader, out int currentVersion))
                return false;

            if(!steps.Any(step => step.ToVersion <= currentVersion))
                return false;

            if(!MaterialVersionStamp.TryGetVersion(material, out int materialVersion))
                return false;

            return steps.Any(step => step.ToVersion > materialVersion && step.ToVersion <= currentVersion);
        }

        /// <summary>
        /// Runs the pending steps on <paramref name="root"/> and its <paramref name="variants"/> in lockstep
        /// </summary>
        public static bool RunPendingSteps(Material root, IReadOnlyList<Material> variants)
        {
            if(root == null || root.shader == null)
                return false;

            var shader = root.shader;
            var steps = GetSteps(shader.name);
            if(steps.Length == 0 || !MaterialVersionStamp.TryGetCurrentVersion(shader, out int currentVersion))
                return false;

            var members = new List<Material> { root };
            if(variants != null)
                members.AddRange(variants.Where(variant => variant != null && variant != root));

            var versions = new Dictionary<Material, int>();
            foreach(var member in members)
            {
                if(MaterialVersionStamp.TryGetVersion(member, out int version))
                    versions[member] = version;
            }

            var pendingSteps = steps.Where(step => step.ToVersion <= currentVersion && versions.Values.Any(version => version < step.ToVersion)).ToArray();
            if(pendingSteps.Length == 0)
                return false;

            members = members.Where(versions.ContainsKey).ToList();
            var startVersions = new Dictionary<Material, int>(versions);

            foreach(var member in members)
            {
                Undo.RecordObject(member, "Upgrade Mochie Material");

                // Unity bug: without a read first, the first Set of a property the .mat file doesn't have yet is lost on save
                member.GetFloat(MaterialVersionStamp.PropertyName);
            }

            foreach(var release in pendingSteps.GroupBy(step => step.ToVersion))
            {
                var behind = new HashSet<Material>(members.Where(member => versions[member] < release.Key));
                foreach(var step in release)
                {
                    foreach(var member in MaterialContext.CaptureTree(root, members.Where(member => member != root).ToList()))
                    {
                        if(behind.Contains(member.Key))
                            step.Upgrade.RunUpgrade(member.Key, member.Value);
                    }

                    if(root.shader != shader)
                    {
                        foreach(var member in behind)
                            versions[member] = release.Key;

                        foreach(var member in members)
                        {
                            MaterialVariantIndex.SyncWithParent(member);
                            MochieShaderMaterialAutoUpgrade.ApplyShaderEditorSetup(member, shader);
                            if(versions[member] > startVersions[member])
                                MaterialVersionStamp.SetVersion(member, versions[member]);
                        }
                        return true;
                    }
                }

                foreach(var member in behind)
                    versions[member] = release.Key;
            }

            foreach(var member in members)
            {
                if(startVersions[member] < currentVersion)
                    MaterialVersionStamp.SetVersion(member, currentVersion);
            }

            return true;
        }
    }
}
