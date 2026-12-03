using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Mochie {

    [InitializeOnLoad]
    static class MessageWindows {

        public const int ProDownloader = 0;
        public const int ProCheck = 1;
        public const int OldPatronsRemoved = 2;
        static readonly string[] WindowTypes = {
            "Mochie.ProDownloaderWindow",
            "Mochie.PatronsCheckWindow",
            "Mochie.OldPatronsRemovedWindow"
        };

        const double SettleTime = 1;

        static readonly SortedDictionary<int, Action> pending = new SortedDictionary<int, Action>();
        static bool started;
        static double openAfter, nextLook;

        static MessageWindows(){
            EditorApplication.update += Update;
        }

        public static void Request(int order, Action open){
            if (!Application.isBatchMode)
                pending[order] = open;
        }

        static void Update(){
            double now = EditorApplication.timeSinceStartup;
            if (!started || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode){
                started = true;
                openAfter = now + SettleTime;
                return;
            }
            if (pending.Count == 0 || now < openAfter || now < nextLook)
                return;
            nextLook = now + 0.25;
            if (AnyOpen())
                return;
            KeyValuePair<int, Action> next = pending.First();
            pending.Remove(next.Key);
            try {
                next.Value();
            }
            catch (Exception e){
                Debug.LogException(e);
            }
        }

        static bool AnyOpen(){
            foreach (EditorWindow window in Resources.FindObjectsOfTypeAll<EditorWindow>()){
                if (Array.IndexOf(WindowTypes, window.GetType().FullName) >= 0)
                    return true;
            }
            return false;
        }
    }
}
