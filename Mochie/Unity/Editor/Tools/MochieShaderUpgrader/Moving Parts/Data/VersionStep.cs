using System.Collections.Generic;
using System.Linq;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// One migration in a <see cref="VersionedShaderUpgradeInfo"/>
    /// </summary>
    public class VersionStep
    {
        public string Version { get; private set; }
        public int ToVersion { get; private set; }
        public MochieMaterialUpgradeBase Upgrade { get; private set; }

        public VersionStep(string version, MochieMaterialUpgradeBase upgrade)
        {
            Version = version;
            ToVersion = MaterialVersionStamp.Encode(version);
            Upgrade = upgrade;
        }

        /// <summary>
        /// Step with its actions listed inline
        /// </summary>
        public VersionStep(string version, params UpgradeActionBase[] actions) : this(version, new InlineUpgrade(version, actions)) {}

        class InlineUpgrade : MochieMaterialUpgradeBase
        {
            readonly string _version;
            readonly UpgradeActionBase[] _actions;

            public InlineUpgrade(string version, UpgradeActionBase[] actions)
            {
                _version = version;
                _actions = actions ?? new UpgradeActionBase[0];
            }

            public override string Name => $"VersionStep {_version}";

            public override List<UpgradeActionBase> AddUpgradeActions() => _actions.ToList();
        }
    }
}
