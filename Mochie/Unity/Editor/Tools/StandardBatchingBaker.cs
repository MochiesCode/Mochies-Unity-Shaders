using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Mochie {

    public class StandardBatchingBaker : IProcessSceneWithReport {

        // After the texture stripper (-100)
        public int callbackOrder => 0;

        const string shaderName = "Mochie/Standard";
        const string toggleProperty = "_VertexManipulationToggle";
        const int bakedChannel = 7;

        // Unity batches up to 900 vertex attributes, and these shaders use 10 a vertex. The rest is some room
        const int dynamicBatchingMaxVertices = 112;

        public void OnProcessScene(Scene scene, BuildReport report){
            try {
                BakeScene(scene);
            }
            catch (Exception ex){
                Debug.LogError($"[Mochie Standard] Couldn't bake vertex manipulation data for batching in scene '{scene.name}': {ex}");
            }
        }

        static void BakeScene(Scene scene){
            bool staticBatching = IsStaticBatchingEnabled();
            var meshVertices = new Dictionary<Mesh, Vector3[]>();
            var bakedData = new List<Vector4>();

            foreach (GameObject root in scene.GetRootGameObjects()){
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    Mesh mesh = filter != null ? filter.sharedMesh : null;
                    if (mesh == null || !CanBeBatched(renderer, mesh, staticBatching)){
                        continue;
                    }
                    Mesh baked = UnityEngine.Object.Instantiate(mesh);
                    baked.name = mesh.name;
                    SetReadable(baked, true);

                    Matrix4x4 localToWorld = renderer.localToWorldMatrix;
                    if (mesh.HasVertexAttribute(VertexAttribute.TexCoord7)){
                        baked.GetUVs(bakedChannel, bakedData);
                        if (bakedData.Count != baked.vertexCount || bakedData.Count == 0 || bakedData[0].w < 29.5f){
                            Debug.LogWarning($"[Mochie Standard] '{renderer.name}' uses vertex manipulation but its mesh '{mesh.name}' already has data in UV7, so wind and rotation may look different when it's batched.", renderer);
                            UnityEngine.Object.DestroyImmediate(baked);
                            continue;
                        }
                        for (int i = 0; i < bakedData.Count; i++){
                            Vector3 offset = localToWorld.MultiplyVector(bakedData[i]);
                            bakedData[i] = new Vector4(offset.x, offset.y, offset.z, bakedData[i].w - 28);
                        }
                    }
                    else {
                        if (!meshVertices.TryGetValue(mesh, out Vector3[] vertices)){
                            vertices = baked.vertices;
                            meshVertices[mesh] = vertices;
                        }
                        if (vertices.Length != baked.vertexCount){
                            Debug.LogWarning($"[Mochie Standard] Couldn't read the mesh '{mesh.name}' on '{renderer.name}', so wind and rotation may look different when it's batched. Enabling Read/Write in its import settings fixes this.", renderer);
                            UnityEngine.Object.DestroyImmediate(baked);
                            continue;
                        }

                        Vector3 pivot = localToWorld.GetColumn(3);
                        bakedData.Clear();
                        foreach (Vector3 vertex in vertices){
                            Vector3 offset = pivot - localToWorld.MultiplyPoint3x4(vertex);
                            bakedData.Add(new Vector4(offset.x, offset.y, offset.z, GetSideCode(vertex)));
                        }
                    }

                    baked.SetUVs(bakedChannel, bakedData);
                    SetReadable(baked, mesh.isReadable);
                    filter.sharedMesh = baked;
                }
            }
        }

        static bool CanBeBatched(MeshRenderer renderer, Mesh mesh, bool staticBatching){
            bool usesVertexManipulation = false;
            bool hasUninstancedMaterial = false;
            foreach (Material mat in renderer.sharedMaterials){
                if (mat != null && mat.shader != null && mat.shader.name == shaderName && mat.HasProperty(toggleProperty) && mat.GetInt(toggleProperty) == 1){
                    usesVertexManipulation = true;
                    hasUninstancedMaterial |= !mat.enableInstancing;
                }
            }
            if (!usesVertexManipulation){
                return false;
            }

            if (staticBatching && GameObjectUtility.AreStaticEditorFlagsSet(renderer.gameObject, StaticEditorFlags.BatchingStatic)){
                return true;
            }
            return hasUninstancedMaterial && mesh.vertexCount <= dynamicBatchingMaxVertices;
        }

        static float GetSideCode(Vector3 vertex){
            return 2 + (Side(vertex.x) + 1) + (Side(vertex.y) + 1) * 3 + (Side(vertex.z) + 1) * 9;
        }

        static int Side(float value) => value > 0 ? 1 : value < 0 ? -1 : 0;

        static void SetReadable(Mesh mesh, bool readable){
            if (mesh.isReadable == readable){
                return;
            }
            var serializedMesh = new SerializedObject(mesh);
            serializedMesh.FindProperty("m_IsReadable").boolValue = readable;
            serializedMesh.ApplyModifiedPropertiesWithoutUndo();
        }

        static bool IsStaticBatchingEnabled(){
            MethodInfo getBatching = typeof(PlayerSettings).GetMethod("GetBatchingForPlatform", BindingFlags.NonPublic | BindingFlags.Static);
            if (getBatching == null){
                return true;
            }
            var args = new object[]{ EditorUserBuildSettings.activeBuildTarget, 0, 0 };
            getBatching.Invoke(null, args);
            return (int)args[1] != 0;
        }
    }
}
