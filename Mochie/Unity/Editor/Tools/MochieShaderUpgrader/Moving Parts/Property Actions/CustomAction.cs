using System;
using System.Collections.Generic;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Runs any code against the material, for upgrades the other actions can't express
    /// </summary>
    public class CustomAction : UpgradeActionBase, IAnimationUpgradeAction
    {
        readonly Action<MaterialContext> _materialUpgrade;
        readonly Action<AnimationClipContext> _clipUpgrade;
        readonly string[] _animatedProperties;

        public CustomAction(Action<MaterialContext> materialUpgrade)
        {
            _materialUpgrade = materialUpgrade;
            _animatedProperties = Array.Empty<string>();
        }

        public CustomAction(Action<MaterialContext> materialUpgrade, string[] animatedProperties, Action<AnimationClipContext> clipUpgrade)
        {
            _materialUpgrade = materialUpgrade;
            _animatedProperties = animatedProperties ?? Array.Empty<string>();
            _clipUpgrade = clipUpgrade;
        }

        public override void RunAction(MaterialContext materialContext) => _materialUpgrade?.Invoke(materialContext);

        public IEnumerable<string> AnimatedProperties => _clipUpgrade != null ? _animatedProperties : Array.Empty<string>();

        public void UpgradeClip(AnimationClipContext clipContext) => _clipUpgrade?.Invoke(clipContext);
    }
}
