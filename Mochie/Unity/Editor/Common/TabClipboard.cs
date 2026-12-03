using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using Object = UnityEngine.Object;

namespace Mochie {

    public static class TabClipboard {

        [Flags]
        public enum MaterialSettings {
            None = 0,
            RenderQueue = 1,
            GlobalIllumination = 2,
            Instancing = 4,
            DoubleSidedGI = 8
        }

        struct PropertyValue {
            public string name;
            public MaterialProperty.PropType type;
            public float floatValue;
            public int intValue;
            public Vector4 vectorValue;
            public Texture textureValue;
        }

        class Clip {
            public Shader shader;
            public string header;
            public List<PropertyValue> properties = new List<PropertyValue>();
            public MaterialSettings settings;
            public int renderQueue;
            public MaterialGlobalIlluminationFlags giFlags;
            public bool instancing;
            public bool doubleSidedGI;
        }

        class Capture {
            public Toggles toggles;
            public int index;
            public Material mat;
            public string header;
            public EditorWindow window;
            public bool reset;
            public Object[] targets;
            public bool active;
            public bool copied;
            public int depth = -1;
            public Dictionary<string, MaterialProperty> properties = new Dictionary<string, MaterialProperty>();
            public MaterialSettings settings;
        }

        static Clip clip;
        static Capture capture;
        static Toggles pastedToggles;

        static MaterialEditor drawingEditor;

        public static bool recording => capture != null && capture.depth >= 0;

        public static void BeginEditor(MaterialEditor editor){
            drawingEditor = editor;
            if (capture != null)
                capture.depth = -1;
        }

        public static void Record(MaterialProperty prop){
            if (recording && prop != null)
                capture.properties[prop.name] = prop;
        }

        public static void Record(MaterialSettings settings){
            if (recording)
                capture.settings |= settings;
        }

        public static void BeginTab(Toggles toggles, int index, Material mat, int depth){
            if (pastedToggles == toggles){
                GUI.changed = true;
                pastedToggles = null;
            }

            if (capture == null || capture.toggles != toggles || capture.index != index || capture.mat != mat)
                return;
            if (Event.current.type == EventType.Layout){
                if (capture.copied){
                    capture = null;
                    return;
                }
                capture.active = true;
            }
            if (capture.active){
                capture.depth = depth;
                capture.properties.Clear();
                capture.settings = MaterialSettings.None;
            }
        }

        public static void EndTab(int depth){
            if (capture == null || capture.depth != depth)
                return;
            capture.depth = -1;
            if (capture.copied)
                return;
            if (capture.reset){
                Clip defaults = DefaultValues(capture);
                Object[] targets = capture.targets;
                Toggles toggles = capture.toggles;
                EditorWindow window = capture.window;
                EditorApplication.delayCall += () => Apply(defaults, targets, toggles, window, "Reset " + defaults.header);
            }
            else {
                clip = ReadValues(capture, capture.mat);
            }
            capture.copied = true;
            Repaint(capture.window);
        }

