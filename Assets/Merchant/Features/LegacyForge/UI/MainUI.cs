using System;
using System.IO;
using UnityEngine;

namespace LastForge.Game
{
    public sealed partial class MainUI : MonoBehaviour
    {
        private GameManager day;
        private SaveManager slot;
        private string error;
        private bool reviewNight;
        private bool practicing;
        private enum Page { Workshop, Jobs, Relics, Records }
        private Page page;
        private Font font;
        private static readonly Color Coal = new Color(.10f,.11f,.12f);
        private static readonly Color Brass = new Color(.94f,.68f,.33f);

        private void Awake()
        {
            font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR","Arial"}, 18);
            slot = new SaveManager(Path.Combine(Application.persistentDataPath,"LastForgePlayable-v1"));
            Resume();
            InitializeMenus();
        }



        private void Act(Func<GameManager> command)
        {
            try
            {
                GameManager candidate = command();
                slot.Commit(candidate);
                Notify(L("진행 자동 저장 완료","Progress saved"));
                day = candidate;
                error = null;
                reviewNight = false;
            }
            catch (Exception ex) { error = ex.Message; }
        }

        private static void Fill(float x, float y, float w, float h, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void Text(int x,int y,int w,int h,string text,int size,Color color)
        {
            var style = new GUIStyle(GUI.skin.label) {font = font, fontSize = size, wordWrap = true};
            style.normal.textColor = color;
            GUI.Label(new Rect(x,y,w,h),text,style);
        }

        private bool Button(int x,int y,int w,string label,bool enabled = true)
        {
            bool previous = GUI.enabled;
            GUI.enabled = enabled;
            var style = MenuButtonStyle();
            bool clicked = GUI.Button(new Rect(x,y,w,42),label,style);
            GUI.enabled = previous;
            return clicked;
        }





        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width/900f,Screen.height/500f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-900*scale)/2,(Screen.height-500*scale)/2,0), Quaternion.identity,new Vector3(scale,scale,1));
            try
            {
                bool enabledBefore = GUI.enabled;
                GUI.enabled = enabledBefore && overlay == Overlay.None;
                Fill(0,0,900,500,Coal);
                Text(24,10,520,44,"THE LAST FORGE",32,Brass);
                #if UNITY_EDITOR
                if (!practicing && Button(516,12,170,"연습 세션"))
                {
                    slot = new SaveManager(Path.Combine(Application.temporaryCachePath, "LastForgePractice", Guid.NewGuid().ToString("N")));
                    practicing = true;
                    Resume();
                    menuStore = new MenuSettingsStore(Path.Combine(Application.temporaryCachePath,"LastForgePracticeSettings",Guid.NewGuid().ToString("N")));
                }
                if (practicing) Text(516,16,170,38,"연습 기록",18,Brass);
#endif
                if (day != null)
                {
                    string sword = day.Level < 0 ? "파괴됨" : "+" + day.Level;
                    Text(24,62,850,38,$"DAY {day.Day}     {day.Gold} G     식량 {day.Food}     검 {sword}",24,Color.white);
                    if (!reviewNight)
                    {
                        if (Button(24,99,197,"작업장")) page = Page.Workshop;
                        if (Button(235,99,197,"의뢰 게시판")) page = Page.Jobs;
                        if (Button(446,99,197,"유물 상점")) page = Page.Relics;
                        if (Button(657,99,218,"기록 · 보관함")) page = Page.Records;
                    }
                    if (page == Page.Workshop)
                    {
                    Station(24,"모루",Brass);
                    Station(315,"상인",new Color(.57f,.83f,.72f));
                    Station(606,"침대",new Color(.65f,.74f,.95f));
                    string offer = day.Level < 0 ? "검 없음 · 다음 날 재지급" : day.Level == 10 ? "최고 단계 +10" : $"{day.Cost}G  ·  성공률 {day.Chance}%";
                    Text(38,221,244,65,offer,19,Color.white);
                    if (Button(38,304,242,"검 강화",day.CanTemper && !reviewNight)) Act(()=>day.Temper(UnityEngine.Random.Range(0,100)));
                    if (Button(329,230,242,day.Delivered ? "오늘 배달 완료" : "숯 배달  +120G",!day.Delivered && !reviewNight)) Act(day.Deliver);
                    if (Button(329,304,242,"식량 1개  ·  50G",day.Gold>=50 && !reviewNight)) Act(day.Buy);
                    Text(620,218,244,78,"식량 1 · 유지비 100G\n충족 시 보상 200G",17,Color.white);
                    if (Button(620,304,242,reviewNight ? "정산 확정 · 다음 날" : "하루 마치기"))
                    {
                        if (reviewNight) Act(day.Sleep);
                        else reviewNight = true;
                    }
                    if (reviewNight && Button(698,390,177,"돌아가기")) reviewNight = false;
                    }
                    else DrawPanel();
                }
                Text(24,389,650,95,error ?? (day == null ? "" : day.Log),19,error != null ? new Color(1,.65f,.55f) : Color.white);
                GUI.enabled = enabledBefore;
                DrawMenus();
            }
            finally { GUI.matrix = previous; }
        }
    }
}