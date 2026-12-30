using System;
using UnityEngine;

namespace NightfallUltra
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Inventory,
        NoteReader,
        Settings,
        Dead,
        Victory
    }

    public enum EnemyKind
    {
        Walker,
        Runner,
        Brute,
        WardenBoss
    }

    public enum EnemyState
    {
        Patrol,
        Investigate,
        Chase,
        Windup,
        Charge,
        Stagger,
        Dead
    }

    public enum InteractKind
    {
        PickupWeapon,
        PickupAmmo,
        PickupMedkit,
        PickupBattery,
        PickupKey,
        PickupFuse,
        LoreNote,
        LockedDoor,
        PuzzleSwitch,
        Generator,
        SupplyCrate,
        EscapeGate
    }

    public enum GraphicsTier
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    public enum ThermalLevel
    {
        Nominal = 0,
        Moderate = 1,
        Severe = 2,
        Critical = 3
    }

    [Serializable]
    public class WeaponData
    {
        public string id;
        public string displayName;
        public bool unlocked;
        public int clip;
        public int clipSize;
        public int reserve;
        public int pellets;
        public float damage;
        public float fireDelay;
        public float reloadTime;
        public float spread;
        public float recoilKick;
        public float range;
        public float noiseRadius;
        public string fireSfx;
    }

    [Serializable]
    public class InventoryItem
    {
        public string id;
        public string title;
        public string description;
        public string category; // Key, Quest, Consumable, Note
        public int count;
    }

    [Serializable]
    public class EnemySaveRecord
    {
        public string id;
        public float hp;
        public Vector3 position;
        public bool dead;
    }

    [Serializable]
    public class SaveData
    {
        public string saveVersion = "0.3.0";
        public string savedAtUtc;
        public float playTimeSeconds;
        public int objectiveStage;
        public int enemiesDefeated;
        public Vector3 playerPos;
        public float playerYaw;
        public float playerPitch;
        public float hp;
        public float stamina;
        public float flashlightBattery;
        public bool flashlightOn;
        public int activeWeaponIndex;
        public int medkits;
        public int batteries;
        public bool generatorPowered;
        public bool bossDefeated;
        public bool bossTriggered;
        public string[] collectedIds;
        public string[] unlockedDoors;
        public string[] solvedPuzzles;
        public string[] readNoteIds;
        public string[] keys;
        public WeaponSave[] weapons;
        public EnemySaveRecord[] enemies;
    }

    [Serializable]
    public class WeaponSave
    {
        public string id;
        public bool unlocked;
        public int clip;
        public int reserve;
    }
}
