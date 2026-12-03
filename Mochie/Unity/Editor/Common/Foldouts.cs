using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEditor;
using System.Linq;

namespace Mochie {
    public class Foldouts {

        public enum Style {
            Standard,
            StandardToggle,
            StandardButton,
            StandardToggleButton,
            Thin,
            ThinToggle,
            ThinShort,
            ThinShortToggle,
            ThinLong,
            ThinLongToggle
        };

        public static float animSpeed = 10f;

        public static bool DoFoldout(Dictionary<Material, Toggles> foldouts, Material mat, string header, Style style){
            Toggles toggles = foldouts[mat];
            int index = toggles.IndexOf(header);
            TabClipboard.BeginTab(toggles, index, mat, groups.Count);
            docsURL = toggles.GetDocsURL(header);
            string label = GetLabel(header);
            bool state = false;
            switch(style){
                case Style.Standard: state = Foldout(label, toggles.GetState(index)); break;
                case Style.Thin: state = FoldoutThin(label, toggles.GetState(index)); break;
                case Style.ThinShort: state = FoldoutThinShort(label, toggles.GetState(index)); break;
                case Style.ThinLong: state = FoldoutThinLong(label, toggles.GetState(index)); break;
                default: MGUI.DisplayError("INVALID STYLE SELECTION"); break;
            }

            toggles.SetState(index, state);
            DoHeaderMenu(toggles, index, mat, header);
            return BeginFoldout(toggles, index);
        }

        public static bool DoFoldout(Dictionary<Material, Toggles> foldouts, Material mat, MaterialEditor me, MaterialProperty toggleProp, string header, Style style){
            Toggles toggles = foldouts[mat];
            int index = toggles.IndexOf(header);
            TabClipboard.BeginTab(toggles, index, mat, groups.Count);
            docsURL = toggles.GetDocsURL(header);
            TabClipboard.Record(toggleProp);
            string label = GetLabel(header);
            bool state = false;
            switch(style){
                case Style.StandardToggle: state = FoldoutToggle(label, toggles.GetState(index), me, toggleProp); break;
                case Style.ThinToggle: state = FoldoutThinToggle(label, toggles.GetState(index), me, toggleProp); break;
                case Style.ThinShortToggle: state = FoldoutThinShortToggle(label, toggles.GetState(index), me, toggleProp); break;
                case Style.ThinLongToggle: state = FoldoutThinLongToggle(label, toggles.GetState(index), me, toggleProp); break;
                default: MGUI.DisplayError("INVALID STYLE SELECTION"); break;
            }

            toggles.SetState(index, state);
            DoHeaderMenu(toggles, index, mat, header);
            return BeginFoldout(toggles, index);
        }

        // "Tab/Sub Tab" keys keep sub tabs with the same name apart, and only the last part is drawn
        static string GetLabel(string header) => header.Substring(header.LastIndexOf('/') + 1);

        public static bool DoEmissionFoldout(Dictionary<Material, Toggles> foldouts, Material mat, MaterialEditor me, string header){
            Toggles toggles = foldouts[mat];
            int index = toggles.IndexOf(header);
            TabClipboard.BeginTab(toggles, index, mat, groups.Count);
            docsURL = toggles.GetDocsURL(header);
            TabClipboard.Record(TabClipboard.MaterialSettings.GlobalIllumination);
            toggles.SetState(index, FoldoutEmissionToggle(header, toggles.GetState(index), me));
            DoHeaderMenu(toggles, index, mat, header);
            return BeginFoldout(toggles, index);
        }

        public static void DoFoldout(Dictionary<Material, Toggles> foldouts, Material mat, string header, int buttonCount, Style style){
            Toggles toggles = foldouts[mat];
            int index = toggles.IndexOf(header);
            TabClipboard.BeginTab(toggles, index, mat, groups.Count);
            docsURL = toggles.GetDocsURL(header);
            bool state = false;
            switch(style){
                case Style.StandardButton: state = FoldoutButton(header, toggles.GetState(index), buttonCount); break;
                default: MGUI.DisplayError("INVALID STYLE SELECTION"); break;
            }

            toggles.SetState(index, state);
            DoHeaderMenu(toggles, index, mat, header);
        }

