using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.AnimatedValues;

namespace Mochie {
    public class Toggles {

        bool[] toggles; 
        string[] headers;
        AnimBool[] fades;
        float[] layoutFades;
        EditorWindow animWindow;
        List<int> foldouts = new List<int>();
        
        public Toggles(string[] s, int defaultOffset){
            headers = s;
            toggles = new bool[s.Length];
            fades = new AnimBool[s.Length];
            layoutFades = new float[s.Length];

            for (int i = 0; i < s.Length; i++){
                if (i <= defaultOffset)
                    toggles[i] = true;
            }
            
            for (int i = 0; i < s.Length; i++){
                    foldouts.Add(i);
            }
        }

        string docsPage;
        Dictionary<string, string> docsAnchors;

        public Toggles(string[] s, int defaultOffset, string docsPage, Dictionary<string, string> docsAnchors = null) : this(s, defaultOffset){
            this.docsPage = docsPage;
            this.docsAnchors = docsAnchors;
        }

        public string GetDocsURL(string header){
            if (string.IsNullOrEmpty(docsPage))
                return null;
            if (docsAnchors == null || !docsAnchors.TryGetValue(header, out string anchor)){
                anchor = "";
                foreach (char c in header.Trim().ToLowerInvariant()){
                    if (char.IsLetterOrDigit(c) || c == '-')
                        anchor += c;
                    else if (c == ' ')
                        anchor += '-';
                }
            }
            return MGUI.DocsURL(docsPage, anchor);
        }

        public bool GetState(int index){ 
            return toggles[index]; 
        }

        public int IndexOf(string header){
            for (int i = 0; i < headers.Length; i++){
                if (string.Equals(headers[i], header, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        public bool GetState(string index){
            int i = IndexOf(index);
            return i >= 0 && toggles[i];
        }

        public float GetFade(int index){
            AnimBool fade = fades[index];
            if (fade == null){
                fade = new AnimBool(toggles[index]);
                fade.speed = Foldouts.animSpeed;
                fade.valueChanged.AddListener(RepaintWindow);
                fades[index] = fade;
                layoutFades[index] = fade.faded;
            }
            if (fade.target != toggles[index]){
                animWindow = EditorWindow.focusedWindow;
                fade.target = toggles[index];
            }
            if (Event.current.type == EventType.Layout)
                layoutFades[index] = fade.faded;
            return layoutFades[index];
        }

        void RepaintWindow(){
            if (animWindow != null)
                animWindow.Repaint();
        }

        public void SetState(int index, bool state){ 
            toggles[index] = state; 
        }

        public void SetState(string index, bool state){
            int i = IndexOf(index);
            if (i >= 0)
                toggles[i] = state;
        }

        public bool[] GetToggles(){ 
            return toggles; 
        }

        public static void CollapseFoldouts(Material mat, FoldoutStates foldouts, int startIndex){
            for (int i = startIndex; i <= foldouts[mat].GetToggles().Length-1; i++)
                foldouts[mat].SetState(i, false);
        }
    }

    // Each material's tabs, by its id so the materials can still be unloaded
    public class FoldoutStates {

        readonly Dictionary<int, Toggles> states = new Dictionary<int, Toggles>();

        public Toggles this[Material mat] => states[mat.GetInstanceID()];

        public bool ContainsKey(Material mat) => states.ContainsKey(mat.GetInstanceID());

        public bool TryGetValue(Material mat, out Toggles toggles) => states.TryGetValue(mat.GetInstanceID(), out toggles);

        public void Add(Material mat, Toggles toggles) => states.Add(mat.GetInstanceID(), toggles);

        public void Remove(Material mat) => states.Remove(mat.GetInstanceID());
    }
}