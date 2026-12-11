using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastForge.Foundation
{
    public sealed class FoundationWindow : EditorWindow
    {
        private InventoryManager inventory;
        private FoundationStore store;
        private Preferences prefs;
        private string notice;
        private string error;

        [MenuItem("Tools/Last Forge/Foundation")]
        public static void Open() => GetWindow<FoundationWindow>("Last Forge Foundation");

        private void OnEnable()
        {
            inventory = new InventoryManager();
            prefs = new Preferences();
            store = new FoundationStore(Path.Combine(Application.persistentDataPath, "LastForgeFoundationPrototype-v1"));
            Run(() => prefs = store.LoadSettings());
        }

        private string T(string key) => LanguageTable.Get(key, prefs.language);

        private void Run(Action action)
        {
            try { action(); error = null; }
            catch (Exception ex) { error = ex.Message; notice = null; }
        }

        private void ChangeSettings(string language, bool showGold)
        {
            var next = new Preferences { language = language, showGold = showGold };
            Run(() => { store.SaveSettings(next); prefs = next; });
        }

        private void OnGUI()
        {
            GUILayout.Label("THE LAST FORGE", EditorStyles.boldLabel);
            if (prefs.showGold) GUILayout.Label(T("gold") + "  " + inventory.Gold);
            GUILayout.Label(T("food") + "  " + inventory.Food);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(T("add"))) Run(inventory.AddFood);
                using (new EditorGUI.DisabledScope(inventory.Food == 0))
                    if (GUILayout.Button(T("use"))) inventory.UseFood();
            }
            GUILayout.Label(T("sword") + "  " + T(inventory.HasSword ? "equipped" : "empty"));
            if (GUILayout.Button(T(inventory.HasSword ? "remove" : "equip"))) inventory.SetSword(!inventory.HasSword);
            EditorGUILayout.Space();
            if (GUILayout.Button(prefs.language == "ko" ? "English" : "한국어"))
                ChangeSettings(prefs.language == "ko" ? "en" : "ko", prefs.showGold);
            bool showGold = EditorGUILayout.ToggleLeft(T("show"), prefs.showGold);
            if (showGold != prefs.showGold) ChangeSettings(prefs.language, showGold);
            EditorGUILayout.Space();
            if (GUILayout.Button(T("save"))) Run(() => { store.SaveProgress(inventory); notice = "saved"; });
            if (GUILayout.Button(T("load"))) Run(() => { inventory = store.LoadProgress(); notice = "loaded"; });
            if (error != null) EditorGUILayout.HelpBox(T("error") + "\n" + error, MessageType.Error);
            else if (notice != null) EditorGUILayout.HelpBox(T(notice), MessageType.Info);
        }
    }
}