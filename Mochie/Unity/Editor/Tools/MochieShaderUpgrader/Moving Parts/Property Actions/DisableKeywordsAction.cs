namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Removes keywords a shader no longer uses from a material
    /// </summary>
    public class DisableKeywordsAction : UpgradeActionBase
    {
        string[] Keywords { get; }

        public DisableKeywordsAction(params string[] keywords)
        {
            Keywords = keywords;
        }

        public override void RunAction(MaterialContext materialContext)
        {
            foreach(string keyword in Keywords)
                materialContext.Material.DisableKeyword(keyword);
        }
    }
}
