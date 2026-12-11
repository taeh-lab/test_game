using UnityEditor;
using UnityEngine;

namespace Merchant.Features.Trading.Editor
{
    [CustomEditor(typeof(TradeScenario))]
    public sealed class TradeScenarioInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var error = ((TradeScenario)target).ConfigurationError();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(error ?? "Configuration valid. Stop Play before changing assets; next Play reads the new configuration.",
                error == null ? MessageType.Info : MessageType.Error);
            EditorGUILayout.HelpBox("Seller offeredInstanceId must match Stock. Buyer leaves it empty. Reorder Visits to change arrival order.", MessageType.None);
        }
    }
}
