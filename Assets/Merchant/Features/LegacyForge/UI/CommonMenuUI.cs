using System;
using System.IO;
using UnityEngine;

namespace LastForge.Game
{
    public sealed partial class MainUI
    {
        private enum Overlay { None, Pause, Settings, ConfirmQuit, ConfirmDefaults, Help }
        private Overlay overlay;
        private MenuPreferences preferences, draft;
        private MenuSettingsStore menuStore;
        private Texture2D buttonNormal, buttonHover, gear;
        private float previousTimeScale;
        private bool ownsPause;
        private string menuError, toast;
        private float toastUntil;
        private float originalVolume;
        private int originalFps;

        private string L(string ko, string en) => preferences != null && preferences.language == "en" ? en : ko;

        private void InitializeMenus()
        {
            originalVolume = AudioListener.volume;
            originalFps = Application.targetFrameRate;
            buttonNormal = Resources.Load<Texture2D>("UI/Kenney/button");
            buttonHover = Resources.Load<Texture2D>("UI/Kenney/button_hover");
            gear = Resources.Load<Texture2D>("UI/Kenney/gear");
            menuStore = new MenuSettingsStore(Path.Combine(Application.persistentDataPath,"LastForgePlayable-v1"));
            preferences = new MenuPreferences { fullscreen = Screen.fullScreen };
            try { preferences = menuStore.Load(); ApplyAudioAndTiming(); }
            catch (Exception ex) { menuError = ex.Message; }
        }

        private void ApplyAudioAndTiming()
        {
            AudioListener.volume = preferences.volume;
            Application.targetFrameRate = preferences.fps;
#if !UNITY_EDITOR
            Screen.fullScreen = preferences.fullscreen;
#endif
        }

        private void OpenMenu()
        {
            previousTimeScale = Time.timeScale;
            ownsPause = true;
            Time.timeScale = 0;
            overlay = Overlay.Pause;
        }

        private void CloseMenu()
        {
            overlay = Overlay.None;
            if (ownsPause) Time.timeScale = previousTimeScale;
            ownsPause = false;
        }

        private void OnDisable()
        {
            CloseMenu();
            AudioListener.volume = originalVolume;
            Application.targetFrameRate = originalFps;
        }

        private void Notify(string message)
        {
            toast = message;
            toastUntil = Time.realtimeSinceStartup + 3;
        }

        private void DrawMenus()
        {
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            {
                if (overlay == Overlay.None) OpenMenu();
                else if (overlay == Overlay.Pause) CloseMenu();
                else if (overlay == Overlay.ConfirmDefaults) overlay = Overlay.Settings;
                else overlay = Overlay.Pause;
                Event.current.Use();
            }

            var settingsLabel = new GUIContent(L(" 설정"," Settings"), gear, L("설정 및 일시정지 (Esc)","Settings and pause (Esc)"));
            if (overlay == Overlay.None && GUI.Button(new Rect(760,12,115,42),settingsLabel,MenuButtonStyle()))
                OpenMenu();
            if (overlay != Overlay.None)
            {
                Fill(0,0,900,500,new Color(0,0,0,.82f));
                Fill(190,45,520,415,new Color(.17f,.18f,.20f));
                Text(218,61,420,40,L("메뉴","Menu"),26,Brass);
                if (Button(643,58,42,"X")) BackMenu();
                switch (overlay)
                {
                    case Overlay.Pause: DrawPauseMenu(); break;
                    case Overlay.Settings: DrawSettings(); break;
                    case Overlay.Help: DrawHelp(); break;
                    case Overlay.ConfirmQuit:
                        Text(220,145,460,75,L("저장된 진행을 유지하고 게임을 종료할까요?","Quit the game? Your saved progress is kept."),22,Color.white);
                        if (Button(220,300,215,L("취소","Cancel"))) overlay=Overlay.Pause;
                        if (Button(455,300,215,L("종료","Quit")))
                        {
                            CloseMenu();
#if UNITY_EDITOR
                            UnityEditor.EditorApplication.isPlaying=false;
#else
                            Application.Quit();
#endif
                        }
                        break;
                    case Overlay.ConfirmDefaults:
                        Text(220,145,460,75,L("설정을 기본값으로 바꿀까요? 적용을 눌러야 저장됩니다.","Restore defaults? Choose Apply to save them."),22,Color.white);
                        if (Button(220,300,215,L("취소","Cancel"))) overlay=Overlay.Settings;
                        if (Button(455,300,215,L("기본값","Defaults")))
                        { draft=new MenuPreferences { fullscreen=Screen.fullScreen }; overlay=Overlay.Settings; }
                        break;
                }
                if (menuError != null) Text(218,405,462,50,menuError,15,new Color(1,.6f,.5f));
            }
            else if (toast != null && Time.realtimeSinceStartup < toastUntil)
            {
                Fill(270,450,600,42,new Color(.08f,.25f,.2f));
                Text(280,455,580,34,toast,16,Color.white);
            }
            if (!string.IsNullOrEmpty(GUI.tooltip))
                Text(24,470,840,28,GUI.tooltip,15,Brass);
        }

