using System.Collections.Generic;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// An upgrade action that can also update animation clips animating its properties
    /// </summary>
    public interface IAnimationUpgradeAction
    {
        /// <summary>
        /// Material properties this action reads from clips
        /// </summary>
        IEnumerable<string> AnimatedProperties { get; }

        void UpgradeClip(AnimationClipContext clipContext);
    }
}
