using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class Hud : MonoBehaviour {
    [System.Serializable] class Save {
        public Vector3 pos; public float hp; public int meds, c0, r0, c1, r1; public bool fuse, door;
        public string[] taken; public float[] enemyHp; public Vector3[] enemyPos;
    }
    // res, shadow, texture, lights, effects, aa, fps : option index per setting
    static bool started, pending; bool title, settings, loading; int[] v = new int[9]; bool menu, dyn = true; float ft = .016f, dynTimer, dynMul = 1;
    int moveId = -1, lookId = -1; Vector2 origin, move;
    static readonly string[] names = { "Resolution", "Shadows", "Textures", "Lights", "Fog", "AA", "FPS", "Shadow resolution", "Effects" };
    static readonly string[][] opts = {
        new[] { "60%", "75%", "90%", "100%" }, new[] { "Off", "20m", "35m", "60m" }, new[] { "Eighth", "Quarter", "Half", "Full" },
        new[] { "1", "2", "4", "8" }, new[] { "Off", "On" }, new[] { "Off", "2x", "4x" }, new[] { "30", "60" }, new[] { "512", "1024", "2048", "4096" }, new[] { "Off", "Low", "Medium", "High" } };
    static readonly int[][] presets = {
        new[] { 0, 0, 1, 0, 1, 0, 0, 0, 0 }, new[] { 1, 1, 2, 1, 1, 1, 1, 1, 1 },
        new[] { 2, 2, 3, 2, 1, 1, 1, 2, 2 }, new[] { 3, 3, 3, 3, 1, 2, 1, 3, 3 } };
    static readonly float[] scales = { .6f, .75f, .9f, 1f }, shadows = { 0, 20, 35, 60 };
    UniversalRenderPipelineAsset Urp => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

    void Start() { for (int i = 0; i < 9; i++) v[i] = PlayerPrefs.GetInt("h" + i, presets[2][i]); Apply();
        if (!started) { title = menu = true; Time.timeScale = 0; }
    }
    System.Collections.IEnumerator Reload(bool load) {
        loading = true; started = true;
        yield return new WaitForSecondsRealtime(.3f);
        pending = load; SceneManager.LoadScene(0);
    }
    void Apply() {
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = v[6] == 0 ? 30 : 60;
        QualitySettings.globalTextureMipmapLimit = 3 - v[2];
        RenderSettings.fog = v[4] == 1;
        if (Urp) {
            Urp.renderScale = scales[v[0]] * dynMul; Urp.shadowDistance = shadows[v[1]];
            Urp.maxAdditionalLightsCount = 1 << v[3]; Urp.msaaSampleCount = 1 << v[5];
        }
        var g = Game.I; int fx = v[8];
        g.volume.enabled = fx > 0;
        var em = g.rain.emission; em.rateOverTime = new[] { 0, 400, 1200, 2500 }[fx];
        foreach (var f in Resources.FindObjectsOfTypeAll<ScriptableRendererFeature>()) if (f.name == "SSAO") f.SetActive(fx >= 2);
        if (Urp) Urp.mainLightShadowmapResolution = Urp.additionalLightsShadowmapResolution = 512 << v[7];
        for (int i = 0; i < 9; i++) PlayerPrefs.SetInt("h" + i, v[i]);
    }

    static Rect Btn(int i) {
        switch (i) {
            case 0: return new Rect(1100, 520, 150, 150);  // fire
            case 1: return new Rect(940, 580, 130, 100);   // aim
            case 2: return new Rect(940, 460, 130, 100);   // reload
            case 3: return new Rect(1120, 390, 130, 100);  // use
            case 4: return new Rect(780, 600, 130, 90);    // heal
            case 5: return new Rect(620, 600, 130, 90);    // swap
            default: return new Rect(1150, 20, 110, 70);   // menu
        }
    }
    static readonly string[] labels = { "FIRE", "AIM", "RELOAD", "USE", "HEAL", "SWAP", "MENU" };
    static float Scale => Screen.height / 720f;
    // buttons on the right stay anchored to the right edge on wide screens
    static Rect Placed(int i) { var r = Btn(i); r.x += Screen.width / Scale - 1280; return r; }
    void Press(int i) {
        var p = Game.I.player;
        if (i == 1) p.aiming = !p.aiming; if (i == 2) p.Reload(); if (i == 3) p.Interact();
        if (i == 4) p.Heal(); if (i == 5) p.Swap(); if (i == 6) { menu = true; Time.timeScale = 0; }
    }

    void Update() {
        var p = Game.I.player; Vector2 look = Vector2.zero; bool fire = false;
        ft = Mathf.Lerp(ft, Time.unscaledDeltaTime, .05f); dynTimer += Time.unscaledDeltaTime;
        if (dyn && dynTimer > 2) {
            float goal = v[6] == 0 ? 1f / 30 : 1f / 60, old = dynMul; dynTimer = 0;
            dynMul = Mathf.Clamp(dynMul + (ft > goal * 1.1f ? -.05f : .05f), .7f, 1);
            if (old != dynMul) Apply();
        }
        if (!menu) foreach (var t in Input.touches) {
            var pos = new Vector2(t.position.x, Screen.height - t.position.y) / Scale;
            bool began = t.phase == TouchPhase.Began, ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            int b = -1; for (int i = 0; i < 7; i++) if (Placed(i).Contains(pos)) b = i;
            if (began) {
                if (b >= 0) Press(b);
                else if (pos.x < Screen.width / Scale / 2) { moveId = t.fingerId; origin = pos; }
                else lookId = t.fingerId;
            }
            if (b == 0 && !ended) fire = true;
            if (t.fingerId == moveId) { var d = (pos - origin) / 100; move = Vector2.ClampMagnitude(new Vector2(d.x, -d.y), 1); if (ended) { moveId = -1; move = Vector2.zero; } }
            if (t.fingerId == lookId) { look += t.deltaPosition / Scale * .18f; if (ended) lookId = -1; }
        }
        var m = move;
        if (!Application.isMobilePlatform && !menu) {   // editor controls
            m = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2;
            fire = !menu && Input.GetMouseButton(0); p.aiming = Input.GetMouseButton(1);
            KeyCode[] k = { KeyCode.R, KeyCode.E, KeyCode.H, KeyCode.Q, KeyCode.Escape };
            for (int i = 0; i < 5; i++) if (Input.GetKeyDown(k[i])) Press(i + 2);
        }
        p.Tick(m, look, fire);
    }

    static bool B(string t) => GUILayout.Button(t, GUILayout.Height(42));
    static void Fill(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white; }
    void OnGUI() {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        var g = Game.I; var p = g.player; float w = Screen.width / Scale;
        GUI.skin.label.fontSize = GUI.skin.button.fontSize = GUI.skin.box.fontSize = 24;
        if (loading) { Fill(new Rect(0, 0, w, 720), Color.black); GUI.Label(new Rect(w / 2 - 60, 340, 200, 40), "Loading..."); return; }
        if (!title) {
            Fill(new Rect(30, 20, 300, 16), new Color(0, 0, 0, .7f));
            Fill(new Rect(30, 20, 3 * Mathf.Max(0, p.hp), 16), new Color(.7f, .08f, .05f));
            GUI.Label(new Rect(30, 42, 900, 40), $"{p.W.name} {p.W.clip}/{p.W.reserve}   Medkits {p.medkits}{(p.reloading ? "   Reloading..." : "")}");
            GUI.Label(new Rect(30, 80, 900, 40), p.hp <= 0 ? "YOU DIED - open MENU to load or restart" : g.msg);
            GUI.Label(new Rect(w / 2 - 6, 340, 30, 40), "+");
            if (Application.isMobilePlatform) for (int i = 0; i < 7; i++) GUI.Box(Placed(i), labels[i]);
        }
        if (!menu) return;
        Fill(new Rect(0, 0, w, 720), new Color(0, 0, 0, title ? .75f : .5f));
        GUILayout.BeginArea(new Rect(w / 2 - 260, 20, 520, 690));
        GUILayout.Label(title ? "NIGHTFALL ULTRA" : "PAUSED");
        if (settings) {
            GUILayout.BeginHorizontal();
            string[] q = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            for (int i = 0; i < 4; i++) if (B(q[i])) { v = (int[])presets[i].Clone(); Apply(); }
            GUILayout.EndHorizontal();
            for (int i = 0; i < 9; i++) if (B($"{names[i]}: {opts[i][v[i]]}")) { v[i] = (v[i] + 1) % opts[i].Length; Apply(); }
            if (B("Dynamic resolution: " + (dyn ? "On" : "Off"))) { dyn = !dyn; dynMul = 1; Apply(); }
            if (B("Back")) settings = false;
        } else {
            if (B(title ? "New Game" : "Resume")) { title = menu = false; started = true; Time.timeScale = 1; }
            if (!title && p.hp > 0 && B("Save")) Store();
            if (PlayerPrefs.HasKey("save") && B(title ? "Continue" : "Load")) Load();
            if (!title && B("Restart")) StartCoroutine(Reload(false));
            if (B("Settings")) settings = true;
        }
        GUILayout.EndArea();
    }

    void Store() {
        var g = Game.I; var p = g.player;
        var s = new Save { pos = p.transform.position, hp = p.hp, meds = p.medkits, fuse = p.hasFuse, door = g.DoorOpen,
            c0 = p.weapons[0].clip, r0 = p.weapons[0].reserve, c1 = p.weapons[1].clip, r1 = p.weapons[1].reserve,
            taken = new System.Collections.Generic.List<string>(g.taken).ToArray(),
            enemyHp = g.enemies.ConvertAll(e => e.hp).ToArray(), enemyPos = g.enemies.ConvertAll(e => e.transform.position).ToArray() };
        PlayerPrefs.SetString("save", JsonUtility.ToJson(s)); PlayerPrefs.Save(); g.msg = "Saved.";
    }
    void Load() {
        if (!PlayerPrefs.HasKey("save")) return;
        StartCoroutine(Reload(true));
    }
    void LateUpdate() {
        if (!pending || loading) return;
        pending = false;
        var s = JsonUtility.FromJson<Save>(PlayerPrefs.GetString("save")); var g = Game.I; var p = g.player;
        p.Teleport(s.pos); p.hp = s.hp; p.medkits = s.meds; p.hasFuse = s.fuse;
        p.weapons[0].clip = s.c0; p.weapons[0].reserve = s.r0; p.weapons[1].clip = s.c1; p.weapons[1].reserve = s.r1;
        foreach (var it in FindObjectsByType<Interactable>(FindObjectsSortMode.None))
            if (System.Array.IndexOf(s.taken, it.id) >= 0) Destroy(it.gameObject);
        g.taken.UnionWith(s.taken); if (s.door) g.OpenDoor();
        for (int i = 0; i < g.enemies.Count && i < s.enemyPos.Length; i++) g.enemies[i].Restore(s.enemyHp[i], s.enemyPos[i]);
    }
}
