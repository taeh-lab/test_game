using UnityEditor;
using UnityEngine;

namespace Merchant.Features.Appraisal.Editor
{
    [CustomEditor(typeof(AppraisalCatalog))]
    public sealed class AppraisalCatalogInspector:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Player sees Claimed Value until the lens is used. Confirmed Value must match the product's Sale Price. Configure outside Play; changing rules requires a new run.",MessageType.Info);
        }
    }
}
