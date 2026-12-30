using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NightfallUltra
{
    public static class SaveSystem
    {
        static string SavePath => Path.Combine(Application.persistentDataPath, "nightfall_save_v3.json");
        const string HasSaveKey = "nightfall_has_save_v3";

        public static bool HasSave() => File.Exists(SavePath) || PlayerPrefs.GetInt(HasSaveKey, 0) == 1;

        public static bool Save(GameManager gm)
        {
            try
            {
                var p = gm.player;
                var wSaves = new WeaponSave[p.weapons.Length];
                for (int i = 0; i < p.weapons.Length; i++)
                {
                    wSaves[i] = new WeaponSave
                    {
                        id = p.weapons[i].id,
                        unlocked = p.weapons[i].unlocked,
                        clip = p.weapons[i].clip,
                        reserve = p.weapons[i].reserve
                    };
                }

                var eList = new List<EnemySaveRecord>();
                foreach (var e in gm.enemies)
                {
                    if (e == null) continue;
                    eList.Add(new EnemySaveRecord
                    {
                        id = e.saveId,
                        hp = e.hp,
                        position = e.transform.position,
                        dead = e.IsDead
                    });
                }

                var data = new SaveData
                {
                    saveVersion = "0.3.0",
                    savedAtUtc = DateTime.UtcNow.ToString("u"),
                    playTimeSeconds = gm.playTimeSeconds,
                    objectiveStage = gm.objectives.Stage,
                    enemiesDefeated = gm.enemiesDefeated,
                    playerPos = p.transform.position,
                    playerYaw = p.yaw,
                    playerPitch = p.pitch,
                    hp = p.hp,
                    stamina = p.stamina,
                    flashlightBattery = p.flashlightBattery,
                    flashlightOn = p.flashlightOn,
                    activeWeaponIndex = p.activeWeaponIndex,
                    medkits = gm.inventory.medkits,
                    batteries = gm.inventory.batteries,
                    generatorPowered = gm.generatorPowered,
                    bossDefeated = gm.bossDefeated,
                    bossTriggered = gm.bossTriggered,
                    collectedIds = new List<string>(gm.collectedIds).ToArray(),
                    unlockedDoors = new List<string>(gm.unlockedDoors).ToArray(),
                    solvedPuzzles = new List<string>(gm.solvedPuzzles).ToArray(),
                    readNoteIds = gm.inventory.readNoteIds.ToArray(),
                    keys = gm.inventory.ExportKeysAndFuses(),
                    weapons = wSaves,
                    enemies = eList.ToArray()
                };

                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
                PlayerPrefs.SetInt(HasSaveKey, 1);
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Nightfall Save] Failed: {ex.Message}");
                return false;
            }
        }

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Nightfall Load] Failed: {ex.Message}");
                return null;
            }
        }
    }
}
