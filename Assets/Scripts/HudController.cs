using UnityEngine;

namespace NightfallUltra
{
    public class HudController : MonoBehaviour
    {
        GameManager gm;
        bool settingsOpen;
        bool controlsOpen;
        bool crouchToggle;
        bool sprintToggle;
        float lookSensitivity = 1.0f;
        bool invertY;

        int moveFingerId = -1;
        int lookFingerId = -1;
        Vector2 stickOrigin;
        Vector2 touchMove;
        Vector2 touchLook;
        bool touchFire;

        Texture2D titleBackdrop;
        Texture2D crosshairTex;
        GUIStyle titleStyle, subStyle, headerStyle, labelStyle, smallStyle, buttonStyle, boxStyle;
        bool stylesReady;

        static readonly string[] QualityNames = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
        static readonly string[] ResLabels = { "60%", "75%", "90%", "100%" };
        static readonly string[] ShadowLabels = { "Off", "22m", "38m", "65m" };
        static readonly string[] TexLabels = { "Eighth", "Quarter", "Half", "Full" };
        static readonly string[] LightLabels = { "1", "2", "4", "8" };
        static readonly string[] AaLabels = { "Off", "2x", "4x" };
        static readonly string[] FxLabels = { "Off", "Low", "Medium", "High" };

        void Start()
        {
            gm = GameManager.Instance;
            lookSensitivity = PlayerPrefs.GetFloat("opt_sens", 1.0f);
            invertY = PlayerPrefs.GetInt("opt_inverty", 0) == 1;
            titleBackdrop = Resources.Load<Texture2D>("UI/TitleBackdrop");
            crosshairTex = Resources.Load<Texture2D>("Sprites/Crosshair");
        }

        void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.95f, 0.90f, 0.88f);
            subStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            subStyle.normal.textColor = new Color(0.85f, 0.30f, 0.25f);
            headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            headerStyle.normal.textColor = Color.white;
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            labelStyle.normal.textColor = new Color(0.92f, 0.93f, 0.95f);
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            smallStyle.normal.textColor = new Color(0.78f, 0.82f, 0.88f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            boxStyle.normal.textColor = Color.white;
        }

        float Scale => Screen.height / 720f;
        float ViewW => Screen.width / Scale;

        Rect[] MobileButtons()
        {
            float w = ViewW;
            float rightEdge = w - 20f;
            return new[]
            {
                new Rect(rightEdge - 140f, 520f, 128f, 128f), // 0 FIRE
                new Rect(rightEdge - 280f, 558f, 120f, 88f),  // 1 AIM
                new Rect(rightEdge - 280f, 456f, 120f, 82f),  // 2 RELOAD
                new Rect(rightEdge - 140f, 405f, 128f, 92f),  // 3 USE
                new Rect(rightEdge - 418f, 566f, 118f, 80f),  // 4 HEAL
                new Rect(rightEdge - 552f, 566f, 118f, 80f),  // 5 SWAP
                new Rect(rightEdge - 122f, 20f, 108f, 64f),   // 6 PAUSE
                new Rect(rightEdge - 242f, 20f, 108f, 64f),   // 7 INV
                new Rect(rightEdge - 362f, 20f, 108f, 64f),   // 8 FLASH
                new Rect(28f, 340f, 108f, 66f),               // 9 SPRINT
                new Rect(28f, 418f, 108f, 66f),               // 10 CROUCH
            };
        }
        static readonly string[] MobileLabels = { "FIRE", "AIM", "RLD", "USE", "HEAL", "SWAP", "PAUSE", "INV", "LAMP", "RUN", "DUCK" };

