using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    // Materials use their Mobile shader while the build target is Android or iOS, and go back to their own shader for PC.
    // A Mobile shader picked by hand has no PC shader to go back to, so it stays
    public static class MobileShaderSwap {

        const string PCShaderTag = "MochiePCShader";

        public static bool Swap(Material mat, bool mobile, string mobileShader){
            if (mat.parent != null)
                return false;
            bool isMobile = mat.shader.name == mobileShader;
            string pcShader = mat.GetTag(PCShaderTag, false, "");
            Shader shader;
            if (mobile && !isMobile){
                shader = Shader.Find(mobileShader);
                if (shader == null)
                    return false;
                mat.SetOverrideTag(PCShaderTag, mat.shader.name);
            }
            else if (!mobile && isMobile && pcShader != ""){
                shader = Shader.Find(pcShader);
                if (shader == null)
                    return false;
                mat.SetOverrideTag(PCShaderTag, "");
            }
            else return false;
            SetShader(mat, shader);
            return true;
        }

        public static Shader GetPCShader(Material mat){
            string pcShader = mat.GetTag(PCShaderTag, false, "");
            return pcShader != "" ? Shader.Find(pcShader) : null;
        }

        // Changing the shader fills empty texture slots with its default textures, so every slot goes back as it was
        public static void SetShader(Material mat, Shader shader){
            var textures = new SerializedObject(mat).FindProperty("m_SavedProperties.m_TexEnvs");
            var saved = new Dictionary<string, Texture>();
            for (int t = 0; t < textures.arraySize; t++){
                var entry = textures.GetArrayElementAtIndex(t);
                saved[entry.FindPropertyRelative("first").stringValue] = entry.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
            }
            mat.shader = shader;
            foreach (var texture in saved){
                if (mat.HasProperty(texture.Key) && mat.GetTexture(texture.Key) != texture.Value)
                    mat.SetTexture(texture.Key, texture.Value);
            }
        }
    }
}
