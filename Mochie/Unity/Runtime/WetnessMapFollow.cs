using UnityEngine;
#if UDONSHARP
using UdonSharp;
#endif

namespace Mochie {

#if UDONSHARP
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class WetnessMapFollow : UdonSharpBehaviour {
#else
    public class WetnessMapFollow : MonoBehaviour {
#endif

        [Tooltip("The water's wetness map material, inside its Wetness Map asset. Filled in by itself in the editor.")]
        public Material map;

        float surfaceY;
        Vector4 meshU, meshV, flowU, flowV;

        void Start(){
#if UNITY_ANDROID || UNITY_IOS
            enabled = false;
            return;
#else
            if (map == null){
                enabled = false;
                return;
            }
            Vector4 o0 = map.GetVector("_WaterObjectToWorld0");
            Vector4 o2 = map.GetVector("_WaterObjectToWorld2");
            Vector4 w1 = map.GetVector("_WaterWorldToObject1");
            float height = map.GetFloat("_WaterSurfaceHeight");
            surfaceY = w1.y * height + w1.w;
            meshU = ToObject(map.GetVector("_WaterMeshUVMapU"), o0, o2);
            meshV = ToObject(map.GetVector("_WaterMeshUVMapV"), o0, o2);
            flowU = ToObject(map.GetVector("_WaterFlowUVMapU"), o0, o2);
            flowV = ToObject(map.GetVector("_WaterFlowUVMapV"), o0, o2);
            transform.hasChanged = true;
#endif
        }

        void LateUpdate(){
            if (!transform.hasChanged)
                return;
            transform.hasChanged = false;
            Matrix4x4 localToWorld = transform.localToWorldMatrix;
            Matrix4x4 worldToLocal = transform.worldToLocalMatrix;
            Vector4 o1 = localToWorld.GetRow(1);
            Vector4 w0 = worldToLocal.GetRow(0);
            Vector4 w2 = worldToLocal.GetRow(2);
            float height = o1.y * surfaceY + o1.w;
            map.SetFloat("_WaterSurfaceHeight", height);
            map.SetVector("_WaterObjectToWorld0", localToWorld.GetRow(0));
            map.SetVector("_WaterObjectToWorld1", o1);
            map.SetVector("_WaterObjectToWorld2", localToWorld.GetRow(2));
            map.SetVector("_WaterWorldToObject0", w0);
            map.SetVector("_WaterWorldToObject1", worldToLocal.GetRow(1));
            map.SetVector("_WaterWorldToObject2", w2);
            map.SetVector("_WaterMeshUVMapU", ToWorld(meshU, w0, w2, height));
            map.SetVector("_WaterMeshUVMapV", ToWorld(meshV, w0, w2, height));
            map.SetVector("_WaterFlowUVMapU", ToWorld(flowU, w0, w2, height));
            map.SetVector("_WaterFlowUVMapV", ToWorld(flowV, w0, w2, height));
        }

        Vector4 ToObject(Vector4 m, Vector4 o0, Vector4 o2){
            return new Vector4(
                m.x * o0.x + m.y * o2.x,
                m.x * o0.z + m.y * o2.z,
                m.x * (o0.y * surfaceY + o0.w) + m.y * (o2.y * surfaceY + o2.w) + m.z,
                0
            );
        }

        Vector4 ToWorld(Vector4 m, Vector4 w0, Vector4 w2, float height){
            return new Vector4(
                m.x * w0.x + m.y * w2.x,
                m.x * w0.z + m.y * w2.z,
                m.x * (w0.y * height + w0.w) + m.y * (w2.y * height + w2.w) + m.z,
                0
            );
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        void OnValidate(){
            if (map != null || !TryGetComponent(out Renderer renderer))
                return;
            foreach (Material water in renderer.sharedMaterials){
                string guid = water != null ? water.GetTag("MochieWetnessMap", false, "") : "";
                if (guid == "")
                    continue;
                var crt = UnityEditor.AssetDatabase.LoadAssetAtPath<CustomRenderTexture>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (crt != null && crt.material != null){
                    map = crt.material;
                    return;
                }
            }
        }
#endif
    }
}
