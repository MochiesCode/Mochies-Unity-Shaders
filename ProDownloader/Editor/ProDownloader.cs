using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Mochie {

    [InitializeOnLoad]
    static class ProDownloader {

        internal enum State { Idle, Starting, WaitingForLogin, Downloading, Importing, Installed, Denied, Failed }

        internal const string PatreonUrl = "https://www.patreon.com/mochieshaders";
        internal const string DismissedKey = "Mochie.ProDownloader.Dismissed";
        const string DefaultApiUrl = "https://pro.mochie.ca";
        // Points a test project at a local server
        const string ApiUrlPref = "Mochie.ProDownloader.ApiUrl";
        const string ImportingKey = "Mochie.ProDownloader.Importing";
        const string DownloadKey = "Mochie.ProDownloader.Download";
        // Set by Mochie Pro's version check when it adds this package to download the matching Mochie Pro
        const string StartKey = "Mochie.ProDownloader.Start";
        const string FreePackage = "Packages/com.mochie.shaders";
        const string ProAssembly = "Mochie.Patrons.Editor";
        const string ProVersionType = "Mochie.PatronsCheck, Mochie.Patrons.Bootstrap";
        const string TooMany = "Too many tries from your network. Wait a minute and try again.";
        // Mochie Pro packages are signed with this key (signing.sh), RSA modulus with exponent 65537
        const string PublicKey = "lSSg9jwgfK/C+Lx8FhDTvmE2D3noo9mqqnxU+sd5T76OraPlW1VN96xvbEDD5AfST0GvcDz7aVZryCpSlQVP6tJoNIDnqBYavYF5Qbh8ojPczc0cNwHlhOB8B6Jb06eLuCYI8teNe+nnwbLkwOzdQHken7JVKqIzMe4X46utKeDePOuMoWxhKX7ksx8ctIBITQ6qdx9TSk8axZLJAz7Yua0ZgwJTPDomy+ecmjCrbyO9WYI5ZGFINr049UawCFT25UnMOgCdjCo6fcoLqx8N+3fa7CE7n726KhLhvlSCPVfjDgxdmB9+h50O97WuikDuqaOPXiATBu0xfDa7ePuUhak0Yc3InVZ2L1okad77jgHEF9e6MtfGZWUVjvMfoNDhi6f3aY5IYwCOCUdjRGjiUtIG4/P/F7Ik4l3UNZOoA4WCLZ9IRaKPbmNQ71Et6ya5gPac4GV7LPCOwxjXmdNltsBngCwVDwTl9YxCdmVamo955ItVXn/RAbb0QzmVMvmH";
        const int MessageOrder = 0;

        internal static State state;
        internal static string message = "";
        internal static string code = "";
        internal static string loginUrl = "";
        internal static float progress;
        internal static long size;

        static string session, signature;
        static double nextPoll, expires;
        static float interval = 2;
        static UnityWebRequest request;
        static Action<UnityWebRequest> onDone;
        static bool importNext;
        static string proAssemblyPath;

        [Serializable] class SessionRequest { public string version; }
        [Serializable] class SessionResponse { public string session, code, url, error; public float interval, expires; }
        [Serializable] class PollRequest { public string session; }
        [Serializable] class PollResponse { public string status, reason, url, signature; public long size; }

        static ProDownloader(){
            EditorApplication.projectChanged += () => proAssemblyPath = null;
            EditorApplication.update += CheckOnce;
            Events.registeredPackages += OnPackagesRegistered;
        }

        static void CheckOnce(){
            EditorApplication.update -= CheckOnce;
            Check();
        }

        static void OnPackagesRegistered(PackageRegistrationEventArgs args){
            if (args.added.Concat(args.changedTo).Any(p => p.assetPath == FreePackage)){
                EditorApplication.update -= CheckOnce;
                EditorApplication.update += CheckOnce;
            }
        }

        [MenuItem("Tools/Mochie/Mochie Pro", priority = 40)]
        static void OpenWindow(){
            ProDownloaderWindow.Open();
        }

        // Test servers are localhost only
        internal static string ApiUrl {
            get {
                string url = EditorPrefs.GetString(ApiUrlPref, DefaultApiUrl).TrimEnd('/');
                return Uri.TryCreate(url, UriKind.Absolute, out Uri uri) && uri.IsLoopback ? url : DefaultApiUrl;
            }
        }

        internal static string Host {
            get {
                try { return new Uri(ApiUrl).Host; }
                catch { return ApiUrl; }
            }
        }

        internal static string Version {
            get {
                PackageInfo p = PackageInfo.FindForAssetPath(FreePackage);
                return p != null ? p.version : "";
            }
        }

        internal static bool Busy => state == State.Starting || state == State.WaitingForLogin || state == State.Downloading || state == State.Importing;

        // The dev project is Mochie Pro's git repo, never import over it
        internal static bool IsDevProject => Directory.Exists("Assets/Mochie Pro/.git");

        internal static bool ProInProject => ProAssemblyPath() != "";

        internal static bool Installed => ProInProject && InstalledVersion() == Version;

        static string ProAssemblyPath(){
            if (proAssemblyPath == null){
                proAssemblyPath = "";
                foreach (string guid in AssetDatabase.FindAssets(ProAssembly + " t:AssemblyDefinitionAsset")){
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == ProAssembly){
                        proAssemblyPath = path;
                        break;
                    }
                }
            }
            return proAssemblyPath;
        }

        internal static string InstalledVersion(){
            if (!ProInProject)
                return null;
            FieldInfo field = Type.GetType(ProVersionType)?.GetField("ProVersion", BindingFlags.NonPublic | BindingFlags.Static);
            return field?.GetRawConstantValue() as string;
        }

        internal static bool ProWorks => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == ProAssembly);

        // Imported by hand before the free package was updated, so the free package needs the update
        internal static bool ProIsNewer => System.Version.TryParse(InstalledVersion() ?? "", out System.Version pro) && System.Version.TryParse(Version, out System.Version free) && pro > free;

        internal static string Megabytes(long bytes){
            return (bytes / 1048576f).ToString("0.0") + " MB";
        }

        static void Check(){
            if (Application.isBatchMode || Busy)
                return;
            string importing = SessionState.GetString(ImportingKey, "");
            if (importing != ""){
                FinishImport(importing);
                return;
            }
            if (SessionState.GetBool(StartKey, false)){
                SessionState.EraseBool(StartKey);
                OpenInTurn(() => {
                    ProDownloaderWindow.Open();
                    Start();
                });
                return;
            }
            if (IsDevProject || SessionState.GetString(DismissedKey, "") == Version || Installed || ProIsNewer)
                return;
            if (!Directory.Exists(FreePackage))
                return;
            OpenInTurn(() => {
                if (SessionState.GetString(DismissedKey, "") != Version && !Installed)
                    ProDownloaderWindow.Open();
            });
        }

        static void OpenInTurn(Action open){
            var request = Type.GetType("Mochie.MessageWindows, Mochie.Editor")?.GetMethod("Request");
            if (request != null)
                request.Invoke(null, new object[] { MessageOrder, open });
            else
                open();
        }

        internal static void Start(){
            if (Busy)
                return;
            Cancel();
            if (Version == ""){
                Fail("Mochie Pro needs the free Mochie's Unity Shaders package, which isn't in this project. Add it with VCC or ALCOM.");
                return;
            }
            state = State.Starting;
            Send(Post("/api/session", JsonUtility.ToJson(new SessionRequest { version = Version })), OnSession);
        }

        internal static void Cancel(){
            if (state == State.Importing)
                return;
            if (request != null){
                request.Abort();
                request.Dispose();
                request = null;
                onDone = null;
            }
            importNext = false;
            DeleteDownload();
            session = null;
            message = "";
            state = State.Idle;
            EditorApplication.update -= Update;
        }

        static void OnSession(UnityWebRequest r){
            if (r.result == UnityWebRequest.Result.ConnectionError){
                Fail("Couldn't reach " + Host + ". Check your internet connection and try again.\n(" + r.error + ")");
                return;
            }
            SessionResponse s = Parse<SessionResponse>(r);
            if (r.responseCode != 200 || s == null || string.IsNullOrEmpty(s.session)){
                string error = s != null ? s.error : null;
                if (error == "missing")
                    Fail("Mochie Pro " + Version + " isn't available to download yet. Try again in a few minutes.");
                else if (error == "busy")
                    Fail(TooMany);
                else if (error == "config")
                    Fail("Mochie Pro downloads aren't available right now. Try again later.");
                else
                    Fail("Couldn't start the download (error " + r.responseCode + "). Try again in a few minutes.");
                return;
            }
            session = s.session;
            code = s.code;
            loginUrl = s.url;
            interval = Mathf.Max(1, s.interval);
            expires = EditorApplication.timeSinceStartup + s.expires;
            nextPoll = EditorApplication.timeSinceStartup + interval;
            state = State.WaitingForLogin;
            Application.OpenURL(loginUrl);
        }

        static void OnPoll(UnityWebRequest r){
            nextPoll = EditorApplication.timeSinceStartup + interval;
            PollResponse p = r.result == UnityWebRequest.Result.Success ? Parse<PollResponse>(r) : null;
            if (p == null || p.status == "pending")
                return;
            if (p.status == "approved")
                StartDownload(p);
            else if (p.status == "denied")
                Deny(p.reason);
            else if (p.status == "expired")
                Fail("The login took too long. Click Try Again to start over.");
            else if (p.status == "used")
                Fail("This login was already used for a download. Click Try Again to start over.");
            else
                Fail("Mochie Pro " + Version + " isn't available to download right now. Try again in a few minutes.");
        }

        static void Deny(string reason){
            state = State.Denied;
            if (reason == "tier")
                message = "Your Patreon tier doesn't include Mochie Pro. You can change your tier on Patreon.";
            else if (reason == "beta")
                message = "Your Patreon tier doesn't include Mochie Pro betas. They come with the Pro + Beta tier and up, and you can change your tier on Patreon.";
            else if (reason == "declined")
                message = "Your last Patreon payment didn't go through. Mochie Pro unlocks again once Patreon charges your membership.";
            else
                message = "That Patreon account doesn't have an active membership. Mochie Pro is for patrons only.";
            message += "\n\nLogged in with the wrong account? Log out of Patreon in your browser and try again.";
        }

        static void StartDownload(PollResponse p){
            state = State.Downloading;
            progress = 0;
            size = p.size;
            signature = p.signature;
            string path = Path.GetFullPath(FileUtil.GetUniqueTempPathInProject() + ".unitypackage");
            SessionState.SetString(DownloadKey, path);
            UnityWebRequest download = new UnityWebRequest(p.url, "GET", new DownloadHandlerFile(path) { removeFileOnAbort = true }, null);
            download.SetRequestHeader("X-Mochie-Session", session);
            Send(download, OnDownloaded);
        }

        static void OnDownloaded(UnityWebRequest r){
            if (r.result != UnityWebRequest.Result.Success){
                DeleteDownload();
                if (r.responseCode == 403)
                    Fail("The download link expired or was already used. Click Try Again to start over.");
                else if (r.responseCode == 429)
                    Fail(TooMany);
                else
                    Fail("The download failed (" + r.error + "). Click Try Again to start over.");
                return;
            }
            importNext = true;
        }

        static void Import(){
            string path = SessionState.GetString(DownloadKey, "");
            if (!File.Exists(path) || new FileInfo(path).Length != size){
                DeleteDownload();
                Fail("The download didn't finish. Click Try Again to start over.");
                return;
            }
            if (!SignatureMatches(path, Version, signature)){
                DeleteDownload();
                Fail("The download didn't pass Mochie Pro's signature check, so it wasn't imported. Click Try Again to start over.");
                return;
            }
            if (IsDevProject){
                DeleteDownload();
                state = State.Installed;
                message = "Downloaded Mochie Pro " + Version + " (" + Megabytes(size) + ", signature OK). This is the dev project, so nothing was imported.";
                return;
            }
            state = State.Importing;
            SessionState.SetString(ImportingKey, Version);
            AssetDatabase.importPackageCompleted -= OnImportCompleted;
            AssetDatabase.importPackageCompleted += OnImportCompleted;
            AssetDatabase.importPackageFailed -= OnImportFailed;
            AssetDatabase.importPackageFailed += OnImportFailed;
            AssetDatabase.ImportPackage(path, false);
        }

        // Signed text: "Mochie Pro <version> <sha256 of the package>" (signing.sh)
        internal static bool SignatureMatches(string path, string version, string signature, string publicKey = PublicKey){
            if (string.IsNullOrEmpty(signature))
                return false;
            try {
                string hash;
                using (SHA256 sha = SHA256.Create())
                using (FileStream file = File.OpenRead(path))
                    hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
                byte[] signed = Encoding.UTF8.GetBytes("Mochie Pro " + version + " " + hash);
                using (RSA rsa = RSA.Create()){
                    rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(publicKey), Exponent = new byte[] { 1, 0, 1 } });
                    return rsa.VerifyData(signed, Convert.FromBase64String(signature), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                }
            }
            catch (Exception){
                return false;
            }
        }

        static void OnImportCompleted(string packageName){
            AssetDatabase.importPackageCompleted -= OnImportCompleted;
            AssetDatabase.importPackageFailed -= OnImportFailed;
            string version = SessionState.GetString(ImportingKey, "");
            if (version != "")
                FinishImport(version);
        }

        static void OnImportFailed(string packageName, string error){
            AssetDatabase.importPackageCompleted -= OnImportCompleted;
            AssetDatabase.importPackageFailed -= OnImportFailed;
            SessionState.EraseString(ImportingKey);
            DeleteDownload();
            Fail("Unity couldn't import Mochie Pro (" + error + "). Click Try Again to start over.");
        }

        static void FinishImport(string version){
            SessionState.EraseString(ImportingKey);
            DeleteDownload();
            proAssemblyPath = null;
            if (!ProInProject){
                Fail("Mochie Pro didn't finish importing. Click Try Again to start over.");
                if (!EditorWindow.HasOpenInstances<ProDownloaderWindow>())
                    OpenInTurn(ProDownloaderWindow.Open);
                return;
            }
            state = State.Installed;
            message = "Mochie Pro " + version + " is installed.";
            Debug.Log(message);
        }

        static void Fail(string text){
            state = State.Failed;
            message = text;
            session = null;
        }

        static void DeleteDownload(){
            string path = SessionState.GetString(DownloadKey, "");
            SessionState.EraseString(DownloadKey);
            if (path != "" && File.Exists(path))
                File.Delete(path);
        }

        static UnityWebRequest Post(string path, string json){
            UnityWebRequest r = new UnityWebRequest(ApiUrl + path, "POST", new DownloadHandlerBuffer(), new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)));
            r.SetRequestHeader("Content-Type", "application/json");
            r.timeout = 30;
            return r;
        }

        static T Parse<T>(UnityWebRequest r) where T : class {
            try { return JsonUtility.FromJson<T>(r.downloadHandler.text); }
            catch { return null; }
        }

        static void Send(UnityWebRequest r, Action<UnityWebRequest> done){
            request = r;
            onDone = done;
            r.SendWebRequest();
            EditorApplication.update -= Update;
            EditorApplication.update += Update;
        }

        static void Update(){
            if (request != null){
                if (state == State.Downloading)
                    progress = request.downloadProgress;
                if (!request.isDone)
                    return;
                UnityWebRequest r = request;
                Action<UnityWebRequest> done = onDone;
                request = null;
                onDone = null;
                try {
                    done(r);
                }
                finally {
                    r.Dispose();
                }
                return;
            }
            if (importNext){
                importNext = false;
                Import();
            }
            else if (state == State.WaitingForLogin){
                if (EditorApplication.timeSinceStartup > expires)
                    Fail("The login took too long. Click Try Again to start over.");
                else if (EditorApplication.timeSinceStartup >= nextPoll)
                    Send(Post("/api/poll", JsonUtility.ToJson(new PollRequest { session = session })), OnPoll);
            }
            else
                EditorApplication.update -= Update;
        }
    }
}