        public static void DoFoldout(Dictionary<Material, Toggles> foldouts, Material mat, MaterialEditor me, MaterialProperty toggleProp, string header, int buttonCount, Style style){
            Toggles toggles = foldouts[mat];
            int index = toggles.IndexOf(header);
            TabClipboard.BeginTab(toggles, index, mat, groups.Count);
            docsURL = toggles.GetDocsURL(header);
            TabClipboard.Record(toggleProp);
            bool state = false;
            switch(style){
                case Style.StandardToggleButton: state = FoldoutToggleButton(header, toggles.GetState(index), me, toggleProp, buttonCount); break;
                default: MGUI.DisplayError("INVALID STYLE SELECTION"); break;
            }

            toggles.SetState(index, state);
            DoHeaderMenu(toggles, index, mat, header);
        }

        public static bool BeginFoldout(Dictionary<Material, Toggles> foldouts, Material mat, string header){
            Toggles toggles = foldouts[mat];
            return BeginFoldout(toggles, toggles.IndexOf(header));
        }

        const float slideBleed = 10f;

        enum Group { Fade, Sliding, Hidden }
        static Stack<Group> groups = new Stack<Group>();

        static bool BeginFoldout(Toggles toggles, int index){
            float fade = toggles.GetFade(index);
            if (fade == 0f && TabClipboard.recording){
                groups.Push(Group.Hidden);
                GUILayout.BeginArea(new Rect(-100000f, -100000f, EditorGUIUtility.currentViewWidth, 100000f));
                return true;
            }

            bool sliding = fade > 0f && fade < 1f;
            groups.Push(sliding ? Group.Sliding : Group.Fade);
            if (!sliding)
                return EditorGUILayout.BeginFadeGroup(fade);

            Rect rect = EditorGUILayout.BeginVertical();
            bool visible = EditorGUILayout.BeginFadeGroup(fade);
            GUI.EndGroup();
            Rect clipRect = new Rect(rect.x - slideBleed, rect.y, rect.width + slideBleed * 2f, rect.height);
            GUI.BeginClip(clipRect, new Vector2(slideBleed, 0f), Vector2.zero, false);
            return visible;
        }

        public static void EndFoldout(){
            Group group = groups.Pop();
            if (group == Group.Hidden){
                GUILayout.EndArea();
            }
            else {
                EditorGUILayout.EndFadeGroup();
                if (group == Group.Sliding)
                    EditorGUILayout.EndVertical();
            }
            TabClipboard.EndTab(groups.Count);
        }

        static bool headerRightClicked;

        static void CheckHeaderRightClick(Rect headerRect){
            Event evt = Event.current;
            if (evt.type == EventType.ContextClick && headerRect.Contains(evt.mousePosition)){
                headerRightClicked = true;
                evt.Use();
            }
        }

        static string docsURL;
        static GUIContent docsIcon;

        static Rect DoDocsButton(Rect headerRect){
            string url = docsURL;
            docsURL = null;
            if (url == null)
                return headerRect;
            if (docsIcon == null)
                docsIcon = new GUIContent(EditorGUIUtility.IconContent("_Help").image, "Open this tab's documentation in your browser.");
            Rect buttonRect = new Rect(headerRect.xMax - 20f, headerRect.y + (headerRect.height - 16f) * 0.5f, 16f, 16f);
            if (GUI.Button(buttonRect, docsIcon, EditorStyles.iconButton))
                Application.OpenURL(url);
            headerRect.xMax = buttonRect.x;
            return headerRect;
        }

        static void DoHeaderMenu(Toggles toggles, int index, Material mat, string header){
            if (headerRightClicked){
                headerRightClicked = false;
                TabClipboard.ShowMenu(toggles, index, mat, header);
            }
        }

        static Rect buttonHeaderRect;

        public static bool DoFoldoutButton(GUIContent content, float offset, bool visible = true){
            float buttonSize = 25f;
            Rect buttonRect = new Rect(buttonHeaderRect.xMax-35f+offset, buttonHeaderRect.y-1f, buttonSize, buttonSize);
            return visible && GUI.Button(buttonRect, content);
        }

