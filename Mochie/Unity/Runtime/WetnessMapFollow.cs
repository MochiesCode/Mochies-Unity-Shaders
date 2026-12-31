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

        [Tooltip("The water's wetness map material. The editor will fill this in automatically.")]
        public Material map;

        Vector3 center;
        float origin, editorScale;
        Vector4 editorToObject0, editorToObject2;
        bool following;

        void Start(){
#if UNITY_ANDROID || UNITY_IOS
            enabled = false;
#else
            MeshFilter filter = GetComponent<MeshFilter>();
            if (map == null || filter == null || filter.sharedMesh == null){
                enabled = false;
                return;
            }
            center = filter.sharedMesh.bounds.center;
            origin = map.GetFloat("_WetnessMapOrigin");
            editorScale = map.GetFloat("_WaterHeightScale");
            editorToObject0 = map.GetVector("_WaterWorldToObject0");
            editorToObject2 = map.GetVector("_WaterWorldToObject2");
            following = true;
            transform.hasChanged = true;
#endif
        }

        void LateUpdate(){
            if (!following || !transform.hasChanged)
                return;
            transform.hasChanged = false;
            Matrix4x4 toObject = transform.worldToLocalMatrix;
            SetWater(toObject.GetRow(0), toObject.GetRow(2), transform.localToWorldMatrix.GetRow(1).y, transform.TransformPoint(center).y - origin);
        }

        // The editor keeps the material's changes from play mode
        void OnDestroy(){
            if (following)
                SetWater(editorToObject0, editorToObject2, editorScale, 0);
        }

        void SetWater(Vector4 toObject0, Vector4 toObject2, float scale, float offset){
            map.SetVector("_WaterWorldToObject0", toObject0);
            map.SetVector("_WaterWorldToObject2", toObject2);
            map.SetFloat("_WaterHeightScale", scale);
            map.SetFloat("_WaterHeightOffset", offset);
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
