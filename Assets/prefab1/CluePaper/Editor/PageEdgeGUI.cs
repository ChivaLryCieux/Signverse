using UnityEditor;
using UnityEngine;

public sealed class PageEdgeGUI : ShaderGUI
{
    public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
    {
        EditorGUILayout.LabelField("纸面", EditorStyles.boldLabel);
        materialEditor.ShaderProperty(FindProperty("_MainTex", properties), "残页Alpha");
        materialEditor.ShaderProperty(FindProperty("_Color", properties), "纸面纯色");
        materialEditor.ShaderProperty(FindProperty("_PaperIntensity", properties), "纸面HDR亮度");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("纸边辉光", EditorStyles.boldLabel);
        materialEditor.ShaderProperty(FindProperty("_EdgeColor", properties), "边缘颜色A");
        materialEditor.ShaderProperty(FindProperty("_EdgeColor2", properties), "边缘颜色B");
        materialEditor.ShaderProperty(FindProperty("_EdgeIntensity", properties), "边缘强度");
        materialEditor.ShaderProperty(FindProperty("_EdgeWidth", properties), "边缘宽度（像素）");
        materialEditor.ShaderProperty(FindProperty("_EdgeBleed", properties), "边缘渗色");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("流动", EditorStyles.boldLabel);
        materialEditor.ShaderProperty(FindProperty("_FlowSpeed", properties), "流动速度");
        materialEditor.ShaderProperty(FindProperty("_FlowTiling", properties), "流动密度");
        materialEditor.ShaderProperty(FindProperty("_FlowSharpness", properties), "流光锐度");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("透明裁剪", EditorStyles.boldLabel);
        materialEditor.ShaderProperty(FindProperty("_AlphaCutoff", properties), "Alpha裁剪阈值");
    }
}
