using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using System.Collections.Generic;

public class Game : MonoBehaviour {
    public static Game I;
    public Player player;
    public string msg = "Find the fuse. Restore the gate.";
    public readonly List<Enemy> enemies = new List<Enemy>();
    public readonly HashSet<string> taken = new HashSet<string>();
    GameObject door; Material baseMat; public ParticleSystem rain; public Volume volume;

    [RuntimeInitializeOnLoadMethod]
    static void Boot() {
        new GameObject("Game").AddComponent<Game>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => new GameObject("Game").AddComponent<Game>();
    }

    void Awake() {
        I = this; Time.timeScale = 1;
        baseMat = Resources.Load<Material>("Base");
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .045f; RenderSettings.fogColor = new Color(.04f, .05f, .07f);
        RenderSettings.ambientLight = new Color(.08f, .09f, .12f);
        var moon = new GameObject("Moon").AddComponent<Light>();
        moon.type = LightType.Directional; moon.intensity = .35f; moon.color = new Color(.5f, .6f, 1f);
        moon.shadows = LightShadows.Soft; moon.transform.rotation = Quaternion.Euler(45, 30, 0);

        Box("Floor", new Vector3(0, -.5f, 0), new Vector3(30, 1, 60), default, mat: "Concrete");
        var wall = new Color(.3f, .25f, .22f);
        foreach (int s in new[] { -1, 1 }) {
            Box("Side", new Vector3(15 * s, 2, 0), new Vector3(1, 4, 60), wall, mat: "Brick");
            Box("End", new Vector3(0, 2, 30 * s), new Vector3(30, 4, 1), wall, mat: "Brick");
            Box("Gate", new Vector3(8.5f * s, 2, 18), new Vector3(13, 4, 1), wall, mat: "Brick");
        }
        var rng = new System.Random(7);
        for (int i = 0; i < 28; i++)
            Box("Debris", new Vector3(rng.Next(-12, 13), .6f, rng.Next(-18, 15)),
                new Vector3(1 + rng.Next(3), 1.2f, 1), default, mat: "Wood");
        for (int z = -24; z <= 24; z += 12) {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.position = new Vector3(z % 24 == 0 ? -8 : 8, 3.5f, z);
            l.color = new Color(1f, .55f, .25f); l.range = 12; l.intensity = 8;
            l.gameObject.AddComponent<Flicker>();
        }
        Scenery(rng);
        gameObject.AddComponent<NavMeshSurface>().BuildNavMesh();   // bake before actors and door

        door = Box("Door", new Vector3(0, 2, 18), new Vector3(4, 4, .6f), new Color(.35f, .05f, .05f));
        var block = door.AddComponent<NavMeshObstacle>();   // stops enemies walking through the closed gate
        block.shape = NavMeshObstacleShape.Box; block.size = Vector3.one; block.carving = true;
        player = new GameObject("Player").AddComponent<Player>();
        player.Init(new Vector3(0, .1f, -26));
        Pickup("fuse", new Vector3(-11, .5f, 12), Color.yellow);
        Pickup("ammo1", new Vector3(10, .5f, -10), Color.green);
        Pickup("med1", new Vector3(-10, .5f, -6), Color.white);
        Pickup("panel", new Vector3(3, 1.2f, 17.2f), Color.cyan);
        foreach (var p in new[] { new Vector3(-8, 0, -2), new Vector3(9, 0, 6), new Vector3(-4, 0, 14) })
            enemies.Add(Enemy.Spawn(p, this, p.x > 0 ? Enemy.Kind.Runner : Enemy.Kind.Walker));
        enemies.Add(Enemy.Spawn(new Vector3(0, 0, 25), this, Enemy.Kind.Brute));
        volume = gameObject.AddComponent<Volume>(); volume.sharedProfile = Resources.Load<VolumeProfile>("Look");
        Atmosphere();
        gameObject.AddComponent<Hud>();
    }

