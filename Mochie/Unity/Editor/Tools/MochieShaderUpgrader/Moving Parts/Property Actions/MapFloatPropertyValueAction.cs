using System.Collections.Generic;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Copies a Float property into another through a lookup
    /// </summary>
    public class MapFloatPropertyValueAction : CopyPropertyValueActionBase, IAnimationUpgradeAction
    {
        Dictionary<int, float> Map { get; }

        public MapFloatPropertyValueAction(string sourcePropertyName, string targetPropertyName, Dictionary<int, float> map) : base(sourcePropertyName, targetPropertyName, SerializedMaterialPropertyType.Float)
        {
            Map = map;
        }

        public override void RunAction(MaterialContext materialContext)
        {
            if(materialContext.TryGetInt(SourcePropertyName, out int sourceValue) && Map.TryGetValue(sourceValue, out float targetValue))
            {
                materialContext.Material.SetFloat(TargetPropertyName, targetValue);
            }
            else
            {
                #if MOCHIE_DEV
                Debug.LogWarning($"Couldn't map <b>{SourcePropertyName}</b> in Material {materialContext.Material?.name} when running action {GetType().Name} ({SourcePropertyName} -> {TargetPropertyName})");
                #endif
            }
        }

        public IEnumerable<string> AnimatedProperties => new[] { SourcePropertyName };

        public void UpgradeClip(AnimationClipContext clipContext)
        {
            clipContext.CopyCurves(SourcePropertyName, TargetPropertyName, component => component == "",
                value => Map.TryGetValue(Mathf.RoundToInt(value), out float mapped) ? mapped : value);
        }
    }
}
