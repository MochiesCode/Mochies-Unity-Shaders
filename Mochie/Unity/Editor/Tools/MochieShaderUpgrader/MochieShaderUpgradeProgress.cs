using System;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace Mochie.ShaderUpgrader
{
    static class MochieShaderUpgradeProgress
    {
        internal const string Title = "Mochie Shader Upgrader";

        static bool _running;

        internal static bool IsRunning => _running;

        internal static bool TryBegin()
        {
            if(_running)
            {
                Debug.Log("[MochieShaderUpgrader] An upgrade is already running.");
                return false;
            }

            _running = true;
            return true;
        }

        internal static void End() => _running = false;

        internal static int StartProgress(string description) => Progress.Start(Title, description);

        internal static int StartProgress(string description, Action onCancel)
        {
            int id = Progress.Start(Title, description);
            if(onCancel != null)
                Progress.RegisterCancelCallback(id, () => { onCancel(); return true; });
            return id;
        }

        internal static int StartProgress(string description, CancellationTokenSource cancellation)
        {
            return StartProgress(description, () =>
            {
                try
                {
                    cancellation.Cancel();
                }
                catch(ObjectDisposedException) {}
            });
        }

        internal static void FinishProgress(int id, Progress.Status status)
        {
            if(id < 0)
                return;

            try
            {
                Progress.UnregisterCancelCallback(id);
            }
            catch(Exception) {}

            try
            {
                Progress.Finish(id, status);
            }
            catch(Exception) {}
        }

        internal static void Report(int progressId, float start, float end, float localProgress, string description)
        {
            if(progressId < 0)
                return;
            float progress = Mathf.Lerp(start, end, Mathf.Clamp01(localProgress));
            Progress.Report(progressId, progress, description);
        }
    }
}