        public static void DrawHeaderRect(Rect headerRect){
            if (Event.current.type == EventType.Repaint){
                EditorGUI.DrawRect(headerRect, new Color(1,1,1,0.16f));
            }
        }

        public static void DrawHeaderRectThin(Rect headerRect){
            if (Event.current.type == EventType.Repaint){
                EditorGUI.DrawRect(headerRect, new Color(1,1,1,0.16f));
            }
        }

        public static Rect GetHeaderRect(){
            Rect headerRect = EditorGUILayout.GetControlRect();
            headerRect.x -= 10f;
            headerRect.width += 12f;
            headerRect.height += 5f;
            return headerRect;
        }

        public static Rect GetHeaderRectButtons(int buttonCount){
            Rect headerRect = GetHeaderRect();
            buttonHeaderRect = headerRect;
            headerRect.width -= 24f * buttonCount;
            return headerRect;
        }

        public static Rect GetHeaderRectThin(){
            Rect headerRect = EditorGUILayout.GetControlRect();
            headerRect.height += 1f;
            headerRect.x -= 6f;
            headerRect.width += 6f;
            return headerRect;
        }

        public static Rect GetHeaderRectThinWide(){
            Rect headerRect = EditorGUILayout.GetControlRect();
            headerRect.height += 1f;
            headerRect.x -= 10f;
            headerRect.width += 12f;
            return headerRect;
        }

        public static Rect GetHeaderRectThinShort(){
            Rect headerRect = EditorGUILayout.GetControlRect();
            headerRect.height += 1f;
            return headerRect;
        }

        public static bool ToggleFoldout(bool display, Rect rect, int space){
            Event evt = Event.current;
            // Arrow feels like visual noise, it's pretty obvious they're tabs that can fold out, don't need an indicator for that.
            // Rect arrowRect = new Rect(rect.x-2f, rect.y+10f, 0f, 0f);
            // if (evt.rawType == EventType.Repaint)
            //     EditorStyles.foldout.Draw(arrowRect, false, false, display, false);
            if (evt.rawType == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition)){
                display = !display;
                evt.Use();
            }
            GUILayout.Space(space);
            return display;
        }

        public static bool Foldout(string header, bool display){
            Rect headerRect = GetHeaderRect();
            DrawHeaderRect(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-18);
            EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
            GUILayout.Space(25);
            return ToggleFoldout(display, headerRect, -23);
        }

        public static bool FoldoutButton(string header, bool display, int buttonCount){
            Rect headerRect = GetHeaderRectButtons(buttonCount);
            DrawHeaderRect(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-18);
            EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
            GUILayout.Space(25);
            return ToggleFoldout(display, headerRect, -23);
        }

