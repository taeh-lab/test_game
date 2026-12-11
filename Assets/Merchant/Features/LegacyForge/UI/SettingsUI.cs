using System;
namespace LastForge.Game
{
    public sealed partial class MainUI
    {
        private bool Resume()
        {
            try { day = slot.Continue(); error = null; reviewNight = false; return true; }
            catch (Exception ex) { day = null; error = ex.Message; return false; }
        }
    }
}