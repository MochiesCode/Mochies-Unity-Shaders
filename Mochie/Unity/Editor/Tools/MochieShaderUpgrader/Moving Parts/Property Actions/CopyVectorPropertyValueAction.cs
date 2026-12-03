using System.Collections.Generic;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    public class CopyVectorPropertyValueAction : CopyPropertyValueActionBase, IAnimationUpgradeAction
    {
        public CopyVectorPropertyValueAction(string sourcePropertyName, string targetPropertyName) : base(sourcePropertyName, targetPropertyName, SerializedMaterialPropertyType.Vector) {}

        public override void RunAction(MaterialContext materialContext)
        {
            if(materialContext.TryGetColorOrVector(SourcePropertyName, out Color vectorValue))
            {
                materialContext.Material.SetVector(TargetPropertyName, vectorValue);
            }
            else
            {
                #if MOCHIE_DEV
                Debug.LogWarning($"Couldn't find <b>Vector</b> property with name <b>{SourcePropertyName}</b> in Material {materialContext.Material?.name} when running action {GetType().Name} ({SourcePropertyName} -> {TargetPropertyName})");
                #endif
            }
        }

        public IEnumerable<string> AnimatedProperties => new[] { SourcePropertyName };

        public void UpgradeClip(AnimationClipContext clipContext)
        {
            clipContext.CopyCurves(SourcePropertyName, TargetPropertyName, component => component != "");
        }
    }
}