        private GUIStyle MenuButtonStyle()
        {
            var style=new GUIStyle(GUI.skin.button) { font=font,fontSize=17,border=new RectOffset(10,10,10,10) };
            if (buttonNormal != null)
            {
                style.normal.background=buttonNormal;
                style.normal.textColor=Color.black;
                style.hover.background=buttonHover;
                style.hover.textColor=Color.black;
                style.active.background=buttonHover;
                style.active.textColor=Color.black;
            }
            return style;
        }

        private void BackMenu()
        {
            if (overlay==Overlay.Pause) CloseMenu();
            else if (overlay==Overlay.ConfirmDefaults) overlay=Overlay.Settings;
            else overlay=Overlay.Pause;
        }

        private void DrawPauseMenu()
        {
            if (Button(220,128,460,L("계속하기","Resume"))) CloseMenu();
            if (Button(220,183,460,L("설정","Settings")))
            { draft=preferences.Copy(); overlay=Overlay.Settings; }
            if (Button(220,238,460,L("조작 안내","How to play"))) overlay=Overlay.Help;
            if (Button(220,293,460,L("저장 이어하기","Reload saved progress")))
            { bool loaded=Resume(); CloseMenu(); if(loaded) Notify(L("진행을 불러왔습니다.","Progress loaded.")); }
            if (Button(220,348,460,L("게임 종료","Quit"))) overlay=Overlay.ConfirmQuit;
        }

        private void DrawSettings()
        {
            Text(220,122,450,32,L("전체 음량","Master volume")+"  "+Mathf.RoundToInt(draft.volume*100)+"%",18,Color.white);
            draft.volume=GUI.HorizontalSlider(new Rect(220,163,450,25),draft.volume,0,1);
            if (Button(220,198,215,draft.fullscreen ? L("전체 화면","Fullscreen") : L("창 모드","Windowed")))
                draft.fullscreen=!draft.fullscreen;
            if (Button(455,198,215,draft.fps+" FPS")) draft.fps=draft.fps==60 ? 120 : 60;
            if (Button(220,252,450,L("메뉴 언어","Menu language")+": "+(draft.language=="ko" ? "한국어" : "English")))
                draft.language=draft.language=="ko" ? "en" : "ko";
            if (Button(220,307,215,L("기본값","Defaults"))) overlay=Overlay.ConfirmDefaults;
            if (Button(455,307,215,L("취소","Cancel"))) overlay=Overlay.Pause;
            if (Button(220,361,450,L("적용 및 저장","Apply and save")))
            {
                try
                {
                    menuStore.Save(draft);
                    preferences=draft.Copy();
                    ApplyAudioAndTiming();
#if !UNITY_EDITOR
                    Screen.fullScreen=preferences.fullscreen;
#endif
                    menuError=null;
                    overlay=Overlay.Pause;
                    Notify(L("설정 저장 완료","Settings saved"));
                }
                catch(Exception ex) { menuError=ex.Message; }
            }
        }

        private void DrawHelp()
        {
            Text(220,130,455,225,L(
                "모루에서 검을 강화합니다. 실패하면 즉시 파괴됩니다.\n\n상인에게 검 없이도 의뢰를 수행하고 식량을 살 수 있습니다.\n\n침대에서 하루를 정산합니다. 행동은 자동 저장됩니다.\n\nEsc는 가장 위 창부터 닫습니다.",
                "Temper your sword at the anvil. Failure destroys it.\n\nComplete merchant jobs without a sword and buy food.\n\nSettle the day at the bed. Actions save automatically.\n\nEscape closes the top window."),19,Color.white);
            if(Button(220,361,450,L("뒤로","Back"))) overlay=Overlay.Pause;
        }
    }
}