    public GameObject Box(string n, Vector3 p, Vector3 s, Color c, float smooth = .15f, string mat = null) {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n; g.transform.position = p; g.transform.localScale = s;
        if (mat == null) Paint(g, c, smooth);
        else {
            var m = new Material(Resources.Load<Material>(mat));
            var tile = s.y > 1.5f ? new Vector2(Mathf.Max(s.x, s.z), s.y) : new Vector2(s.x, s.z);
            m.SetTextureScale("_BaseMap", tile / 3);
            g.GetComponent<Renderer>().material = m;
        }
        return g;
    }
    public void Paint(GameObject g, Color c, float smooth = .15f) {
        var m = new Material(baseMat);
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
        g.GetComponent<Renderer>().material = m;
    }
    GameObject Prop(PrimitiveType t, Vector3 p, Vector3 s, Vector3 rot, string mat) {
        var g = GameObject.CreatePrimitive(t);
        DestroyImmediate(g.GetComponent<Collider>());   // decoration only, kept out of the navmesh
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(rot)); g.transform.localScale = s;
        g.GetComponent<Renderer>().material = Resources.Load<Material>(mat);
        return g;
    }
    void Scenery(System.Random r) {
        var cube = PrimitiveType.Cube; var cyl = PrimitiveType.Cylinder;
        for (int z = -27; z <= 27; z += 6) foreach (int side in new[] { -1, 1 }) {
            float x = 14.3f * side;
            Prop(cube, new Vector3(x, 2.5f, z), new Vector3(.5f, 5, .7f), Vector3.zero, "Concrete");   // pillar
            Prop(cube, new Vector3(x, 4.2f, z + 3), new Vector3(.6f, .35f, 6), new Vector3(r.Next(-3, 4), 0, 0), "Concrete");
            foreach (float y in new[] { 1.2f, 2.8f })   // window frame
                Prop(cube, new Vector3(x + .15f * side, y, z + 3), new Vector3(.15f, .12f, 2), Vector3.zero, "Wood");
            foreach (float dz in new[] { 2f, 3f, 4f })
                Prop(cube, new Vector3(x + .15f * side, 2, z + dz), new Vector3(.12f, 1.6f, .1f), Vector3.zero, "Wood");
        }
        for (int i = 0; i < 220; i++)   // rubble
            Prop(cube, new Vector3(r.Next(-135, 136) / 10f, .05f, r.Next(-290, 291) / 10f), Vector3.one * (r.Next(5, 28) / 100f),
                new Vector3(r.Next(360), r.Next(360), r.Next(360)), i % 2 == 0 ? "Brick" : "Concrete");
        for (int i = 0; i < 14; i++)   // puddles
            Prop(cyl, new Vector3(r.Next(-12, 13), .005f, r.Next(-28, 28)), new Vector3(r.Next(1, 4), .004f, r.Next(1, 3)), Vector3.zero, "Wet");
        for (int i = 0; i < 10; i++) {   // dead trees
            var at = new Vector3(i % 2 == 0 ? -12.8f : 12.8f, 2, -26 + i * 5.5f);
            Prop(cyl, at, new Vector3(.3f, 2, .3f), Vector3.zero, "Wood");
            for (int b = 0; b < 5; b++) {
                var q = Quaternion.Euler(0, r.Next(360), r.Next(25, 70));
                Prop(cyl, at + Vector3.up * (b * .35f) + q * Vector3.up * .8f, new Vector3(.08f, .8f, .08f), q.eulerAngles, "Wood");
            }
        }
    }
    void Atmosphere() {
        QualitySettings.realtimeReflectionProbes = true;
        var probe = new GameObject("Probe").AddComponent<ReflectionProbe>();
        probe.transform.position = new Vector3(0, 2.5f, 0); probe.size = new Vector3(30, 10, 60); probe.boxProjection = true;
        probe.mode = ReflectionProbeMode.Realtime; probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting; probe.RenderProbe();
        var o = new GameObject("Rain"); o.transform.position = new Vector3(0, 10, 0);
        rain = o.AddComponent<ParticleSystem>();
        var main = rain.main; main.startSpeed = 0; main.startLifetime = .75f; main.startSize = .015f; main.maxParticles = 2000;
        var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(30, 1, 60);
        var v = rain.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = 0f; v.y = -14f; v.z = 0f;
        var pr = o.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.lengthScale = 25;
        pr.material = Resources.Load<Material>("Rain");
    }
    void Pickup(string id, Vector3 p, Color c) {
        var g = Box(id, p, Vector3.one * .6f, c);
        g.AddComponent<Interactable>().id = id;
    }
    public void Use(Interactable it) {
        var p = player;
        if (it.id == "panel") {
            if (!p.hasFuse) { msg = "The panel needs a fuse."; return; }
            OpenDoor(); msg = "Power restored. Get through the gate!"; return;
        }
        if (it.id == "fuse") { p.hasFuse = true; msg = "Fuse collected."; }
        if (it.id == "ammo1") { p.weapons[0].reserve += 24; p.weapons[1].reserve += 8; msg = "Ammo collected."; }
        if (it.id == "med1") { p.medkits++; msg = "Medkit collected."; }
        taken.Add(it.id); Destroy(it.gameObject);
    }
    public void OpenDoor() { door.SetActive(false); }
    public bool DoorOpen => !door.activeSelf;
    void Update() {
        if (player.hp > 0 && DoorOpen && player.transform.position.z > 24) { msg = "YOU ESCAPED"; Time.timeScale = 0; }
    }
}

public class Interactable : MonoBehaviour { public string id; }

public class Flicker : MonoBehaviour {
    Light l; float b;
    void Start() { l = GetComponent<Light>(); b = l.intensity; }
    void Update() { l.intensity = b * (.7f + .3f * Mathf.PerlinNoise(Time.time * 6, transform.position.z)); }
}
