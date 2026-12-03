using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Writes a converted Float value
    /// </summary>
    public class TransformFloatPropertyValueAction : CopyPropertyValueActionBase, IAnimationUpgradeAction
    {
        readonly Func<float, float> _transform;

        public TransformFloatPropertyValueAction(string sourcePropertyName, string targetPropertyName, Func<float, float> transform) : base(sourcePropertyName, targetPropertyName, SerializedMaterialPropertyType.Float)
        {
            _transform = transform;
        }

        public override void RunAction(MaterialContext materialContext)
        {
            if(materialContext.TryGetFloat(SourcePropertyName, out float value))
            {
                materialContext.Material.SetFloat(TargetPropertyName, _transform(value));
            }
            else
            {
                #if MOCHIE_DEV
                Debug.LogWarning($"Couldn't find <b>Float</b> property with name <b>{SourcePropertyName}</b> in Material {materialContext.Material?.name} when running action {GetType().Name} ({SourcePropertyName} -> {TargetPropertyName})");
                #endif
            }
        }

        public IEnumerable<string> AnimatedProperties => new[] { SourcePropertyName };

        public void UpgradeClip(AnimationClipContext clipContext)
        {
            if(SourcePropertyName == TargetPropertyName)
                clipContext.TransformCurves(SourcePropertyName, _transform, component => component == "");
            else
                clipContext.CopyCurves(SourcePropertyName, TargetPropertyName, component => component == "", _transform);
        }
    }
}
