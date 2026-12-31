using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// An animation clip being upgraded
    /// </summary>
    public class AnimationClipContext
    {
        const string MaterialPrefix = "material.";

        public AnimationClip Clip { get; private set; }

        /// <summary>
        /// Shaders the running step is safe for, any other shader with its properties blocks it
        /// </summary>
        public IReadOnlyCollection<string> ShaderFamily { get; internal set; }

        /// <summary>
        /// Whether existing curves can be changed in place, since the clip's version is tracked
        /// </summary>
        public bool CanModifyInPlace { get; private set; }

        /// <summary>
        /// Only count what would change
        /// </summary>
        public bool DryRun { get; private set; }

        /// <summary>
        /// Something was changed (or would be, in a dry run)
        /// </summary>
        public bool Changed { get; private set; }

        readonly List<EditorCurveBinding> _bindings;
        readonly HashSet<string> _bindingKeys = new HashSet<string>(StringComparer.Ordinal);

        public AnimationClipContext(AnimationClip clip, bool canModifyInPlace, bool dryRun)
        {
            Clip = clip;
            CanModifyInPlace = canModifyInPlace;
            DryRun = dryRun;
            _bindings = new List<EditorCurveBinding>(AnimationUtility.GetCurveBindings(clip));
            foreach(var binding in _bindings)
                _bindingKeys.Add(Key(binding));
        }

        /// <summary>
        /// Adds a copy of every <paramref name="sourceProperty"/> curve under <paramref name="targetProperty"/>
        /// </summary>
        public int CopyCurves(string sourceProperty, string targetProperty, Func<string, bool> componentFilter = null, Func<float, float> valueMap = null)
        {
            if(sourceProperty == targetProperty)
                return 0;

            int added = 0;
            bool checkedAmbiguity = false;

            foreach(var binding in _bindings.ToArray())
            {
                if(!TryGetComponent(binding, sourceProperty, out string component) || componentFilter != null && !componentFilter(component))
                    continue;

                var target = binding;
                target.propertyName = MaterialPrefix + targetProperty + component;
                if(_bindingKeys.Contains(Key(target)))
                    continue;

                if(!checkedAmbiguity)
                {
                    if(MochieAnimationClipUpgrader.IsDeclaredElsewhere(sourceProperty, targetProperty, ShaderFamily, out string otherShader, component == ""))
                    {
                        if(!DryRun)
                            Debug.LogWarning($"[MochieShaderUpgrader] Didn't copy <b>{sourceProperty}</b> to <b>{targetProperty}</b> in animation clip <b>{Clip.name}</b>: shader <b>{otherShader}</b> also has both properties, so the clip may be animating it. Update the clip by hand if it's for a Mochie shader.", Clip);
                        return 0;
                    }
                    checkedAmbiguity = true;
                }

                added++;
                if(DryRun)
                {
                    Changed = true;
                    continue;
                }

                var curve = AnimationUtility.GetEditorCurve(Clip, binding);
                if(curve == null)
                    continue;

                AnimationUtility.SetEditorCurve(Clip, target, valueMap != null ? Remap(curve, valueMap) : curve);
                _bindings.Add(target);
                _bindingKeys.Add(Key(target));
                Changed = true;
            }

            return added;
        }

        /// <summary>
        /// Converts the keyframe values of every <paramref name="property"/> curve
        /// </summary>
        public int TransformCurves(string property, Func<float, float> valueMap, Func<string, bool> componentFilter = null)
        {
            int changed = 0;
            bool checkedAmbiguity = false;

            foreach(var binding in _bindings.ToArray())
            {
                if(!TryGetComponent(binding, property, out string component) || componentFilter != null && !componentFilter(component))
                    continue;

                if(!checkedAmbiguity)
                {
                    if(MochieAnimationClipUpgrader.IsDeclaredElsewhere(property, property, ShaderFamily, out string otherShader, component == ""))
                    {
                        if(!DryRun)
                            Debug.LogWarning($"[MochieShaderUpgrader] Didn't convert <b>{property}</b> in animation clip <b>{Clip.name}</b>: shader <b>{otherShader}</b> also has it, so the clip may be animating that one. Update the clip by hand if it's for a Mochie shader.", Clip);
                        return 0;
                    }
                    checkedAmbiguity = true;
                }

                if(!CanModifyInPlace)
                {
                    if(!DryRun)
                        Debug.LogWarning($"[MochieShaderUpgrader] Couldn't convert <b>{property}</b> in animation clip <b>{Clip.name}</b> because its import settings hold someone else's data, so the clip's version can't be tracked. Update the clip by hand.", Clip);
                    return 0;
                }

                changed++;
                Changed = true;
                if(DryRun)
                    continue;

                var curve = AnimationUtility.GetEditorCurve(Clip, binding);
                if(curve != null)
                    AnimationUtility.SetEditorCurve(Clip, binding, Remap(curve, valueMap));
            }
            return changed;
        }

        static bool TryGetComponent(EditorCurveBinding binding, string property, out string component)
        {
            component = null;
            if(binding.type == null || !typeof(Renderer).IsAssignableFrom(binding.type))
                return false;

            string name = binding.propertyName;
            string prefix = MaterialPrefix + property;
            if(!name.StartsWith(prefix, StringComparison.Ordinal))
                return false;

            if(name.Length == prefix.Length)
                component = "";
            else if(name[prefix.Length] == '.' && name.IndexOf('.', prefix.Length + 1) < 0)
                component = name.Substring(prefix.Length);
            else
                return false;
            return true;
        }

        static AnimationCurve Remap(AnimationCurve curve, Func<float, float> valueMap)
        {
            var keys = curve.keys;
            var stepped = new bool[keys.Length * 2];
            for(int i = 0; i < keys.Length; i++)
            {
                stepped[i * 2] = float.IsInfinity(keys[i].inTangent);
                stepped[i * 2 + 1] = float.IsInfinity(keys[i].outTangent);
                keys[i].value = valueMap(keys[i].value);
            }

            var result = new AnimationCurve(keys) { preWrapMode = curve.preWrapMode, postWrapMode = curve.postWrapMode };
            for(int i = 0; i < keys.Length; i++)
            {
                AnimationUtility.SetKeyBroken(result, i, true);
                AnimationUtility.SetKeyLeftTangentMode(result, i, stepped[i * 2] ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(result, i, stepped[i * 2 + 1] ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.Linear);
            }
            return result;
        }

        static string Key(EditorCurveBinding binding) => binding.path + "|" + binding.type?.FullName + "|" + binding.propertyName;
    }
}