        public static void ShowMenu(Toggles toggles, int index, Material mat, string header){
            EditorWindow window = EditorWindow.mouseOverWindow;
            Object[] targets = drawingEditor != null && drawingEditor.target == mat ? drawingEditor.targets : new Object[]{ mat };
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Copy"), false, () => {
                capture = new Capture(){ toggles = toggles, index = index, mat = mat, header = header, window = window };
                Repaint(window);
            });
            if (clip != null && clip.shader != null && clip.shader == mat.shader && clip.header == header)
                menu.AddItem(new GUIContent("Paste"), false, () => Apply(clip, targets, toggles, window, "Paste " + clip.header));
            else
                menu.AddDisabledItem(new GUIContent("Paste"));
            menu.AddSeparator("");
            menu.AddItem(new GUIContent("Reset"), false, () => {
                capture = new Capture(){ toggles = toggles, index = index, mat = mat, header = header, window = window, reset = true, targets = targets };
                Repaint(window);
            });
            menu.ShowAsContext();
        }

        static Clip DefaultValues(Capture capture){
            Material defaults = new Material(capture.mat.shader){ hideFlags = HideFlags.HideAndDontSave };
            try {
                Clip values = ReadValues(capture, defaults);
                values.renderQueue = -1; // From Shader
                return values;
            }
            finally {
                Object.DestroyImmediate(defaults);
            }
        }

        static Clip ReadValues(Capture capture, Material mat){
            Clip copy = new Clip(){
                shader = mat.shader,
                header = capture.header,
                settings = capture.settings,
                renderQueue = mat.renderQueue,
                giFlags = mat.globalIlluminationFlags,
                instancing = mat.enableInstancing,
                doubleSidedGI = mat.doubleSidedGI
            };
            foreach (MaterialProperty prop in capture.properties.Values){
                PropertyValue value = new PropertyValue(){ name = prop.name, type = prop.type };
                switch (prop.type){
                    case MaterialProperty.PropType.Float:
                    case MaterialProperty.PropType.Range:
                        value.floatValue = mat.GetFloat(prop.name);
                        break;
                    case MaterialProperty.PropType.Int:
                        value.intValue = mat.GetInteger(prop.name);
                        break;
                    case MaterialProperty.PropType.Color:
                        value.vectorValue = mat.GetColor(prop.name);
                        break;
                    case MaterialProperty.PropType.Vector:
                        value.vectorValue = mat.GetVector(prop.name);
                        break;
                    case MaterialProperty.PropType.Texture:
                        value.textureValue = mat.GetTexture(prop.name);
                        Vector2 scale = mat.GetTextureScale(prop.name);
                        Vector2 offset = mat.GetTextureOffset(prop.name);
                        value.vectorValue = new Vector4(scale.x, scale.y, offset.x, offset.y);
                        break;
                }
                copy.properties.Add(value);
            }
            return copy;
        }

        static void Apply(Clip clip, Object[] targets, Toggles toggles, EditorWindow window, string undoName){
            Undo.RecordObjects(targets, undoName);
            foreach (Object target in targets){
                Material mat = target as Material;
                if (mat == null || mat.shader != clip.shader)
                    continue;
                foreach (PropertyValue value in clip.properties){
                    if (!mat.HasProperty(value.name) || mat.IsPropertyLockedByAncestor(value.name))
                        continue;
                    switch (value.type){
                        case MaterialProperty.PropType.Float:
                        case MaterialProperty.PropType.Range:
                            mat.SetFloat(value.name, value.floatValue);
                            break;
                        case MaterialProperty.PropType.Int:
                            mat.SetInteger(value.name, value.intValue);
                            break;
                        case MaterialProperty.PropType.Color:
                            mat.SetColor(value.name, value.vectorValue);
                            break;
                        case MaterialProperty.PropType.Vector:
                            mat.SetVector(value.name, value.vectorValue);
                            break;
                        case MaterialProperty.PropType.Texture:
                            mat.SetTexture(value.name, value.textureValue);
                            mat.SetTextureScale(value.name, new Vector2(value.vectorValue.x, value.vectorValue.y));
                            mat.SetTextureOffset(value.name, new Vector2(value.vectorValue.z, value.vectorValue.w));
                            break;
                    }
                }
                if ((clip.settings & MaterialSettings.RenderQueue) != 0)
                    mat.renderQueue = clip.renderQueue;
                if ((clip.settings & MaterialSettings.GlobalIllumination) != 0)
                    mat.globalIlluminationFlags = clip.giFlags;
                if ((clip.settings & MaterialSettings.Instancing) != 0)
                    mat.enableInstancing = clip.instancing;
                if ((clip.settings & MaterialSettings.DoubleSidedGI) != 0)
                    mat.doubleSidedGI = clip.doubleSidedGI;
                EditorUtility.SetDirty(mat);
            }
            MaterialEditor.ApplyMaterialPropertyDrawers(targets);
            pastedToggles = toggles;
            Repaint(window);
        }

        static void Repaint(EditorWindow window){
            if (window != null)
                window.Repaint();
            else
                InternalEditorUtility.RepaintAllViews();
        }
    }
}
