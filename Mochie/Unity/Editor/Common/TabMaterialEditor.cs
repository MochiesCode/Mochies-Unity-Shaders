using UnityEngine;
using UnityEditor;

namespace Mochie {

    public class TabMaterialEditor {

        public readonly MaterialEditor editor;

        public TabMaterialEditor(MaterialEditor editor){
            this.editor = editor;
            TabClipboard.BeginEditor(editor);
        }

        public static implicit operator MaterialEditor(TabMaterialEditor me){
            return me.editor;
        }

        public Object target => editor.target;
        public Object[] targets => editor.targets;
        public bool isVisible => editor.isVisible;

        public void ShaderProperty(MaterialProperty prop, string label){
            TabClipboard.Record(prop);
            editor.ShaderProperty(prop, label);
        }

        public void ShaderProperty(MaterialProperty prop, GUIContent label){
            TabClipboard.Record(prop);
            editor.ShaderProperty(prop, label);
        }

        public void ShaderProperty(MaterialProperty prop, string label, int labelIndent){
            TabClipboard.Record(prop);
            editor.ShaderProperty(prop, label, labelIndent);
        }

        public void ShaderProperty(MaterialProperty prop, GUIContent label, int labelIndent){
            TabClipboard.Record(prop);
            editor.ShaderProperty(prop, label, labelIndent);
        }

        public void ShaderProperty(Rect position, MaterialProperty prop, GUIContent label){
            TabClipboard.Record(prop);
            editor.ShaderProperty(position, prop, label);
        }

        public Rect TexturePropertySingleLine(GUIContent label, MaterialProperty textureProp){
            TabClipboard.Record(textureProp);
            return editor.TexturePropertySingleLine(label, textureProp);
        }

        public Rect TexturePropertySingleLine(GUIContent label, MaterialProperty textureProp, MaterialProperty extraProperty1){
            TabClipboard.Record(textureProp);
            TabClipboard.Record(extraProperty1);
            return editor.TexturePropertySingleLine(label, textureProp, extraProperty1);
        }

        public Rect TexturePropertySingleLine(GUIContent label, MaterialProperty textureProp, MaterialProperty extraProperty1, MaterialProperty extraProperty2){
            TabClipboard.Record(textureProp);
            TabClipboard.Record(extraProperty1);
            TabClipboard.Record(extraProperty2);
            return editor.TexturePropertySingleLine(label, textureProp, extraProperty1, extraProperty2);
        }

        public void TextureScaleOffsetProperty(MaterialProperty property){
            TabClipboard.Record(property);
            editor.TextureScaleOffsetProperty(property);
        }

        public void RenderQueueField(){
            TabClipboard.Record(TabClipboard.MaterialSettings.RenderQueue);
            editor.RenderQueueField();
        }

        public bool EnableInstancingField(){
            TabClipboard.Record(TabClipboard.MaterialSettings.Instancing);
            return editor.EnableInstancingField();
        }

        public bool DoubleSidedGIField(){
            TabClipboard.Record(TabClipboard.MaterialSettings.DoubleSidedGI);
            return editor.DoubleSidedGIField();
        }

        public bool EmissionEnabledProperty(){
            TabClipboard.Record(TabClipboard.MaterialSettings.GlobalIllumination);
            return editor.EmissionEnabledProperty();
        }

        public void LightmapEmissionFlagsProperty(int indent, bool enabled, bool ignoreEmissionColor = false){
            TabClipboard.Record(TabClipboard.MaterialSettings.GlobalIllumination);
            editor.LightmapEmissionFlagsProperty(indent, enabled, ignoreEmissionColor);
        }

        public bool HelpBoxWithButton(GUIContent messageContent, GUIContent buttonContent){
            return editor.HelpBoxWithButton(messageContent, buttonContent);
        }
    }
}
