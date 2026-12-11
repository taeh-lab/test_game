using UnityEditor;
using UnityEngine;

namespace Merchant.Features.ShopFoundation.Editor
{
    [CustomEditor(typeof(EffectWorkbench))]
    public sealed class EffectWorkbenchInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();var workbench = (EffectWorkbench)target;
            EditorGUILayout.HelpBox("Play > NEW RUN. Close any document/result before changing effects. These buttons change run state through its service.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!workbench.CanChange))
            {
                if (GUILayout.Button("Apply CSV focus effect")) workbench.Register();
                if (GUILayout.Button("Remove CSV focus effect")) workbench.Remove();
            }
            if (Application.isPlaying && workbench.app && workbench.app.Session != null)
            {
                try
                {
                    var trace = workbench.Trace();
                    if (trace != null) EditorGUILayout.HelpBox(trace.Describe(), MessageType.None);
                    EditorGUILayout.LabelField("Status", workbench.app.Status ?? "");
                }
                catch (System.Exception e) { EditorGUILayout.HelpBox(e.Message, MessageType.Warning); }
            }
            if (Application.isPlaying) Repaint();
        }
    }
}
