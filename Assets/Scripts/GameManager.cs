using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace NightfallUltra
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.MainMenu;
        public PlayerController player;
        public InventorySystem inventory;
        public ObjectiveManager objectives;
        public AudioManager audioMgr;
        public GraphicsManager gfxMgr;
        public HudController hud;

        public readonly List<EnemyAI> enemies = new List<EnemyAI>();
        public readonly List<Light> villageLamps = new List<Light>();
        public readonly HashSet<string> collectedIds = new HashSet<string>();
        public readonly HashSet<string> unlockedDoors = new HashSet<string>();
        public readonly HashSet<string> solvedPuzzles = new HashSet<string>();

        public ParticleSystem rainSystem;
        public Volume globalVolume;
        public Light moonLight;
        public Light generatorBeacon;
        public GameObject chapelKeyReward;
        public GameObject bossEmblemReward;
        public GameObject escapeGate;
        public EnemyAI activeBoss;

        public bool generatorPowered;
        public bool bossTriggered;
        public bool bossDefeated;
        public int enemiesDefeated;
        public float playTimeSeconds;
        public string toastMessage = "";
        public float toastTimer;
        public string activeNoteTitle = "";
        public string activeNoteBody = "";

        int puzzleStep;
        float lightningFlash;
        Color baseFogColor;
        static bool skipMenuOnReload;
        static bool pendingLoadOnReload;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("NightfallGameManager");
            go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            inventory = gameObject.AddComponent<InventorySystem>();
            objectives = gameObject.AddComponent<ObjectiveManager>();
            audioMgr = gameObject.AddComponent<AudioManager>();
            gfxMgr = gameObject.AddComponent<GraphicsManager>();

            var wb = gameObject.AddComponent<WorldBuilder>();
            var spawn = wb.BuildWorld(this);
            baseFogColor = RenderSettings.fogColor;

            var pObj = new GameObject("Player");
            player = pObj.AddComponent<PlayerController>();
            player.Init(spawn.transform.position, this);

            hud = gameObject.AddComponent<HudController>();

            if (pendingLoadOnReload)
            {
                pendingLoadOnReload = false;
                ApplyPendingSave();
                SetState(GameState.Playing);
            }
            else if (skipMenuOnReload)
            {
                skipMenuOnReload = false;
                SetState(GameState.Playing);
            }
            else
            {
                SetState(GameState.MainMenu);
            }
        }

        public void SetState(GameState newState)
        {
            State = newState;
            Time.timeScale = (newState == GameState.Playing) ? 1f : 0f;
            if (!Application.isMobilePlatform)
            {
                bool locked = newState == GameState.Playing;
                Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !locked;
            }
        }

        public void StartNewGame()
        {
            AudioManager.Instance?.Play2D("sfx_ui_click", 0.7f);
            SetState(GameState.Playing);
            ShowToast("Find the Rusty Key outside the Farmhouse.");
        }

        public void RestartGame()
        {
            skipMenuOnReload = true;
            pendingLoadOnReload = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            skipMenuOnReload = false;
            pendingLoadOnReload = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void SaveGame()
        {
            if (SaveSystem.Save(this)) ShowToast("Game saved.");
            else ShowToast("Save failed.");
        }

        public void LoadGame()
        {
            if (!SaveSystem.HasSave()) { ShowToast("No save found."); return; }
            pendingLoadOnReload = true;
            skipMenuOnReload = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void ApplyPendingSave()
        {
            var data = SaveSystem.Load();
            if (data == null) return;

            playTimeSeconds = data.playTimeSeconds;
            enemiesDefeated = data.enemiesDefeated;
            generatorPowered = data.generatorPowered;
            bossDefeated = data.bossDefeated;
            bossTriggered = data.bossTriggered;
            inventory.Restore(data);

            collectedIds.Clear();
            if (data.collectedIds != null) collectedIds.UnionWith(data.collectedIds);
            unlockedDoors.Clear();
            if (data.unlockedDoors != null) unlockedDoors.UnionWith(data.unlockedDoors);
            solvedPuzzles.Clear();
            if (data.solvedPuzzles != null) solvedPuzzles.UnionWith(data.solvedPuzzles);

            foreach (var it in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            {
                if (collectedIds.Contains(it.id)) { Destroy(it.gameObject); continue; }
                if ((it.kind == InteractKind.LockedDoor || it.kind == InteractKind.EscapeGate) && unlockedDoors.Contains(it.id))
                    it.SetDoorOpen(true);
                if (it.kind == InteractKind.PuzzleSwitch && solvedPuzzles.Contains("chapel_circuit"))
                    it.SetSwitchLit(true);
            }

            if (solvedPuzzles.Contains("chapel_circuit") && chapelKeyReward != null && !collectedIds.Contains("key_iron"))
                chapelKeyReward.SetActive(true);
            if (bossDefeated && bossEmblemReward != null && !collectedIds.Contains("key_emblem"))
                bossEmblemReward.SetActive(true);
            if (generatorPowered) EnergizeVillage();

            player.Teleport(data.playerPos);
            player.yaw = data.playerYaw;
            player.pitch = data.playerPitch;
            player.hp = data.hp;
            player.stamina = data.stamina;
            player.flashlightBattery = data.flashlightBattery;
            player.flashlightOn = data.flashlightOn;
            player.activeWeaponIndex = Mathf.Clamp(data.activeWeaponIndex, 0, player.weapons.Length - 1);

            if (data.weapons != null)
            {
                foreach (var ws in data.weapons)
                {
                    foreach (var w in player.weapons)
                    {
                        if (w.id == ws.id) { w.unlocked = ws.unlocked; w.clip = ws.clip; w.reserve = ws.reserve; }
                    }
                }
            }

            if (data.enemies != null)
            {
                foreach (var er in data.enemies)
                {
                    var match = enemies.Find(x => x != null && x.saveId == er.id);
                    if (match != null) match.RestoreState(er.hp, er.position, er.dead);
                }
            }

            objectives.Recalculate(inventory, solvedPuzzles.Contains("chapel_circuit"), generatorPowered, bossDefeated);
            ShowToast("Save loaded.");
        }

        public void InteractWith(Interactable it)
        {
            if (it == null) return;
            switch (it.kind)
            {
                case InteractKind.PickupKey:
                    inventory.AddKey(it.requiredKeyId, it.label, "Recovered key item.");
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.85f);
                    ShowToast($"Picked up {it.label}");
                    break;
                case InteractKind.PickupFuse:
                    inventory.AddFuse(it.requiredKeyId, it.label, "High-voltage cartridge fuse.");
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.85f);
                    ShowToast($"Collected {it.label} ({inventory.FuseCount}/2)");
                    break;
                case InteractKind.PickupMedkit:
                    inventory.medkits += it.amount;
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.8f);
                    ShowToast($"Medkit collected (x{inventory.medkits})");
                    break;
                case InteractKind.PickupBattery:
                    inventory.batteries += it.amount;
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.8f);
                    ShowToast($"Battery cell collected (x{inventory.batteries})");
                    break;
                case InteractKind.PickupAmmo:
                    foreach (var w in player.weapons) w.reserve += (w.id == "shotgun" ? Mathf.Max(4, it.amount / 3) : it.amount);
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.8f);
                    ShowToast("Ammo restocked.");
                    break;
                case InteractKind.PickupWeapon:
                    for (int i = 0; i < player.weapons.Length; i++)
                    {
                        if (player.weapons[i].id == it.weaponId)
                        {
                            player.weapons[i].unlocked = true;
                            player.activeWeaponIndex = i;
                        }
                    }
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.9f, 0.92f);
                    ShowToast($"Equipped {it.label}!");
                    break;
                case InteractKind.LoreNote:
                    activeNoteTitle = LoreCatalog.GetTitle(it.noteId);
                    activeNoteBody = LoreCatalog.GetBody(it.noteId);
                    inventory.AddNote(it.noteId, activeNoteTitle, activeNoteBody);
                    AudioManager.Instance?.Play2D("sfx_ui_click", 0.7f);
                    SetState(GameState.NoteReader);
                    break;
                case InteractKind.SupplyCrate:
                    inventory.medkits++;
                    player.weapons[0].reserve += 12;
                    collectedIds.Add(it.id);
                    Destroy(it.gameObject);
                    AudioManager.Instance?.Play2D("sfx_pickup", 0.85f);
                    ShowToast("Found Medkit & 12 rounds in crate!");
                    break;
                case InteractKind.LockedDoor:
                case InteractKind.EscapeGate:
                    if (it.isOpen) return;
                    if (string.IsNullOrEmpty(it.requiredKeyId) || inventory.HasKey(it.requiredKeyId))
                    {
                        it.SetDoorOpen(true);
                        unlockedDoors.Add(it.id);
                        AudioManager.Instance?.Play3D("sfx_door_open", it.transform.position, 0.9f);
                        ShowToast($"{it.label} unlocked.");
                    }
                    else
                    {
                        AudioManager.Instance?.Play3D("sfx_door_locked", it.transform.position, 0.8f);
                        ShowToast($"Locked — requires {it.requiredKeyId.Replace("_", " ").ToUpperInvariant()}");
                    }
                    break;
                case InteractKind.PuzzleSwitch:
                    HandlePuzzleSwitch(it);
                    break;
                case InteractKind.Generator:
                    if (generatorPowered) return;
                    if (inventory.FuseCount < 2)
                    {
                        AudioManager.Instance?.Play2D("sfx_door_locked", 0.7f);
                        ShowToast($"Need both fuses ({inventory.FuseCount}/2).");
                        return;
                    }
                    generatorPowered = true;
                    EnergizeVillage();
                    AudioManager.Instance?.Play2D("sfx_power_on", 0.95f);
                    ShowToast("POWER RESTORED! The Iron Warden awakens in the North Courtyard!");
                    var warden = enemies.Find(e => e != null && e.IsBoss && !e.IsDead);
                    if (warden != null) TriggerBossEncounter(warden);
                    break;
            }
            objectives.Recalculate(inventory, solvedPuzzles.Contains("chapel_circuit"), generatorPowered, bossDefeated);
        }

        void HandlePuzzleSwitch(Interactable sw)
        {
            if (solvedPuzzles.Contains("chapel_circuit") || sw.isSolved) return;
            if (sw.puzzleOrder == puzzleStep + 1)
            {
                puzzleStep++;
                sw.SetSwitchLit(true);
                AudioManager.Instance?.Play2D("sfx_puzzle_ok", 0.8f, 0.95f + puzzleStep * 0.12f);
                if (puzzleStep >= 3)
                {
                    solvedPuzzles.Add("chapel_circuit");
                    if (chapelKeyReward != null) chapelKeyReward.SetActive(true);
                    ShowToast("Circuit sealed! Iron Crypt Key unlocked on the Altar.");
                }
                else ShowToast($"Breaker {puzzleStep}/3 engaged.");
            }
            else
            {
                puzzleStep = 0;
                foreach (var other in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
                    if (other.kind == InteractKind.PuzzleSwitch) other.SetSwitchLit(false);
                AudioManager.Instance?.Play2D("sfx_puzzle_fail", 0.85f);
                ShowToast("Wrong sequence! Check the Chapel note (Amber -> Crimson -> Cobalt).");
            }
        }

        void EnergizeVillage()
        {
            if (generatorBeacon != null) generatorBeacon.color = new Color(0.2f, 1f, 0.45f);
            foreach (var l in villageLamps) if (l != null) l.intensity = 13.5f;
        }

        public void TriggerBossEncounter(EnemyAI boss)
        {
            if (boss == null || boss.IsDead) return;
            bossTriggered = true;
            activeBoss = boss;
            boss.ForceAggro(player.transform.position);
            ShowToast("BOSS: THE IRON WARDEN!");
        }

        public void OnEnemyDefeated(EnemyAI enemy)
        {
            enemiesDefeated++;
            if (enemy.IsBoss)
            {
                bossDefeated = true;
                activeBoss = null;
                SetStormMood(enraged: false);
                if (bossEmblemReward != null)
                {
                    bossEmblemReward.transform.position = enemy.transform.position + Vector3.up * 0.8f;
                    bossEmblemReward.SetActive(true);
                }
                ShowToast("WARDEN DEFEATED! Collect the Gate Emblem!");
                objectives.Recalculate(inventory, solvedPuzzles.Contains("chapel_circuit"), generatorPowered, true);
            }
        }

        public void OnPlayerDied()
        {
            SetState(GameState.Dead);
            ShowToast("YOU DID NOT SURVIVE");
        }

        public void TriggerLightningFlash() => lightningFlash = 1f;

        public void SetStormMood(bool enraged)
        {
            RenderSettings.fogColor = enraged ? new Color(0.11f, 0.03f, 0.03f) : baseFogColor;
            RenderSettings.fogDensity = enraged ? 0.044f : 0.036f;
        }

        public void ShowToast(string msg)
        {
            toastMessage = msg;
            toastTimer = 4.2f;
        }

        void Update()
        {
            if (State == GameState.Playing)
            {
                playTimeSeconds += Time.deltaTime;
                // Escape trigger once north gate is unlocked and player passes north edge
                if (unlockedDoors.Contains("door_escape") && player.transform.position.z > 24.5f && bossDefeated)
                {
                    SetState(GameState.Victory);
                }
            }
            if (toastTimer > 0f) toastTimer -= Time.unscaledDeltaTime;

            if (lightningFlash > 0f)
            {
                lightningFlash = Mathf.MoveTowards(lightningFlash, 0f, Time.unscaledDeltaTime * 2.2f);
                if (moonLight != null) moonLight.intensity = 0.52f + lightningFlash * 2.8f;
            }
        }
    }
}
