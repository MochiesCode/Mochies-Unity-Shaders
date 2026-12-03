#if VRC_SDK_VRCSDK3
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using VRC.SDKBase.Editor.BuildPipeline;

namespace Mochie {
    /// <summary>
    /// VRChat avatar build pipeline hook. Strips the avatar copy the SDK builds, with the stripped materials saved as temporary assets.
    /// </summary>
    public class BuildTextureStripperAvatarHook : IVRCSDKPreprocessAvatarCallback, IVRCSDKPostprocessAvatarCallback {
        const string TempFolderParent = "Assets";
        const string TempFolderName = "_MochieTextureStripperTemp";
        const string TempFolder = TempFolderParent + "/" + TempFolderName;

        // After VRCFury (-10000) and Modular Avatar / NDMF (-11000), so the controllers they merge get scanned
        public int callbackOrder => -100;

        static bool createdTempAssets;

        public bool OnPreprocessAvatar(GameObject avatarGameObject) {
            bool stripTextures = BuildTextureStripperSettings.instance.StripOnBuild;
            if (!stripTextures && !BuildTextureStripper.HasDebugModeMaterials(new[] { avatarGameObject }) && !BuildTextureStripper.HasUberProMaterials(new[] { avatarGameObject })) {
                return true;
            }

            DeleteTempAssets();

            try {
                TextureStripperReport report = BuildTextureStripper.ProcessMaterials(new[] { avatarGameObject }, $"avatar '{avatarGameObject.name}'", stripTextures, false);
                if (!EditorApplication.isPlaying) {
                    SaveTempAssets(report.CreatedClones);
                }
                return true;
            }
            catch (Exception ex) {
                Debug.LogError($"[Mochie Texture Stripper] Error while processing avatar '{avatarGameObject.name}', cancelling the build. Disable \"Strip Unused Textures on Build\" in Tools > Mochie > Build Texture Stripper to build without it.\n{ex}");
                return false;
            }
        }

        public void OnPostprocessAvatar() {
            if (createdTempAssets) {
                DeleteTempAssets();
            }
        }

        static void SaveTempAssets(List<Material> clones) {
            if (clones.Count == 0) return;
            createdTempAssets = true;
            if (!AssetDatabase.IsValidFolder(TempFolder)) {
                AssetDatabase.CreateFolder(TempFolderParent, TempFolderName);
            }
            for (int i = 0; i < clones.Count; i++) {
                AssetDatabase.CreateAsset(clones[i], $"{TempFolder}/{i}_{MakeSafeFileName(clones[i].name)}.mat");
            }
        }

        static void DeleteTempAssets() {
            if (AssetDatabase.IsValidFolder(TempFolder)) {
                AssetDatabase.DeleteAsset(TempFolder);
            }
            createdTempAssets = false;
        }

        static string MakeSafeFileName(string name) {
            foreach (char c in Path.GetInvalidFileNameChars()) {
                name = name.Replace(c, '_');
            }
            return name;
        }
    }
}
#endif
