using System.Linq;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    /// <summary>
    /// Moves the material to another shader that still exists, put it first in the step
    /// </summary>
    public class ChangeShaderAction : UpgradeActionBase
    {
        public string ShaderName { get; private set; }

        public ChangeShaderAction(string shaderName)
        {
            ShaderName = shaderName;
        }

        public override void RunAction(MaterialContext materialContext)
        {
            var material = materialContext.Material;
            #if UNITY_2022_1_OR_NEWER
            if(material.parent != null)
                return;
            #endif

            var shader = Shader.Find(ShaderName);
            if(shader == null)
            {
                Debug.LogError($"[MochieShaderUpgrader] Couldn't move material <b>{material.name}</b> to shader <b>{ShaderName}</b>: shader not found.", material);
                return;
            }

            if(material.shader == shader)
                return;

            string[] emptyTextures = material.GetTexturePropertyNames().Where(name => material.HasProperty(name) && material.GetTexture(name) == null).ToArray();
            material.shader = shader;
            material.renderQueue = materialContext.CustomRenderQueue;

            // Same Unity bug workaround, read before the first Set
            material.GetFloat(MaterialVersionStamp.PropertyName);

            foreach(string name in emptyTextures)
            {
                if(material.HasProperty(name))
                    material.SetTexture(name, null);
            }
        }
    }
}
