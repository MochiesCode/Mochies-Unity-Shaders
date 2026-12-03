using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;

namespace Mochie {
    class ShaderVariantStripper : IPreprocessShaders {
        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data){
            if (!shader.name.StartsWith("Mochie/") && !shader.name.StartsWith("Hidden/Mochie/")) return;

            LocalKeyword[] keywords = ShaderUtil.GetPassKeywords(shader, snippet.pass, snippet.shaderType);
            LocalKeyword[] editorOnly = Array.FindAll(keywords, k => k.name == LightVolumesEditorVariants.Off || k.name == LightVolumesEditorVariants.VolumesOnly);
            if (editorOnly.Length > 0){
                for (int i = data.Count-1; i >= 0; i--){
                    ShaderKeywordSet editorSet = data[i].shaderKeywordSet;
                    if (Array.Exists(editorOnly, k => editorSet.IsEnabled(k)))
                        data.RemoveAt(i);
                }
            }
            int probeSH = Array.FindIndex(keywords, k => k.name == "LIGHTPROBE_SH");
            bool lightmaps = Array.Exists(keywords, k => k.name == "LIGHTMAP_ON" || k.name == "DYNAMICLIGHTMAP_ON");
            bool stripNoProbeSH = snippet.passType == PassType.ForwardBase && probeSH >= 0 && !lightmaps;
            if (!stripNoProbeSH && !Array.Exists(keywords, k => k.isDynamic)) return;

            string[] keys = new string[data.Count];
            bool[] copies = new bool[data.Count];
            HashSet<string> originals = new HashSet<string>();
            char[] key = new char[keywords.Length];
            for (int i = 0; i < data.Count; i++){
                ShaderKeywordSet set = data[i].shaderKeywordSet;
                for (int k = 0; k < keywords.Length; k++){
                    bool enabled = set.IsEnabled(keywords[k]);
                    if (keywords[k].isDynamic){
                        copies[i] |= enabled;
                        key[k] = '0';
                    }
                    else if (stripNoProbeSH && k == probeSH){
                        copies[i] |= !enabled;
                        key[k] = '0';
                    }
                    else key[k] = enabled ? '1' : '0';
                }
                keys[i] = data[i].shaderCompilerPlatform + " " + data[i].graphicsTier + " " + new string(key);
                if (!copies[i])
                    originals.Add(keys[i]);
            }

            int kept = 0;
            for (int i = 0; i < data.Count; i++){
                if (!copies[i] || !originals.Contains(keys[i]))
                    data[kept++] = data[i];
            }
            for (int i = data.Count-1; i >= kept; i--)
                data.RemoveAt(i);
        }
    }
}
