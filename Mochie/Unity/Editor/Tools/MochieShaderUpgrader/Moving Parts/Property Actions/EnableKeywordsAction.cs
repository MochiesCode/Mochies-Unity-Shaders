namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Enables keywords on a material
    /// </summary>
    public class EnableKeywordsAction : UpgradeActionBase
    {
        string[] Keywords { get; }

        public EnableKeywordsAction(params string[] keywords)
        {
            Keywords = keywords;
        }

        public override void RunAction(MaterialContext materialContext)
        {
            foreach(string keyword in Keywords)
                materialContext.Material.EnableKeyword(keyword);
        }
    }
}
