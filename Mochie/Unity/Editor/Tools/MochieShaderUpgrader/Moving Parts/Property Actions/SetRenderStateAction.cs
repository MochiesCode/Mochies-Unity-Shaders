namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Sets the material's custom render queue, -1 for the shader's queue
    /// </summary>
    public class SetRenderQueueAction : UpgradeActionBase
    {
        public int RenderQueue { get; private set; }
        public bool OnlyIfCustom { get; private set; }

        public SetRenderQueueAction(int renderQueue, bool onlyIfCustom = false)
        {
            RenderQueue = renderQueue;
            OnlyIfCustom = onlyIfCustom;
        }

        public override void RunAction(MaterialContext materialContext)
        {
            if(OnlyIfCustom && materialContext.CustomRenderQueue == -1)
                return;
            materialContext.Material.renderQueue = RenderQueue;
        }
    }

    /// <summary>
    /// Sets or clears a material override tag
    /// </summary>
    public class SetOverrideTagAction : UpgradeActionBase
    {
        public string Tag { get; private set; }
        public string Value { get; private set; }

        public SetOverrideTagAction(string tag, string value)
        {
            Tag = tag;
            Value = value;
        }

        public override void RunAction(MaterialContext materialContext) => materialContext.Material.SetOverrideTag(Tag, Value ?? "");
    }

    /// <summary>
    /// Enables or disables a shader pass by its LightMode tag
    /// </summary>
    public class SetShaderPassEnabledAction : UpgradeActionBase
    {
        public string PassName { get; private set; }
        public bool Enabled { get; private set; }

        public SetShaderPassEnabledAction(string passName, bool enabled)
        {
            PassName = passName;
            Enabled = enabled;
        }

        public override void RunAction(MaterialContext materialContext) => materialContext.Material.SetShaderPassEnabled(PassName, Enabled);
    }
}
