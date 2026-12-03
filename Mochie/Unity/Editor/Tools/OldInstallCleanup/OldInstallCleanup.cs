using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    [InitializeOnLoad]
    static class OldInstallCleanup {

        internal const string OldRoot = "Assets/Mochie";
        internal const string DefaultDestination = "Assets/Mochie (Your Files)";
        const string FilesListPath = "Packages/com.mochie.shaders/Unity/Editor/Tools/OldInstallCleanup/OldInstallFiles.txt";
        const string PatronsListPath = "Packages/com.mochie.shaders/Unity/Editor/Tools/OldInstallCleanup/OldPatronsFiles.txt";
        const string ShadersListPath = "Packages/com.mochie.shaders/Unity/Editor/Tools/OldInstallCleanup/OldShaderFiles.txt";
        const string SnapshotPath = "Library/MochieOldInstall.txt";
        internal const string PatronsRemovedPath = "Library/MochieOldPatronsRemoved.txt";
        const string ProManifestGuid = "384f5f0d0691479da6d85b6251dff96c";
        const string RampsFolder = "Unity/Textures/Ramps/";
        static readonly string[] CodeExtensions = { ".cs", ".shader", ".cginc", ".hlsl", ".asmdef" };
        static readonly string[] PatronMarkerGuids = {
            "533075fc48194e846ad7f3d8cc9286bc", "c68dea6d83ad3114fbd2945643774ac7", "4bd03e585f1830247a19f1af0893e73f",
            "87a52d53f3012e448b23af4d55a79d02", "76eed4008ba5d464199dcfc895daf3b7", "1da8bba388ad86741b84e6899d501ca7",
            "6a57a7088878d9644b88263c513d2b17"
        };

        internal enum Reason { Generated, Changed, StillUsed }

        internal class Plan {
            public readonly List<string> Trash = new List<string>();
            public readonly List<KeyValuePair<string, Reason>> Keep = new List<KeyValuePair<string, Reason>>();
            public readonly List<string> Hidden = new List<string>();
            public int OldPatronsFiles;
            public bool KeepsAnything => Keep.Count > 0 || Hidden.Count > 0;
        }

        static HashSet<string> _shipped, _patronGuids, _oldShaderGuids;
        static bool _waitingForPro;

        static OldInstallCleanup(){
            if (Application.isBatchMode)
                return;
            if (File.Exists(PatronsRemovedPath))
                OldPatronsRemovedWindow.OpenInTurn();
            EditorApplication.update += TrashOldShaders;
            if (!Directory.Exists(OldRoot) || IsDevCheckout(OldRoot))
                return;
            EnsureSnapshot();
            CheckLater();
        }

        // legacyFiles lists these path-only, which saves VCC a search on every update, so an old install that was moved keeps them
        static void TrashOldShaders(){
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            EditorApplication.update -= TrashOldShaders;
            HashSet<string> guids = LoadOldShaderGuids();
            if (guids == null)
                return;
            string[] found = guids.Select(g => AssetDatabase.GUIDToAssetPath(g))
                .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) && File.Exists(p))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToArray();
            if (found.Length == 0)
                return;
            List<string> trashed = found.Where(p => AssetDatabase.MoveAssetToTrash(p)).ToList();
            if (trashed.Count > 0)
                Debug.Log("[Mochie's Shaders] Moved " + trashed.Count + " shader file(s) of an old install to the trash:\n" + string.Join("\n", trashed));
            if (trashed.Count < found.Length)
                Debug.LogWarning("[Mochie's Shaders] Couldn't move these old shader files to the trash. Delete them by hand:\n" + string.Join("\n", found.Except(trashed)));
        }

        [MenuItem("Tools/Mochie/Clean Up Old Mochie Folder", priority = 23)]
        static void CleanUpFromMenu(){
            if (LoadShippedFiles() == null || LoadPatronGuids() == null)
                Debug.LogWarning("[Mochie's Shaders] Can't clean up " + OldRoot + ": the package's lists of old files are missing. Reinstall the package with VCC or ALCOM.");
            else
                Check();
        }

        [MenuItem("Tools/Mochie/Clean Up Old Mochie Folder", true)]
        static bool ValidateCleanUpFromMenu(){
            return AssetDatabase.IsValidFolder(OldRoot) && !IsDevCheckout(OldRoot);
        }

        static void Check(){
            if (EditorApplication.isPlayingOrWillChangePlaymode || IsDevCheckout(OldRoot))
                return;
            if (!AssetDatabase.IsValidFolder(OldRoot)){
                ForgetSnapshot();
                StopWaiting();
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating){
                CheckLater();
                return;
            }
            HashSet<string> shipped = LoadShippedFiles();
            HashSet<string> patronGuids = LoadPatronGuids();
            if (shipped == null || patronGuids == null)
                return;
            if (HasCurrentProFiles(OldRoot)){
                if (!_waitingForPro){
                    _waitingForPro = true;
                    EditorApplication.projectChanged += CheckLater;
                }
                return;
            }
            StopWaiting();
            Plan plan = MakePlan(OldRoot, shipped, LoadSnapshot(), patronGuids);
            Run(OldRoot, plan, DefaultDestination);
            if (plan.OldPatronsFiles > 0){
                File.WriteAllText(PatronsRemovedPath, "");
                OldPatronsRemovedWindow.OpenInTurn();
            }
        }

        static void CheckLater(){
            EditorApplication.update -= CheckNow;
            EditorApplication.update += CheckNow;
        }

        static void CheckNow(){
            EditorApplication.update -= CheckNow;
            Check();
        }

        static void StopWaiting(){
            if (!_waitingForPro)
                return;
            _waitingForPro = false;
            EditorApplication.projectChanged -= CheckLater;
        }

        static bool IsDevCheckout(string root){
            return Directory.Exists(root + "/.git") || File.Exists(root + "/.git") || Directory.Exists(root + "/Package~");
        }

        internal static HashSet<string> LoadShippedFiles(){
            if (_shipped != null)
                return _shipped;
            try {
                string path = Path.GetFullPath(FilesListPath);
                if (!File.Exists(path))
                    return null;
                _shipped = new HashSet<string>(File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")));
            }
            catch (Exception e){
                Debug.LogWarning("[Mochie's Shaders] Couldn't read the list of old files: " + e.Message);
            }
            return _shipped;
        }

        static HashSet<string> LoadPatronGuids(){
            if (_patronGuids != null)
                return _patronGuids;
            try {
                string path = Path.GetFullPath(PatronsListPath);
                if (!File.Exists(path))
                    return null;
                _patronGuids = new HashSet<string>(File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")));
            }
            catch (Exception e){
                Debug.LogWarning("[Mochie's Shaders] Couldn't read the list of old Patrons files: " + e.Message);
            }
            return _patronGuids;
        }

        static HashSet<string> LoadOldShaderGuids(){
            if (_oldShaderGuids != null)
                return _oldShaderGuids;
            try {
                string path = Path.GetFullPath(ShadersListPath);
                if (!File.Exists(path))
                    return null;
                _oldShaderGuids = new HashSet<string>(File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")));
            }
            catch (Exception e){
                Debug.LogWarning("[Mochie's Shaders] Couldn't read the list of old shader files: " + e.Message);
            }
            return _oldShaderGuids;
        }

        internal static bool ProInstalled(){
            string manifest = AssetDatabase.GUIDToAssetPath(ProManifestGuid);
            return !string.IsNullOrEmpty(manifest) && File.Exists(manifest);
        }

        static bool HasCurrentProFiles(string root){
            string manifest = AssetDatabase.GUIDToAssetPath(ProManifestGuid);
            if (string.IsNullOrEmpty(manifest) || !File.Exists(manifest))
                return false;
            foreach (string line in File.ReadAllLines(manifest)){
                // <guid>\t<path inside Assets/Mochie Pro>
                if (line.Length >= 33 && line[32] == '\t' && AssetDatabase.GUIDToAssetPath(line.Substring(0, 32)).StartsWith(root + "/", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        internal static string Hash(string path){
            try {
                byte[] bytes = File.ReadAllBytes(path);
                int length = 0;
                for (int i = 0; i < bytes.Length; i++){
                    if (bytes[i] == '\r' && i + 1 < bytes.Length && bytes[i + 1] == '\n')
                        continue;
                    bytes[length++] = bytes[i];
                }
                if (length == 0)
                    return "";
                using (var sha = SHA256.Create()){
                    byte[] hash = sha.ComputeHash(bytes, 0, length);
                    var sb = new StringBuilder(16);
                    for (int i = 0; i < 8; i++)
                        sb.Append(hash[i].ToString("x2"));
                    return sb.ToString();
                }
            }
            catch (Exception){
                return "";
            }
        }

        static bool IsCode(string path){
            return CodeExtensions.Any(ext => path.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
        }

        static List<string> Files(string root, List<string> hidden){
            var files = new List<string>();
            void Walk(string dir, string prefix){
                foreach (string entry in Directory.GetFileSystemEntries(dir)){
                    string name = Path.GetFileName(entry);
                    if (name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (name.StartsWith(".") || name.EndsWith("~")){
                        hidden?.Add(prefix + name);
                        continue;
                    }
                    if (Directory.Exists(entry))
                        Walk(entry, prefix + name + "/");
                    else
                        files.Add(prefix + name);
                }
            }
            Walk(root, "");
            files.Sort(StringComparer.Ordinal);
            return files;
        }

        internal static void EnsureSnapshot(){
            try {
                if (File.Exists(SnapshotPath) || !Directory.Exists(OldRoot) || IsDevCheckout(OldRoot))
                    return;
                HashSet<string> shipped = LoadShippedFiles();
                if (shipped != null)
                    File.WriteAllLines(SnapshotPath, TakeSnapshot(OldRoot, shipped));
            }
            catch (Exception e){
                Debug.LogWarning("[Mochie's Shaders] Couldn't note the old files in " + OldRoot + ": " + e.Message);
            }
        }

        internal static List<string> TakeSnapshot(string root, HashSet<string> shipped){
            return Files(root, null).Where(rel => shipped.Contains(Hash(root + "/" + rel))).ToList();
        }

        internal static HashSet<string> LoadSnapshot(){
            try {
                if (File.Exists(SnapshotPath))
                    return new HashSet<string>(File.ReadAllLines(SnapshotPath).Where(l => l.Length > 0));
            }
            catch (Exception){ }
            return new HashSet<string>();
        }

        static void ForgetSnapshot(){
            try {
                if (File.Exists(SnapshotPath))
                    File.Delete(SnapshotPath);
            }
            catch (Exception){ }
        }

        internal static Plan MakePlan(string root, HashSet<string> shipped, HashSet<string> untouchedAtFirstSight, HashSet<string> patronGuids){
            var plan = new Plan();
            var untouched = new List<string>();
            foreach (string rel in Files(root, plan.Hidden)){
                string guid = AssetDatabase.AssetPathToGUID(root + "/" + rel);
                if (patronGuids.Contains(guid) || PatronMarkerGuids.Contains(guid)){
                    plan.Trash.Add(rel);
                    if (patronGuids.Contains(guid))
                        plan.OldPatronsFiles++;
                    continue;
                }
                if (untouchedAtFirstSight.Contains(rel) || shipped.Contains(Hash(root + "/" + rel))){
                    if (IsCode(rel))
                        plan.Trash.Add(rel);
                    else
                        untouched.Add(rel);
                }
                else {
                    plan.Keep.Add(new KeyValuePair<string, Reason>(rel, rel.StartsWith(RampsFolder, StringComparison.Ordinal) ? Reason.Generated : Reason.Changed));
                }
            }
            if (untouched.Count == 0)
                return plan;

            HashSet<string> used;
            try {
                EditorUtility.DisplayProgressBar("Mochie's Shaders", "Checking which old files in " + root + " your project still uses...", 0.5f);
                string[] users = AssetDatabase.GetAllAssetPaths()
                    .Where(p => p.StartsWith("Assets/", StringComparison.Ordinal) && !p.StartsWith(root + "/", StringComparison.Ordinal) && !AssetDatabase.IsValidFolder(p))
                    .Concat(plan.Keep.Select(k => root + "/" + k.Key))
                    .ToArray();
                used = new HashSet<string>(AssetDatabase.GetDependencies(users, true));
            }
            finally {
                EditorUtility.ClearProgressBar();
            }
            foreach (string rel in untouched){
                if (used.Contains(root + "/" + rel))
                    plan.Keep.Add(new KeyValuePair<string, Reason>(rel, Reason.StillUsed));
                else
                    plan.Trash.Add(rel);
            }
            return plan;
        }

        internal static string CheckDestination(string root, string destination){
            destination = (destination ?? "").Trim().TrimEnd('/');
            if (!destination.StartsWith("Assets/", StringComparison.Ordinal))
                return "Pick a folder inside Assets.";
            if (destination == root || destination.StartsWith(root + "/", StringComparison.Ordinal))
                return "Pick a folder outside " + root + ".";
            if (File.Exists(destination))
                return "That's a file.";
            return null;
        }

        internal static bool Run(string root, Plan plan, string destination){
            destination = destination?.Trim().TrimEnd('/');
            if (plan.KeepsAnything && CheckDestination(root, destination) != null)
                return false;
            var failed = new List<string>();
            foreach (var keep in plan.Keep){
                string from = root + "/" + keep.Key;
                string to = destination + "/" + keep.Key;
                CreateFolders(Parent(to));
                if (File.Exists(to) || Directory.Exists(to))
                    to = AssetDatabase.GenerateUniqueAssetPath(to);
                string error = AssetDatabase.MoveAsset(from, to);
                if (!string.IsNullOrEmpty(error)){
                    failed.Add(from);
                    Debug.LogWarning("[Mochie's Shaders] Couldn't move " + from + " to " + to + ": " + error);
                }
            }
            foreach (string rel in plan.Hidden){
                string from = root + "/" + rel;
                string to = destination + "/" + rel;
                try {
                    CreateFolders(Parent(to));
                    for (int i = 1; File.Exists(to) || Directory.Exists(to); i++)
                        to = destination + "/" + rel + " " + i;
                    if (Directory.Exists(from))
                        Directory.Move(from, to);
                    else
                        File.Move(from, to);
                }
                catch (Exception e){
                    failed.Add(from);
                    Debug.LogWarning("[Mochie's Shaders] Couldn't move " + from + " to " + to + ": " + e.Message);
                }
            }

            bool done = false;
            if (failed.Count == 0){
                done = AssetDatabase.MoveAssetToTrash(root);
                if (!done)
                    Debug.LogWarning("[Mochie's Shaders] Couldn't move " + root + " to the trash. Everything in it is old files nothing uses, so it can be deleted.");
            }
            else {
                foreach (string rel in plan.Trash)
                    AssetDatabase.MoveAssetToTrash(root + "/" + rel);
                Debug.LogWarning("[Mochie's Shaders] " + root + " stays, with the " + failed.Count + " file(s) that couldn't move.");
            }
            if (root == OldRoot && !AssetDatabase.IsValidFolder(root))
                ForgetSnapshot();

            int kept = plan.Keep.Count + plan.Hidden.Count - failed.Count;
            Debug.Log("[Mochie's Shaders] Cleaned up the old " + root + " folder: " + plan.Trash.Count + " old file(s) went to the trash"
                + (plan.OldPatronsFiles > 0 ? ", " + plan.OldPatronsFiles + " of them from an old Patrons package" : "")
                + (kept > 0 ? ", and " + kept + " of yours moved to " + destination : "") + ".");
            return done;
        }

        static string Parent(string path){
            int slash = path.LastIndexOf('/');
            return slash > 0 ? path.Substring(0, slash) : "";
        }

        static void CreateFolders(string folder){
            if (AssetDatabase.IsValidFolder(folder))
                return;
            string parent = Parent(folder);
            CreateFolders(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(parent.Length + 1));
        }
    }

    class OldPatronsRemovedWindow : EditorWindow {

        internal static void OpenInTurn(){
            MessageWindows.Request(MessageWindows.OldPatronsRemoved, () => {
                if (!File.Exists(OldInstallCleanup.PatronsRemovedPath) || HasOpenInstances<OldPatronsRemovedWindow>())
                    return;
                if (OldInstallCleanup.ProInstalled()){
                    try {
                        File.Delete(OldInstallCleanup.PatronsRemovedPath);
                    }
                    catch (Exception){ }
                    return;
                }
                var window = GetWindow<OldPatronsRemovedWindow>(true, MGUI.MessageWindowTitle);
                MGUI.ShowMessageWindow(window, MGUI.MessageWindowSize, MGUI.MessageWindowSize);
            });
        }

        void OnGUI(){
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("This project had an old Patrons package of Mochie's Shaders, which doesn't work with this version, so it has "
                + "been deleted with the old " + OldInstallCleanup.OldRoot + " folder. To keep using its content, add the Mochie Pro package to this "
                + "project in VCC or ALCOM. It downloads the latest Mochie Pro after you log in with Patreon. You can also import it by hand "
                + "from the patrons Discord.", EditorStyles.wordWrappedLabel);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("OK"))
                Close();
            EditorGUILayout.Space();
        }

        void OnDestroy(){
            try {
                File.Delete(OldInstallCleanup.PatronsRemovedPath);
            }
            catch (Exception){ }
        }
    }
}
