using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    public class ShaderUpgradeInfo
    {
        public string ShaderName { get; private set; }
        public MochieMaterialUpgradeBase[] Upgrades { get; private set; }

        protected ShaderUpgradeInfo() {}

        public ShaderUpgradeInfo(string shaderName, params MochieMaterialUpgradeBase[] upgrades)
        {
            ShaderName = shaderName;
            Upgrades = upgrades ?? Array.Empty<MochieMaterialUpgradeBase>();
        }

        protected virtual bool IsValidUpgrade(Material material)
        {
            if(material == null || material.shader == null)
                return false;
            return material.shader.name == ShaderName;
        }

        public bool NeedsUpgrade(Material material) => IsValidUpgrade(material);

        public bool RunUpgrade(Material material) => RunUpgrade(material, Array.Empty<Material>());

        /// <summary>
        /// Upgrades <paramref name="root"/> and its <paramref name="variants"/>, parents first
        /// </summary>
        public virtual bool RunUpgrade(Material root, IReadOnlyList<Material> variants)
        {
            if(!IsValidUpgrade(root))
                return false;

            var tree = MaterialContext.CaptureTree(root, variants);
            bool anyUpgraded = false;

            foreach(var member in tree)
            {
                Undo.RecordObject(member.Key, "Upgrade Mochie Material");
                foreach(var upgrade in Upgrades)
                {
                    if(upgrade.RunUpgrade(member.Key, member.Value))
                        anyUpgraded = true;
                }
            }

            return anyUpgraded;
        }
    }
}