        void HandleMobileBtn(int idx)
        {
            var p = gm.player;
            switch (idx)
            {
                case 1: p.aiming = !p.aiming; break;
                case 2: p.StartReload(); break;
                case 3: p.Interact(); break;
                case 4: p.Heal(); break;
                case 5: p.SwapWeapon(); break;
                case 6: gm.SetState(GameState.Paused); break;
                case 7: gm.SetState(GameState.Inventory); break;
                case 8: p.ToggleFlashlight(); break;
                case 9: sprintToggle = !sprintToggle; p.sprinting = sprintToggle; break;
                case 10: crouchToggle = !crouchToggle; p.crouching = crouchToggle; break;
            }
        }

        void Update()
        {
            if (gm == null || gm.player == null) return;
            var p = gm.player;
            touchLook = Vector2.zero;
            touchFire = false;

            if (gm.State == GameState.Playing)
            {
                var btns = MobileButtons();
                foreach (var t in Input.touches)
                {
                    Vector2 pos = new Vector2(t.position.x, Screen.height - t.position.y) / Scale;
                    bool began = t.phase == TouchPhase.Began;
                    bool ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                    int hit = -1;
                    for (int i = 0; i < btns.Length; i++)
                        if (btns[i].Contains(pos)) { hit = i; break; }

                    if (began)
                    {
                        if (hit >= 0) HandleMobileBtn(hit);
                        else if (pos.x < ViewW * 0.45f) { moveFingerId = t.fingerId; stickOrigin = pos; }
                        else lookFingerId = t.fingerId;
                    }
                    if (hit == 0 && !ended) touchFire = true;
                    if (t.fingerId == moveFingerId)
                    {
                        Vector2 d = (pos - stickOrigin) / 95f;
                        touchMove = Vector2.ClampMagnitude(new Vector2(d.x, -d.y), 1f);
                        if (ended) { moveFingerId = -1; touchMove = Vector2.zero; }
                    }
                    if (t.fingerId == lookFingerId)
                    {
                        float dy = invertY ? -t.deltaPosition.y : t.deltaPosition.y;
                        touchLook += new Vector2(t.deltaPosition.x, dy) / Scale * (0.20f * lookSensitivity);
                        if (ended) lookFingerId = -1;
                    }
                }
            }

            Vector2 move = touchMove;
            Vector2 look = touchLook;
            bool fire = touchFire;

            if (!Application.isMobilePlatform)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (gm.State == GameState.Playing) gm.SetState(GameState.Paused);
                    else if (gm.State == GameState.Paused || gm.State == GameState.Inventory || gm.State == GameState.NoteReader)
                    { settingsOpen = false; controlsOpen = false; gm.SetState(GameState.Playing); }
                }
                if (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I))
                {
                    if (gm.State == GameState.Playing) gm.SetState(GameState.Inventory);
                    else if (gm.State == GameState.Inventory) gm.SetState(GameState.Playing);
                }

                if (gm.State == GameState.Playing)
                {
                    move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                    float my = invertY ? -Input.GetAxis("Mouse Y") : Input.GetAxis("Mouse Y");
                    look = new Vector2(Input.GetAxis("Mouse X"), my) * (2.2f * lookSensitivity);
                    fire = Input.GetMouseButton(0);
                    p.aiming = Input.GetMouseButton(1);
                    p.sprinting = Input.GetKey(KeyCode.LeftShift);
                    if (Input.GetKeyDown(KeyCode.C)) { crouchToggle = !crouchToggle; p.crouching = crouchToggle; }
                    if (Input.GetKeyDown(KeyCode.R)) p.StartReload();
                    if (Input.GetKeyDown(KeyCode.E)) p.Interact();
                    if (Input.GetKeyDown(KeyCode.H)) p.Heal();
                    if (Input.GetKeyDown(KeyCode.B)) p.UseBattery();
                    if (Input.GetKeyDown(KeyCode.Q)) p.SwapWeapon();
                    if (Input.GetKeyDown(KeyCode.F)) p.ToggleFlashlight();
                    if (Input.GetKeyDown(KeyCode.V)) p.ToggleShoulder();
                }
            }

            p.Tick(move, look, fire);
        }

        void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            EnsureStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            float w = ViewW;

            if (gm == null || gm.player == null) return;

            if (gm.State == GameState.MainMenu) { DrawMainMenu(w); return; }

            DrawGameplayHud(w);

            switch (gm.State)
            {
                case GameState.Paused: DrawPauseMenu(w); break;
                case GameState.Inventory: DrawInventory(w); break;
                case GameState.NoteReader: DrawNoteReader(w); break;
                case GameState.Dead: DrawEndScreen(w, false); break;
                case GameState.Victory: DrawEndScreen(w, true); break;
            }
        }

        void DrawMainMenu(float w)
        {
            if (titleBackdrop != null) GUI.DrawTexture(new Rect(0, 0, w, 720f), titleBackdrop, ScaleMode.ScaleAndCrop);
            Fill(new Rect(0, 0, w, 720f), new Color(0.02f, 0.03f, 0.05f, 0.56f));

            GUI.Label(new Rect(w / 2 - 420, 72, 840, 82), "NIGHTFALL ULTRA", titleStyle);
            GUI.Label(new Rect(w / 2 - 360, 146, 720, 32), "RAVENSHOLLOW  •  v0.3.0  •  ANDROID ARM64", subStyle);

            GUILayout.BeginArea(new Rect(w / 2 - 240, 210, 480, 460));
            if (settingsOpen) DrawSettingsPanel();
            else if (controlsOpen) DrawControlsPanel();
            else
            {
                if (GUILayout.Button("NEW GAME", buttonStyle, GUILayout.Height(52))) gm.StartNewGame();
                if (SaveSystem.HasSave() && GUILayout.Button("CONTINUE", buttonStyle, GUILayout.Height(50))) gm.LoadGame();
                if (GUILayout.Button("GRAPHICS & SETTINGS", buttonStyle, GUILayout.Height(48))) settingsOpen = true;
                if (GUILayout.Button("CONTROLS & CREDITS", buttonStyle, GUILayout.Height(48))) controlsOpen = true;
                if (GUILayout.Button("QUIT", buttonStyle, GUILayout.Height(46))) Application.Quit();
            }
            GUILayout.EndArea();
        }

        void DrawGameplayHud(float w)
        {
            var p = gm.player;

            // Damage flash vignette
            if (p.damageFlashAlpha > 0.01f)
                Fill(new Rect(0, 0, w, 720f), new Color(0.65f, 0.04f, 0.03f, p.damageFlashAlpha * 0.42f));

            // Top-left vitals
            Fill(new Rect(24, 20, 260, 18), new Color(0, 0, 0, 0.72f));
            Fill(new Rect(26, 22, 256f * Mathf.Clamp01(p.hp / p.maxHp), 14), p.hp <= 30f ? new Color(0.95f, 0.14f, 0.10f) : new Color(0.75f, 0.12f, 0.10f));
            Fill(new Rect(24, 42, 200, 8), new Color(0, 0, 0, 0.65f));
            Fill(new Rect(25, 43, 198f * Mathf.Clamp01(p.stamina / p.maxStamina), 6), new Color(0.88f, 0.78f, 0.35f));

            GUI.Label(new Rect(24, 54, 420, 28), $"{p.ActiveWeapon.displayName}   {p.ActiveWeapon.clip} / {p.ActiveWeapon.reserve}{(p.reloading ? "  (RELOADING)" : "")}", labelStyle);
            GUI.Label(new Rect(24, 80, 420, 24), $"MED: {gm.inventory.medkits}   BAT: {gm.inventory.batteries}   LAMP: {(p.flashlightOn ? Mathf.RoundToInt(p.flashlightBattery) + "%" : "OFF")}", smallStyle);

            // Active objective badge
            GUI.Label(new Rect(24, 110, 560, 28), $"OBJ: {gm.objectives.CurrentTitle}", smallStyle);

            // Performance & Thermal overlay (toggleable)
            if (gm.gfxMgr.showPerfOverlay)
            {
                GUI.Label(new Rect(w - 290, 96, 270, 52),
                    $"FPS: {gm.gfxMgr.CurrentFps:F0} ({gm.gfxMgr.SmoothedFrameMs:F1}ms)\nScale: {gm.gfxMgr.DynamicScale * 100f:F0}% | Thermal: {gm.gfxMgr.CurrentThermal}", smallStyle);
            }

            // Boss health bar
            if (gm.activeBoss != null && !gm.activeBoss.IsDead)
            {
                float bw = 480f;
                GUI.Label(new Rect(w / 2 - bw / 2, 18, bw, 28), gm.activeBoss.displayName, subStyle);
                Fill(new Rect(w / 2 - bw / 2, 48, bw, 16), new Color(0, 0, 0, 0.8f));
                Fill(new Rect(w / 2 - bw / 2 + 2, 50, (bw - 4) * Mathf.Clamp01(gm.activeBoss.hp / gm.activeBoss.maxHp), 12), new Color(0.85f, 0.12f, 0.10f));
            }

            // Crosshair + hitmarker
            if (gm.State == GameState.Playing)
            {
                float cs = 26f + p.currentSpreadVisual * 18f;
                if (crosshairTex != null)
                    GUI.DrawTexture(new Rect(w / 2 - cs / 2, 360 - cs / 2, cs, cs), crosshairTex);
                else
                    GUI.Label(new Rect(w / 2 - 8, 344, 24, 30), "+", headerStyle);

                if (p.hitMarkerAlpha > 0.05f)
                {
                    GUI.color = new Color(1f, 0.25f, 0.20f, p.hitMarkerAlpha);
                    GUI.Label(new Rect(w / 2 - 10, 344, 28, 30), "X", headerStyle);
                    GUI.color = Color.white;
                }
            }

            // Contextual interaction prompt
            if (gm.State == GameState.Playing && p.FocusedInteractable != null)
            {
                string prompt = p.FocusedInteractable.GetPrompt(gm.inventory);
                if (!string.IsNullOrEmpty(prompt))
                {
                    Fill(new Rect(w / 2 - 240, 500, 480, 40), new Color(0, 0, 0, 0.65f));
                    GUI.Label(new Rect(w / 2 - 230, 506, 460, 30), prompt, new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter });
                }
            }

            // Toast notification
            if (gm.toastTimer > 0f && !string.IsNullOrEmpty(gm.toastMessage))
            {
                Fill(new Rect(w / 2 - 280, 146, 560, 36), new Color(0.08f, 0.02f, 0.02f, 0.72f));
                GUI.Label(new Rect(w / 2 - 270, 150, 540, 28), gm.toastMessage, new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
            }

            // Mobile touchscreen controls
            if (Application.isMobilePlatform && gm.State == GameState.Playing)
            {
                var btns = MobileButtons();
                for (int i = 0; i < btns.Length; i++)
                    GUI.Box(btns[i], MobileLabels[i], boxStyle);
            }
        }

        void DrawPauseMenu(float w)
        {
            Fill(new Rect(0, 0, w, 720f), new Color(0, 0, 0, 0.68f));
            GUILayout.BeginArea(new Rect(w / 2 - 240, 80, 480, 580));
            GUI.Label(new Rect(0, 0, 480, 44), settingsOpen ? "GRAPHICS & SETTINGS" : "PAUSED", headerStyle);
            GUILayout.Space(50);
            if (settingsOpen) DrawSettingsPanel();
            else
            {
                if (GUILayout.Button("RESUME", buttonStyle, GUILayout.Height(48))) gm.SetState(GameState.Playing);
                if (GUILayout.Button("INVENTORY & NOTES", buttonStyle, GUILayout.Height(46))) gm.SetState(GameState.Inventory);
                if (GUILayout.Button("SAVE GAME", buttonStyle, GUILayout.Height(46))) gm.SaveGame();
                if (SaveSystem.HasSave() && GUILayout.Button("LOAD SAVE", buttonStyle, GUILayout.Height(46))) gm.LoadGame();
                if (GUILayout.Button("SETTINGS", buttonStyle, GUILayout.Height(46))) settingsOpen = true;
                if (GUILayout.Button("RESTART", buttonStyle, GUILayout.Height(46))) gm.RestartGame();
                if (GUILayout.Button("MAIN MENU", buttonStyle, GUILayout.Height(46))) gm.ReturnToMainMenu();
            }
            GUILayout.EndArea();
        }

        void DrawSettingsPanel()
        {
            var g = gm.gfxMgr;
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 4; i++)
                if (GUILayout.Button(QualityNames[i], buttonStyle, GUILayout.Height(40))) g.ApplyPreset((GraphicsTier)i);
            GUILayout.EndHorizontal();

            if (GUILayout.Button($"Resolution: {ResLabels[g.resolutionIdx]}", buttonStyle, GUILayout.Height(36))) { g.resolutionIdx = (g.resolutionIdx + 1) % 4; g.Apply(); }
            if (GUILayout.Button($"Dynamic Resolution: {(g.dynamicResolution ? "ON" : "OFF")}", buttonStyle, GUILayout.Height(36))) { g.dynamicResolution = !g.dynamicResolution; g.Apply(); }
            if (GUILayout.Button($"Thermal Scaling: {(g.thermalAware ? "ON" : "OFF")}", buttonStyle, GUILayout.Height(36))) { g.thermalAware = !g.thermalAware; g.Apply(); }
            if (GUILayout.Button($"Shadows: {ShadowLabels[g.shadowDistIdx]}   |   Effects: {FxLabels[g.effectsIdx]}", buttonStyle, GUILayout.Height(36))) { g.shadowDistIdx = (g.shadowDistIdx + 1) % 4; g.effectsIdx = g.shadowDistIdx; g.Apply(); }
            if (GUILayout.Button($"Textures: {TexLabels[g.textureIdx]}   |   Lights: {LightLabels[g.lightsIdx]}", buttonStyle, GUILayout.Height(36))) { g.textureIdx = (g.textureIdx + 1) % 4; g.lightsIdx = (g.lightsIdx + 1) % 4; g.Apply(); }
            if (GUILayout.Button($"AA: {AaLabels[g.aaIdx]}   |   Target FPS: {(g.fpsIdx == 0 ? 30 : 60)}", buttonStyle, GUILayout.Height(36))) { g.aaIdx = (g.aaIdx + 1) % 3; g.fpsIdx = (g.fpsIdx + 1) % 2; g.Apply(); }
            if (GUILayout.Button($"Perf / Thermal HUD: {(g.showPerfOverlay ? "ON" : "OFF")}", buttonStyle, GUILayout.Height(36))) { g.showPerfOverlay = !g.showPerfOverlay; g.Apply(); }
            if (GUILayout.Button($"Look Sensitivity: {lookSensitivity:F1}x", buttonStyle, GUILayout.Height(36)))
            {
                lookSensitivity = lookSensitivity >= 1.8f ? 0.6f : lookSensitivity + 0.2f;
                PlayerPrefs.SetFloat("opt_sens", lookSensitivity);
            }
            if (GUILayout.Button($"Invert Y: {(invertY ? "ON" : "OFF")}", buttonStyle, GUILayout.Height(36)))
            {
                invertY = !invertY;
                PlayerPrefs.SetInt("opt_inverty", invertY ? 1 : 0);
            }
            if (GUILayout.Button("BACK", buttonStyle, GUILayout.Height(42))) settingsOpen = false;
        }

        void DrawControlsPanel()
        {
            GUILayout.Label("PC / Editor Controls:\nWASD Move • Mouse Look • LMB Fire • RMB Aim\nShift Sprint • C Crouch • R Reload • E Interact\nQ Swap • F Flashlight • H Heal • B Battery • I Inventory • Esc Pause", labelStyle);
            GUILayout.Space(12);
            GUILayout.Label("Mobile Controls:\nLeft Drag: Move • Right Drag: Look\nButtons: FIRE, AIM, RLD, USE, HEAL, SWAP, LAMP, RUN, DUCK, INV, PAUSE", labelStyle);
            GUILayout.Space(14);
            GUILayout.Label("Original Assets: 100% procedural (MIT License).\nNo copyrighted third-party assets used.", smallStyle);
            if (GUILayout.Button("BACK", buttonStyle, GUILayout.Height(44))) controlsOpen = false;
        }

        void DrawInventory(float w)
        {
            Fill(new Rect(0, 0, w, 720f), new Color(0, 0, 0, 0.78f));
            GUILayout.BeginArea(new Rect(w / 2 - 300, 60, 600, 600));
            GUILayout.Label("INVENTORY & FIELD NOTES", headerStyle);
            GUILayout.Label($"Medkits: {gm.inventory.medkits}   |   Batteries: {gm.inventory.batteries}   |   Fuses: {gm.inventory.FuseCount}/2", labelStyle);
            GUILayout.Space(8);
            foreach (var it in gm.inventory.items)
            {
                if (it.category == "Note")
                {
                    if (GUILayout.Button($"[NOTE] {it.title}", buttonStyle, GUILayout.Height(36)))
                    {
                        gm.activeNoteTitle = it.title;
                        gm.activeNoteBody = LoreCatalog.GetBody(it.id);
                        gm.SetState(GameState.NoteReader);
                    }
                }
                else GUILayout.Label($"• [{it.category}] {it.title} x{it.count} — {it.description}", smallStyle);
            }
            GUILayout.Space(12);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("USE MEDKIT", buttonStyle, GUILayout.Height(42))) gm.player.Heal();
            if (GUILayout.Button("USE BATTERY", buttonStyle, GUILayout.Height(42))) gm.player.UseBattery();
            if (GUILayout.Button("CLOSE", buttonStyle, GUILayout.Height(42))) gm.SetState(GameState.Playing);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void DrawNoteReader(float w)
        {
            Fill(new Rect(0, 0, w, 720f), new Color(0, 0, 0, 0.84f));
            GUILayout.BeginArea(new Rect(w / 2 - 300, 120, 600, 480));
            GUILayout.Label(gm.activeNoteTitle, headerStyle);
            GUILayout.Space(12);
            GUILayout.Label(gm.activeNoteBody, labelStyle);
            GUILayout.Space(24);
            if (GUILayout.Button("CLOSE NOTE", buttonStyle, GUILayout.Height(48))) gm.SetState(GameState.Playing);
            GUILayout.EndArea();
        }

        void DrawEndScreen(float w, bool victory)
        {
            Fill(new Rect(0, 0, w, 720f), new Color(0, 0, 0, 0.80f));
            GUI.Label(new Rect(w / 2 - 360, 140, 720, 70), victory ? "YOU ESCAPED RAVENSHOLLOW" : "YOU DIED", titleStyle);
            int mins = Mathf.FloorToInt(gm.playTimeSeconds / 60f);
            int secs = Mathf.FloorToInt(gm.playTimeSeconds % 60f);
            GUI.Label(new Rect(w / 2 - 300, 224, 600, 60), $"Time: {mins:00}:{secs:00}   •   Enemies Defeated: {gm.enemiesDefeated}   •   Notes: {gm.inventory.readNoteIds.Count}", subStyle);
            GUILayout.BeginArea(new Rect(w / 2 - 200, 310, 400, 220));
            if (SaveSystem.HasSave() && GUILayout.Button("LOAD LAST SAVE", buttonStyle, GUILayout.Height(48))) gm.LoadGame();
            if (GUILayout.Button("RESTART", buttonStyle, GUILayout.Height(48))) gm.RestartGame();
            if (GUILayout.Button("MAIN MENU", buttonStyle, GUILayout.Height(48))) gm.ReturnToMainMenu();
            GUILayout.EndArea();
        }
    }
}
