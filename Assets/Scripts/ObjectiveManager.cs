using UnityEngine;

namespace NightfallUltra
{
    public class ObjectiveManager : MonoBehaviour
    {
        public int Stage { get; private set; }

        public string CurrentTitle => Stage switch
        {
            0 => "Explore Ravenshollow & find the Rusty Key (Farmhouse)",
            1 => "Enter the Chapel & solve the 3-Switch Circuit Puzzle",
            2 => "Find Fuse A (Substation) & Fuse B (Crypt Cellar)",
            3 => "Restore power at the Main Generator",
            4 => "Defeat the Iron Warden & claim the Gate Emblem",
            5 => "Unlock the North Escape Gate",
            _ => "Escape Ravenshollow"
        };

        public void SetStage(int stage)
        {
            if (stage <= Stage && stage != 0) return;
            Stage = stage;
        }

        public void ForceStage(int stage) => Stage = Mathf.Clamp(stage, 0, 5);

        public void Recalculate(InventorySystem inv, bool puzzleSolved, bool generatorOn, bool bossDead)
        {
            if (bossDead) Stage = 5;
            else if (generatorOn) Stage = 4;
            else if (inv.FuseCount >= 2) Stage = 3;
            else if (puzzleSolved || inv.HasKey("iron_key")) Stage = 2;
            else if (inv.HasKey("rusty_key")) Stage = 1;
            else Stage = 0;
        }
    }
}
