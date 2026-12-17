using UnityEditor;
using UnityEngine;

public sealed class PageMoteGUI : ShaderGUI
{
    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        EditorGUILayout.LabelField("微光点", EditorStyles.boldLabel);
        materialEditor.ShaderProperty(FindProperty("_Color", properties), "微光颜色");
        materialEditor.ShaderProperty(FindProperty("_Intensity", properties), "微光强度");
        materialEditor.ShaderProperty(FindProperty("_Softness", properties), "柔化");
    }
}
