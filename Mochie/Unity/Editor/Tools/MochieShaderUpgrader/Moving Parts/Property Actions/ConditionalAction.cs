using System;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Runs its actions only on materials matching a condition
    /// </summary>
    public class ConditionalAction : UpgradeActionBase
    {
        readonly Func<MaterialContext, bool> _condition;
        readonly UpgradeActionBase[] _actions;

        public ConditionalAction(Func<MaterialContext, bool> condition, params UpgradeActionBase[] actions)
        {
            _condition = condition;
            _actions = actions ?? Array.Empty<UpgradeActionBase>();
        }

        public override void RunAction(MaterialContext materialContext)
        {
            if(_condition == null || !_condition(materialContext))
                return;

            foreach(var action in _actions)
                action.RunAction(materialContext);
        }
    }
}
