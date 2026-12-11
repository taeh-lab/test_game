using UnityEngine;
namespace LastForge.Game
{
    public sealed partial class MainUI
    {
        private void DrawPanel()
        {
            Fill(24,150,851,225,new Color(.18f,.19f,.20f));
            if (page == Page.Records)
            {
                Text(40,166,820,40,$"강화 성공 {day.Successes}회    파괴 {day.Breaks}회    최고 +{day.Best}    현재 공격력 {day.Attack}",22,Brass);
                Text(40,232,800,32,"영구 보관 유물",18,Color.white);
                for (int i=0; i<ArtifactData.Prices.Count; i++)
                    Text(40+i*205,283,199,65,ArtifactData.RelicNames[i]+"\n"+(day.Owns(i) ? "보유" : "미보유"),18,Color.white);
            }
            else if (page == Page.Jobs)
            {
                Text(40,160,760,40,"검 없이 가능한 의뢰 · 종류별 하루 한 번",20,Brass);
                for (int i=0; i<ArtifactData.Rewards.Count; i++)
                {
                    int id=i;
                    string reward=day.Completed(id) ? "오늘 완료" : $"+{ArtifactData.Rewards[id]}G";
                    if (Button(40,213+i*50,820,ArtifactData.JobNames[id]+"   "+reward,!day.Completed(id)))
                        Act(()=>day.CompleteJob(id));
                }
            }
            else
            {
                for (int i=0; i<ArtifactData.Prices.Count; i++)
                {
                    int id=i;
                    bool owned=day.Owns(id);
                    Text(40,167+i*51,510,44,ArtifactData.RelicNames[id]+"   "+ArtifactData.Effects[id],19,Color.white);
                    if (Button(552,157+i*51,307,owned ? "보유 중" : $"구매  {ArtifactData.Prices[id]}G",!owned && day.Gold>=ArtifactData.Prices[id]))
                        Act(()=>day.Purchase(id));
                }
            }
        }
    }
}