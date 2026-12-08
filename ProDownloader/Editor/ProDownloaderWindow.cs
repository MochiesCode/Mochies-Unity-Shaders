using UnityEditor;
using UnityEngine;

namespace Mochie {

    class ProDownloaderWindow : EditorWindow {

        static readonly Vector2 size = new Vector2(460, 200);
        GUIStyle codeStyle;

        internal static void Open(){
            ProDownloaderWindow window = GetWindow<ProDownloaderWindow>(true, "Mochie Pro");
            window.minSize = size;
            window.maxSize = new Vector2(900, 600);
            Rect main = EditorGUIUtility.GetMainWindowPosition();
            window.position = new Rect(main.center - size / 2, size);
            window.ShowUtility();
        }

        void Update(){
            if (ProDownloader.Busy)
                Repaint();
        }

        void OnDestroy(){
            ProDownloader.Cancel();
            SessionState.SetString(ProDownloader.DismissedKey, ProDownloader.Version);
        }

        void OnGUI(){
            string version = ProDownloader.Version;
            EditorGUILayout.Space();
            switch (ProDownloader.state){
                case ProDownloader.State.Starting:
                    Label("Connecting to " + ProDownloader.Host + "...");
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Cancel"))
                        ProDownloader.Cancel();
                    break;
                case ProDownloader.State.WaitingForLogin:
                    DrawWaiting();
                    break;
                case ProDownloader.State.Downloading:
                    DrawDownloading(version);
                    break;
                case ProDownloader.State.Importing:
                    Label("Importing Mochie Pro " + version + "...");
                    break;
                case ProDownloader.State.Denied:
                case ProDownloader.State.Failed:
                    DrawProblem();
                    break;
                default:
                    if (ProDownloader.state == ProDownloader.State.Installed || ProDownloader.Installed)
                        DrawInstalled(version);
                    else
                        DrawIdle(version);
                    break;
            }
            EditorGUILayout.Space();
        }

        void DrawIdle(string version){
            string installed = ProDownloader.InstalledVersion();
            if (ProDownloader.ProIsNewer){
                Label("This project has Mochie Pro " + installed + ", but Mochie's Unity Shaders " + version + " is installed, and they need to be the same version. Update Mochie's Unity Shaders to " + installed + " in VCC or ALCOM.");
                return;
            }
            string text = "Mochie Pro " + version + " is for patrons only. It downloads into this project after you log in with Patreon.";
            string has = "This project has Mochie Pro" + (installed != null ? " " + installed : "");
            if (ProDownloader.IsDevProject)
                text += "\n\nThis is the Mochie Pro dev project, so it only tests the download and doesn't import anything.";
            else if (ProDownloader.ProInProject && !ProDownloader.ProWorks)
                text += "\n\n" + has + ", which is for a different version of Mochie's Unity Shaders, so it won't work until it's updated to " + version + ".";
            else if (ProDownloader.ProInProject)
                text += "\n\n" + has + ", downloading updates it to " + version + ".";
            Label(text);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Log In with Patreon and Download"))
                ProDownloader.Start();
        }

        void DrawWaiting(){
            Label("Finish logging in with Patreon in your browser. The page there should show this code:");
            if (codeStyle == null)
                codeStyle = new GUIStyle(EditorStyles.boldLabel){ fontSize = 22, alignment = TextAnchor.MiddleCenter, fixedHeight = 40 };
            GUILayout.Label(ProDownloader.code, codeStyle);
            GUILayout.FlexibleSpace();
            using (new EditorGUILayout.HorizontalScope()){
                if (GUILayout.Button("Open the Page Again"))
                    Application.OpenURL(ProDownloader.loginUrl);
                if (GUILayout.Button("Cancel"))
                    ProDownloader.Cancel();
            }
        }

        void DrawDownloading(string version){
            Label("Downloading Mochie Pro " + version + "...");
            long total = ProDownloader.size;
            Rect bar = EditorGUILayout.GetControlRect(false, 20);
            EditorGUI.ProgressBar(bar, ProDownloader.progress, ProDownloader.Megabytes((long)(ProDownloader.progress * total)) + " / " + ProDownloader.Megabytes(total));
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Cancel"))
                ProDownloader.Cancel();
        }

        void DrawProblem(){
            EditorGUILayout.HelpBox(ProDownloader.message, MessageType.Warning);
            GUILayout.FlexibleSpace();
            using (new EditorGUILayout.HorizontalScope()){
                if (ProDownloader.state == ProDownloader.State.Denied && GUILayout.Button("Mochie on Patreon"))
                    Application.OpenURL(ProDownloader.PatreonUrl);
                if (GUILayout.Button("Try Again"))
                    ProDownloader.Start();
            }
        }

        void DrawInstalled(string version){
            Label(ProDownloader.message != "" ? ProDownloader.message : "Mochie Pro " + version + " is installed.");
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close")){
                Close();
                GUIUtility.ExitGUI();
            }
        }

        void Label(string text){
            EditorGUILayout.LabelField(text, EditorStyles.wordWrappedLabel);
        }
    }
}
