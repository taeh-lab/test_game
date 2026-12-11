using System;

namespace LastForge.Foundation
{
    public sealed class InventoryManager
    {
        public int Gold { get; }
        public int Food { get; private set; }
        public bool HasSword { get; private set; }

        public InventoryManager(int gold = 10, int food = 0, bool hasSword = false)
        {
            if (gold < 0 || food < 0) throw new ArgumentOutOfRangeException();
            Gold = gold;
            Food = food;
            HasSword = hasSword;
        }

        public void AddFood() { Food = checked(Food + 1); }
        public bool UseFood()
        {
            if (Food == 0) return false;
            Food--;
            return true;
        }

        public void SetSword(bool equipped) { HasSword = equipped; }
    }
}