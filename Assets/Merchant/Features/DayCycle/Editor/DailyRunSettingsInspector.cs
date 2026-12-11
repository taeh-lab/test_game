using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Merchant.Features.DayCycle.Editor
{
    [CustomEditor(typeof(DailyRunSettings))]
    public sealed class DailyRunSettingsInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var settings = (DailyRunSettings)target; var error = settings.ConfigurationError();
            EditorGUILayout.HelpBox(error ?? "Configuration valid. Run Settings controls the wallet; day template Starting Gold is ignored. Change settings outside Play.",
                error == null ? MessageType.Info : MessageType.Error);
            if (error == null) EditorGUILayout.HelpBox("Panel needs room for " + (settings.maxOwnedItems + settings.dayTemplates.Max(t=>t.stock.Length)) +
                " item cards. Repeating the last template creates fresh stock; owned items and slots carry over.", MessageType.Info);
        }
    }
}