        public static bool FoldoutToggle(string header, bool display, MaterialEditor me, MaterialProperty toggleProp){
            Rect headerRect = GetHeaderRect();
            DrawHeaderRect(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-18);
            EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
            GUILayout.Space(-19);
            me.ShaderProperty(toggleProp, " ");
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -23);
        }

        public static bool FoldoutToggleButton(string header, bool display, MaterialEditor me, MaterialProperty toggleProp, int buttonCount){
            Rect headerRect = GetHeaderRectButtons(buttonCount);
            DrawHeaderRect(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-18);
            EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
            GUILayout.Space(-19);
            me.ShaderProperty(toggleProp, " ");
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -23);
        }

        public static bool FoldoutEmissionToggle(string header, bool display, MaterialEditor me){
            Rect headerRect = GetHeaderRect();
            DrawHeaderRect(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-18);
            EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
            GUILayout.Space(-21);
            Color contentColor = GUI.contentColor;
            GUI.contentColor = Color.clear;
            me.EmissionEnabledProperty();
            GUI.contentColor = contentColor;
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -23);
        }

        public static bool FoldoutThin(string header, bool display){
            Rect headerRect = GetHeaderRectThin();
            DrawHeaderRectThin(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-20);
            EditorGUILayout.LabelField(header);
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -24);
        }

        public static bool FoldoutThinToggle(string header, bool display, MaterialEditor me, MaterialProperty toggleProp){
            Rect headerRect = GetHeaderRectThin();
            DrawHeaderRectThin(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-20);
            EditorGUILayout.LabelField(header);
            GUILayout.Space(-20);
            me.ShaderProperty(toggleProp, " ");
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -24);
        }

        public static bool FoldoutThinShort(string header, bool display){
            Rect headerRect = GetHeaderRectThinShort();
            DrawHeaderRectThin(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-20);
            header = "  " + header;
            EditorGUILayout.LabelField(header);
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -24);
        }

        public static bool FoldoutThinShortToggle(string header, bool display, MaterialEditor me, MaterialProperty toggleProp){
            Rect headerRect = GetHeaderRectThinShort();
            DrawHeaderRectThin(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-20);
            header = "  " + header;
            EditorGUILayout.LabelField(header);
            GUILayout.Space(-20);
            me.ShaderProperty(toggleProp, " ");
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -24);
        }

        public static bool FoldoutThinLong(string header, bool display){
            Rect headerRect = GetHeaderRectThinWide();
            DrawHeaderRectThin(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-20);
            EditorGUILayout.LabelField(header);
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -24);
        }

        public static bool FoldoutThinLongToggle(string header, bool display, MaterialEditor me, MaterialProperty toggleProp){
            Rect headerRect = GetHeaderRectThinWide();
            DrawHeaderRectThin(headerRect);
            CheckHeaderRightClick(headerRect);
            headerRect = DoDocsButton(headerRect);
            GUILayout.Space(-20);
            EditorGUILayout.LabelField(header);
            GUILayout.Space(-20);
            // toggleProp.floatValue = GUI.Toggle(headerRect, toggleProp.floatValue == 1, "") ? 1 : 0;
            // GUILayout.Space(44);
            me.ShaderProperty(toggleProp, " ");
            GUILayout.Space(24);
            return ToggleFoldout(display, headerRect, -24);
        }

        public static bool DoSmallFoldout(Dictionary<Material, Toggles> foldouts, Material mat, MaterialEditor me, string header){
            foldouts[mat].SetState(header, SmallFoldout(header, foldouts[mat].GetState(header)));
            return foldouts[mat].GetState(header) || TabClipboard.recording;
        }

        public static bool DoSmallFoldoutBold(Dictionary<Material, Toggles> foldouts, Material mat, MaterialEditor me, string header){
            foldouts[mat].SetState(header, SmallFoldoutBold(header, foldouts[mat].GetState(header)));
            return foldouts[mat].GetState(header) || TabClipboard.recording;
        }

        public static bool SmallFoldout(string header, bool display){
            MGUI.Space4();
            float lw = EditorGUIUtility.labelWidth-13;
            GUILayoutOption clickArea = GUILayout.MaxWidth(lw);
            Rect rect = GUILayoutUtility.GetRect(0, 18f, clickArea);
            MGUI.SpaceN24();
            header = "    " + header;
            EditorGUILayout.LabelField(header);
            MGUI.Space22();
            return DoSmallToggle(display, rect);
        }

        public static bool SmallFoldoutBold(string header, bool display){
            float lw = EditorGUIUtility.labelWidth-13;
            GUILayoutOption clickArea = GUILayout.MaxWidth(lw);
            Rect rect = GUILayoutUtility.GetRect(0, 18f, clickArea);
            MGUI.SpaceN24();
            header = "    " + header;
            EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
            MGUI.Space22();
            return DoSmallToggle(display, rect);
        }

        public static bool DoSmallToggle(bool display, Rect rect){
            Event evt = Event.current;
            Rect arrowRect = new Rect(rect.x-1f, rect.y+5f, 0f, 0f);
            if (evt.rawType == EventType.Repaint)
                EditorStyles.foldout.Draw(arrowRect, false, false, display, false);
            if (evt.rawType == EventType.MouseDown && rect.Contains(evt.mousePosition)){
                display = !display;
                evt.Use();
            }
            MGUI.SpaceN20();
            return display;
        }
        
    }
}