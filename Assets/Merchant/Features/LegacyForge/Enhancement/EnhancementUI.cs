using UnityEngine;
namespace LastForge.Game
{
    public sealed partial class MainUI
    {
        private void Station(int x,string title,Color accent)
        {
            Fill(x,146,270,226,new Color(.18f,.19f,.20f));
            Fill(x,146,270,5,accent);
            Text(x+14,168,242,40,title,25,accent);
        }
    }
}