using UnityEditor;
using UnityEngine;

namespace Mochie {

    [InitializeOnLoad]
    public static class LightVolumesEditorVariants {

        public const string Off = "MOCHIE_EDITOR_LV_OFF";
        public const string VolumesOnly = "MOCHIE_EDITOR_LV_VOLUMES_ONLY";

        static readonly int enabledID = Shader.PropertyToID("_UdonLightVolumeEnabled");
        static readonly int lightCountID = Shader.PropertyToID("_UdonPointLightVolumeCount");
        static bool paused;
        static int state = -1;

        static LightVolumesEditorVariants(){
            EditorApplication.update += Update;
        }

        public static void Pause(bool pause){
            paused = pause;
            Update();
        }

        static void Update(){
            int newState = 0;
            if (!paused){
                if (Shader.GetGlobalFloat(enabledID) == 0)
                    newState = 1;
                else if (Shader.GetGlobalFloat(lightCountID) == 0)
                    newState = 2;
            }
            if (newState == state)
                return;
            state = newState;
            SetKeyword(Off, state == 1);
            SetKeyword(VolumesOnly, state == 2);
        }

        static void SetKeyword(string keyword, bool enabled){
            if (enabled) Shader.EnableKeyword(keyword);
            else Shader.DisableKeyword(keyword);
        }
    }
}
