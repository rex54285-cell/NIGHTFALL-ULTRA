using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace NightfallUltra
{
    /// <summary>
    /// Constructs the connected Ravenshollow Abandoned Village survival-horror map:
    /// South Entry Road -> Village Plaza -> West Farmhouse (enterable) -> East Chapel & Puzzle
    /// -> NW Crypt Cellar -> NE Substation Yard -> North Boss Courtyard & Escape Gate.
    /// NavMesh is baked after static geometry and before actors/carved doors.
    /// </summary>
    public class WorldBuilder : MonoBehaviour
    {
        GameManager gm;
        Material baseMat;

        public GameObject BuildWorld(GameManager manager)
        {
            gm = manager;
            baseMat = Resources.Load<Material>("Base");
            if (baseMat == null)
                baseMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));

            ConfigureLighting();

            // Base ground: cobblestone central village road + muddy outskirts
            PlaceBox("VillageMud", new Vector3(0f, -0.52f, 4f), new Vector3(68f, 1f, 88f), "MudGround", new Vector2(18f, 22f));
            PlaceBox("PlazaCobble", new Vector3(0f, -0.49f, 2f), new Vector3(26f, 1f, 52f), "Cobblestone", new Vector2(8f, 16f));
            PlaceBox("ArenaStone", new Vector3(0f, -0.49f, 32f), new Vector3(28f, 1f, 22f), "Concrete", new Vector2(8f, 7f));

            // Outer perimeter stone walls (prevents leaving playable valley)
            foreach (int s in new[] { -1, 1 })
            {
                PlaceBox($"OuterWall_{s}", new Vector3(31f * s, 2.5f, 4f), new Vector3(1.2f, 5f, 86f), "Brick", new Vector2(20f, 2.2f));
                PlaceBox($"EndWall_{s}", new Vector3(0f, 2.5f, s > 0 ? 45f : -36f), new Vector3(64f, 5f, 1.2f), "Brick", new Vector2(16f, 2.2f));
            }

            // Zone divider walls separating North Boss Courtyard from Village at z=20
            PlaceBox("NorthWall_L", new Vector3(-9.5f, 2.4f, 20f), new Vector3(14f, 4.8f, 1f), "MossStone", new Vector2(4f, 1.8f));
            PlaceBox("NorthWall_R", new Vector3(9.5f, 2.4f, 20f), new Vector3(14f, 4.8f, 1f), "MossStone", new Vector2(4f, 1.8f));
            PlaceBox("NorthWall_FarL", new Vector3(-23.5f, 2.4f, 20f), new Vector3(14f, 4.8f, 1f), "Brick", new Vector2(4f, 1.8f));
            PlaceBox("NorthWall_FarR", new Vector3(23.5f, 2.4f, 20f), new Vector3(14f, 4.8f, 1f), "Brick", new Vector2(4f, 1.8f));
            PlaceModel("Models/IronGateArch", "NorthArch", new Vector3(0f, 0f, 20f), Vector3.zero, Vector3.one, "MossStone");

            // Outer background silhouette cottages framing the abandoned village
            PlaceModel("Models/VillageHouse", "BgHouse_SW", new Vector3(-24f, 0f, -24f), new Vector3(0, 75, 0), Vector3.one * 1.1f, "Plaster");
            PlaceModel("Models/VillageHouse", "BgHouse_SE", new Vector3(24f, 0f, -22f), new Vector3(0, -100, 0), Vector3.one * 1.05f, "Brick");
            PlaceModel("Models/VillageHouse", "BgHouse_N1", new Vector3(-22f, 0f, 34f), new Vector3(0, 35, 0), Vector3.one * 1.2f, "Brick");
            PlaceModel("Models/VillageHouse", "BgHouse_N2", new Vector3(22f, 0f, 35f), new Vector3(0, -40, 0), Vector3.one * 1.15f, "Plaster");

            // === ZONE 1: WEST ENTERABLE FARMHOUSE (-19.. -9, -12.. 4) ===
            BuildFarmhouse();

            // === ZONE 2: EAST ENTERABLE CHAPEL & CIRCUIT PUZZLE (9.. 21, -12.. 6) ===
            BuildChapel();

            // === ZONE 3: NW CRYPT CELLAR CORRIDOR (-23.. -10, 6.. 19) ===
            BuildCryptCellar();

            // === ZONE 4: NE SUBSTATION YARD (10.. 23, 6.. 19) ===
            BuildSubstation();

            // === CENTRAL VILLAGE PROPS, CEMETERY, WELL & POND/PUDDLES ===
            PlaceModel("Models/OldWell", "VillageWell", new Vector3(0f, 0f, -8f), Vector3.zero, Vector3.one * 1.1f, "MossStone");
            var rng = new System.Random(1337);
            for (int i = 0; i < 8; i++)
            {
                float gx = -6.5f + (i % 4) * 2.1f;
                float gz = -18f + (i / 4) * 3.1f;
                PlaceModel("Models/GraveCross", $"Grave_{i}", new Vector3(gx, 0f, gz), new Vector3(rng.Next(-5, 6), rng.Next(-14, 15), rng.Next(-6, 7)), Vector3.one, "MossStone");
            }
            for (int i = 0; i < 12; i++)
            {
                float tx = (i % 2 == 0 ? -1f : 1f) * rng.Next(7, 27);
                float tz = -31f + i * 6.4f;
                if (Mathf.Abs(tz - 20f) < 3.5f || (Mathf.Abs(tx) > 8.5f && tz > -13f && tz < 19f)) continue;
                PlaceModel("Models/DeadTree", $"DeadTree_{i}", new Vector3(tx, 0f, tz), new Vector3(0, rng.Next(360), 0), Vector3.one * (0.85f + (float)rng.NextDouble() * 0.55f), "Wood");
            }

            // Cover pillars inside Boss Arena
            foreach (var pos in new[] {
                new Vector3(-7f, 2.2f, 28f), new Vector3(7f, 2.2f, 28f),
                new Vector3(-7f, 2.2f, 36f), new Vector3(7f, 2.2f, 36f) })
            {
                PlaceBox("ArenaPillar", pos, new Vector3(1.5f, 4.4f, 1.5f), "MossStone", new Vector2(1f, 2.2f));
            }

            // Crates, barrels & barricades
            foreach (var p in new[] {
                new Vector3(-4.5f, 0f, -24f), new Vector3(4.2f, 0f, -15f), new Vector3(-5.2f, 0f, 3f),
                new Vector3(5.6f, 0f, 11f), new Vector3(-2.5f, 0f, 17f), new Vector3(2.8f, 0f, 24f) })
                PlaceModel("Models/WoodenCrate", "Crate", p, new Vector3(0, rng.Next(360), 0), Vector3.one, "Wood", addCollider: true);

            foreach (var p in new[] {
                new Vector3(-3.3f, 0f, -23.5f), new Vector3(5.4f, 0f, -14.2f), new Vector3(12f, 0f, 16f),
                new Vector3(-11.5f, 0f, 15.5f), new Vector3(8.5f, 0f, 33f) })
                PlaceModel("Models/SteelBarrel", "Barrel", p, Vector3.zero, Vector3.one, "RustedMetal", addCollider: true);

            // Wet puddles (custom URP shader with live rain ripples & Fresnel)
            BuildPuddles(rng);

            // Streetlamps & flickering horror light pools
            foreach (var lp in new[] {
                new Vector3(-5.5f, 0f, -26f), new Vector3(5.5f, 0f, -10f), new Vector3(-5.5f, 0f, 4f),
                new Vector3(5.5f, 0f, 16f), new Vector3(-10f, 0f, 31f), new Vector3(10f, 0f, 31f) })
            {
                PlaceModel("Models/StreetLamp", "StreetLamp", lp, new Vector3(0, lp.x < 0 ? 90f : -90f, 0), Vector3.one, "RustedMetal");
                var lamp = MakeLight("LampLight", lp + Vector3.up * 3.7f, new Color(1.0f, 0.56f, 0.24f), 14f, 9f, LightType.Point, true);
                gm.villageLamps.Add(lamp);
            }

            // Bake NavMesh over static architecture BEFORE spawning carved doors & actors
            var navSurface = gameObject.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.BuildNavMesh();

            // === DOORS (with carving NavMeshObstacle) ===
            BuildDoor("door_farmhouse", "Farmhouse Door", new Vector3(-9.2f, 1.35f, -4f), Quaternion.Euler(0, 90, 0), new Vector3(2.2f, 2.7f, 0.25f), "rusty_key", false);
            BuildDoor("door_crypt", "Crypt Cellar Gate", new Vector3(-10.2f, 1.35f, 12f), Quaternion.Euler(0, 90, 0), new Vector3(2.2f, 2.7f, 0.25f), "iron_key", false);
            var northGate = BuildDoor("door_escape", "North Escape Gate", new Vector3(0f, 2.0f, 20f), Quaternion.identity, new Vector3(4.2f, 4.0f, 0.45f), "chapel_emblem", true);
            gm.escapeGate = northGate;

            // === INTERACTABLES, KEYS, FUSES, WEAPON, NOTES & CRATES ===
            // South road watchman note + starter ammo
            SpawnNote("note_watchman", "Watchman's Log", new Vector3(2.8f, 1.05f, -25.5f));
            SpawnPickup("ammo_south", InteractKind.PickupAmmo, "9mm & 12ga Ammo", new Vector3(-4.0f, 0.55f, -26.5f), Color.green, "Models/PickupAmmo", 12);
            SpawnPickup("key_rusty", InteractKind.PickupKey, "Rusty Key", new Vector3(-4.8f, 0.65f, -15.5f), new Color(0.95f, 0.72f, 0.22f), "Models/PickupKey", 1, "rusty_key");

            // Farmhouse interior rewards
            SpawnPickup("med_farm", InteractKind.PickupMedkit, "Medkit", new Vector3(-15.5f, 0.55f, -7.5f), Color.white, "Models/PickupMedkit", 1);
            SpawnPickup("bat_farm", InteractKind.PickupBattery, "Battery Cell", new Vector3(-15.5f, 0.55f, -1.5f), new Color(0.25f, 0.85f, 1f), "Models/PickupFuse", 1);
            SpawnPickup("ammo_farm", InteractKind.PickupAmmo, "Ammo Pack", new Vector3(-12.5f, 0.55f, -9.0f), Color.green, "Models/PickupAmmo", 14);
            SpawnCrate("crate_farm", new Vector3(-17.2f, 0.5f, -4f));

            // Chapel note + 3-Switch Belltower Circuit Puzzle (Amber -> Crimson -> Cobalt)
            SpawnNote("note_chapel", "Chapel Circuit Order", new Vector3(11.5f, 1.05f, -8.5f));
            SpawnSwitch("sw_amber", "Amber Breaker", new Vector3(13.5f, 1.3f, -10.5f), 1, new Color(0.95f, 0.65f, 0.12f));
            SpawnSwitch("sw_crimson", "Crimson Breaker", new Vector3(18.5f, 1.3f, -3.0f), 2, new Color(0.90f, 0.16f, 0.18f));
            SpawnSwitch("sw_cobalt", "Cobalt Breaker", new Vector3(13.5f, 1.3f, 4.5f), 3, new Color(0.18f, 0.55f, 0.98f));
            var ironKeyObj = SpawnPickup("key_iron", InteractKind.PickupKey, "Iron Crypt Key", new Vector3(17.5f, 0.8f, -3.0f), new Color(0.7f, 0.88f, 1f), "Models/PickupKey", 1, "iron_key");
            ironKeyObj.SetActive(false);
            gm.chapelKeyReward = ironKeyObj;

            // Crypt Cellar (Fuse B + Medkit)
            SpawnPickup("fuse_b", InteractKind.PickupFuse, "Power Fuse B", new Vector3(-19.5f, 0.7f, 12.5f), new Color(1f, 0.85f, 0.18f), "Models/PickupFuse", 1, "fuse_b");
            SpawnPickup("med_crypt", InteractKind.PickupMedkit, "Medkit", new Vector3(-17.5f, 0.55f, 16.5f), Color.white, "Models/PickupMedkit", 1);

            // Substation Yard (Fuse A + Note + Main Generator Console)
            SpawnNote("note_substation", "Substation Warning", new Vector3(12.2f, 1.05f, 8.2f));
            SpawnPickup("fuse_a", InteractKind.PickupFuse, "Power Fuse A", new Vector3(19.5f, 0.7f, 15.8f), new Color(1f, 0.85f, 0.18f), "Models/PickupFuse", 1, "fuse_a");
            SpawnPickup("ammo_sub", InteractKind.PickupAmmo, "Ammo Pack", new Vector3(18.2f, 0.55f, 8.5f), Color.green, "Models/PickupAmmo", 16);
            SpawnGenerator(new Vector3(15.5f, 0f, 12.5f));

            // Carbine Rifle pickup by North Barricade before Boss Courtyard
            SpawnWeapon("wpn_rifle", "Carbine Rifle", "rifle", new Vector3(3.4f, 0.75f, 16.8f));
            SpawnPickup("med_boss", InteractKind.PickupMedkit, "Medkit", new Vector3(-3.6f, 0.55f, 22.8f), Color.white, "Models/PickupMedkit", 1);
            SpawnPickup("ammo_boss", InteractKind.PickupAmmo, "Heavy Ammo Cache", new Vector3(4.2f, 0.55f, 22.8f), Color.green, "Models/PickupAmmo", 24);

            // Gate Emblem spawned on Boss defeat
            var emblem = SpawnPickup("key_emblem", InteractKind.PickupKey, "Gate Emblem", new Vector3(0f, 0.8f, 31f), new Color(1f, 0.32f, 0.25f), "Models/PickupKey", 1, "chapel_emblem");
            emblem.SetActive(false);
            gm.bossEmblemReward = emblem;

            // Atmosphere: Reflection probe, rain system, drifting fog cards
            BuildAtmosphere();

            // === ENEMIES & BOSS ===
            gm.enemies.Add(EnemyAI.Spawn("w1", new Vector3(-3.5f, 0f, -12f), EnemyKind.Walker, gm));
            gm.enemies.Add(EnemyAI.Spawn("r1", new Vector3(4.8f, 0f, -2f), EnemyKind.Runner, gm));
            gm.enemies.Add(EnemyAI.Spawn("w2", new Vector3(-14.5f, 0f, -5.5f), EnemyKind.Walker, gm));
            gm.enemies.Add(EnemyAI.Spawn("r2", new Vector3(15.0f, 0f, -6.5f), EnemyKind.Runner, gm));
            gm.enemies.Add(EnemyAI.Spawn("w3", new Vector3(-16.5f, 0f, 12.5f), EnemyKind.Walker, gm));
            gm.enemies.Add(EnemyAI.Spawn("b1", new Vector3(16.5f, 0f, 11.0f), EnemyKind.Brute, gm));
            gm.enemies.Add(EnemyAI.Spawn("boss_warden", new Vector3(0f, 0f, 34f), EnemyKind.WardenBoss, gm));

            // Spawn point marker
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.position = new Vector3(0f, 0.1f, -31f);
            return spawn;
        }

        void BuildFarmhouse()
        {
            // Enterable West Farmhouse (-19 to -9, -12 to 4)
            PlaceBox("FarmFloor", new Vector3(-14f, -0.45f, -4f), new Vector3(10f, 0.9f, 16f), "Wood", new Vector2(4f, 6f));
            PlaceBox("FarmBack", new Vector3(-19f, 2f, -4f), new Vector3(0.6f, 4f, 16f), "Plaster", new Vector2(5f, 1.5f));
            PlaceBox("FarmNorth", new Vector3(-14f, 2f, 4f), new Vector3(10f, 4f, 0.6f), "Plaster", new Vector2(3.5f, 1.5f));
            PlaceBox("FarmSouth", new Vector3(-14f, 2f, -12f), new Vector3(10f, 4f, 0.6f), "Plaster", new Vector2(3.5f, 1.5f));
            PlaceBox("FarmFront_A", new Vector3(-9f, 2f, -9f), new Vector3(0.6f, 4f, 6f), "Brick", new Vector2(2f, 1.5f));
            PlaceBox("FarmFront_B", new Vector3(-9f, 2f, 1f), new Vector3(0.6f, 4f, 6f), "Brick", new Vector2(2f, 1.5f));
            PlaceBox("FarmRoof", new Vector3(-14f, 4.15f, -4f), new Vector3(11.2f, 0.35f, 17f), "RoofSlate", new Vector2(4f, 6f));
            MakeLight("FarmLamp", new Vector3(-14.5f, 3.3f, -4f), new Color(1f, 0.62f, 0.28f), 11f, 5.5f, LightType.Point, true);
        }

        void BuildChapel()
        {
            // Enterable East Chapel (9 to 21, -12 to 6)
            PlaceBox("ChapelFloor", new Vector3(15f, -0.45f, -3f), new Vector3(12f, 0.9f, 18f), "MossStone", new Vector2(4f, 6f));
            PlaceBox("ChapelBack", new Vector3(21f, 2.8f, -3f), new Vector3(0.7f, 5.6f, 18f), "MossStone", new Vector2(6f, 2f));
            PlaceBox("ChapelNorth", new Vector3(15f, 2.8f, 6f), new Vector3(12f, 5.6f, 0.7f), "MossStone", new Vector2(4f, 2f));
            PlaceBox("ChapelSouth", new Vector3(15f, 2.8f, -12f), new Vector3(12f, 5.6f, 0.7f), "MossStone", new Vector2(4f, 2f));
            PlaceBox("ChapelFront_A", new Vector3(9f, 2.8f, -8.5f), new Vector3(0.7f, 5.6f, 7f), "Brick", new Vector2(2.5f, 2f));
            PlaceBox("ChapelFront_B", new Vector3(9f, 2.8f, 2.5f), new Vector3(0.7f, 5.6f, 7f), "Brick", new Vector2(2.5f, 2f));
            PlaceBox("ChapelRoof", new Vector3(15f, 5.75f, -3f), new Vector3(13f, 0.4f, 19f), "RoofSlate", new Vector2(4f, 6f));
            MakeLight("ChapelLight", new Vector3(16.5f, 4.4f, -3f), new Color(0.55f, 0.72f, 1f), 14f, 6f, LightType.Point, false);
        }

        void BuildCryptCellar()
        {
            PlaceBox("CryptFloor", new Vector3(-16.5f, -0.45f, 12.5f), new Vector3(13f, 0.9f, 13f), "Concrete", new Vector2(4f, 4f));
            PlaceBox("CryptBack", new Vector3(-23f, 2f, 12.5f), new Vector3(0.6f, 4f, 13f), "MossStone", new Vector2(4f, 1.5f));
            PlaceBox("CryptSouth", new Vector3(-16.5f, 2f, 6f), new Vector3(13f, 4f, 0.6f), "MossStone", new Vector2(4f, 1.5f));
            PlaceBox("CryptFront_A", new Vector3(-10f, 2f, 8.2f), new Vector3(0.6f, 4f, 4.5f), "MossStone", new Vector2(2f, 1.5f));
            PlaceBox("CryptFront_B", new Vector3(-10f, 2f, 16.2f), new Vector3(0.6f, 4f, 4.5f), "MossStone", new Vector2(2f, 1.5f));
            PlaceBox("CryptCeiling", new Vector3(-16.5f, 4.1f, 12.5f), new Vector3(13.6f, 0.35f, 13.6f), "Concrete", new Vector2(4f, 4f));
            MakeLight("CryptEmergency", new Vector3(-17.5f, 3.3f, 12.5f), new Color(1f, 0.2f, 0.14f), 12f, 7f, LightType.Point, true);
        }

        void BuildSubstation()
        {
            PlaceBox("SubFloor", new Vector3(16.5f, -0.45f, 12.5f), new Vector3(13f, 0.9f, 13f), "Concrete", new Vector2(4f, 4f));
            PlaceBox("SubBack", new Vector3(23f, 2.2f, 12.5f), new Vector3(0.6f, 4.4f, 13f), "RustedMetal", new Vector2(4f, 1.5f));
            PlaceBox("SubSouth", new Vector3(16.5f, 2.2f, 6f), new Vector3(13f, 4.4f, 0.6f), "RustedMetal", new Vector2(4f, 1.5f));
            MakeLight("SubLamp", new Vector3(15.5f, 3.6f, 12.5f), new Color(0.35f, 0.95f, 0.85f), 13f, 6f, LightType.Point, true);
        }

        void BuildPuddles(System.Random rng)
        {
            Shader puddleShader = Shader.Find("Nightfall/WetPuddle");
            Material puddleMat = puddleShader != null ? new Material(puddleShader) : Resources.Load<Material>("Materials/WetPuddle");
            if (puddleMat != null && puddleShader != null)
            {
                var ripTex = Resources.Load<Texture2D>("Textures/WetPuddle_normal");
                if (ripTex != null) puddleMat.SetTexture("_RippleTex", ripTex);
            }
            for (int i = 0; i < 16; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(p.GetComponent<Collider>());
                p.name = $"Puddle_{i}";
                p.transform.SetPositionAndRotation(
                    new Vector3(rng.Next(-7, 8), 0.015f, rng.Next(-28, 38)),
                    Quaternion.Euler(90f, rng.Next(360), 0f));
                float sx = 2.2f + (float)rng.NextDouble() * 3.0f;
                float sz = 1.8f + (float)rng.NextDouble() * 2.4f;
                p.transform.localScale = new Vector3(sx, sz, 1f);
                if (puddleMat != null) p.GetComponent<Renderer>().material = puddleMat;
            }
        }

        void ConfigureLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.036f;
            RenderSettings.fogColor = new Color(0.035f, 0.048f, 0.070f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.085f, 0.105f, 0.145f);

            var moon = new GameObject("MoonLight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.66f, 0.98f);
            moon.intensity = 0.52f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(42f, 32f, 0f);
            gm.moonLight = moon;
        }

        void BuildAtmosphere()
        {
            QualitySettings.realtimeReflectionProbes = true;
            var probe = new GameObject("VillageProbe").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 3f, 2f);
            probe.size = new Vector3(64f, 16f, 82f);
            probe.boxProjection = true;
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
            probe.RenderProbe();

            // Rain particle system
            var rainObj = new GameObject("RainSystem");
            rainObj.transform.position = new Vector3(0f, 14f, 4f);
            var rain = rainObj.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.startSpeed = 0f;
            main.startLifetime = 0.9f;
            main.startSize = 0.025f;
            main.maxParticles = 2800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(54f, 1f, 76f);
            var vel = rain.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = -0.8f; vel.y = -15f; vel.z = 0.4f;
            var pr = rainObj.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.lengthScale = 22f;
            pr.material = Resources.Load<Material>("Rain");
            gm.rainSystem = rain;

            // Drifting ground mist cards
            var fogShader = Shader.Find("Nightfall/HorrorFogCard");
            var fogTex = Resources.Load<Texture2D>("Sprites/FogPuff");
            if (fogShader != null && fogTex != null)
            {
                var fm = new Material(fogShader);
                fm.SetTexture("_MainTex", fogTex);
                for (int i = 0; i < 12; i++)
                {
                    var card = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(card.GetComponent<Collider>());
                    card.transform.SetPositionAndRotation(new Vector3(-16f + (i % 4) * 10.5f, 1.3f, -24f + (i / 4) * 24f), Quaternion.Euler(0, i * 33f, 0));
                    card.transform.localScale = new Vector3(11f, 3.6f, 1f);
                    card.GetComponent<Renderer>().material = fm;
                }
            }

            // Post-processing Volume
            gm.globalVolume = gameObject.AddComponent<UnityEngine.Rendering.Volume>();
            gm.globalVolume.isGlobal = true;
            gm.globalVolume.sharedProfile = Resources.Load<UnityEngine.Rendering.VolumeProfile>("Look");
        }

        GameObject BuildDoor(string id, string label, Vector3 pos, Quaternion rot, Vector3 scale, string keyId, bool isEscape)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = id;
            g.transform.SetPositionAndRotation(pos, rot);
            g.transform.localScale = scale;
            ApplyMat(g, isEscape ? "RustedMetal" : "Wood", isEscape ? new Color(0.55f, 0.14f, 0.12f) : new Color(0.45f, 0.30f, 0.18f));
            var obs = g.AddComponent<NavMeshObstacle>();
            obs.shape = NavMeshObstacleShape.Box;
            obs.size = Vector3.one;
            obs.carving = true;
            var it = g.AddComponent<Interactable>();
            it.id = id;
            it.label = label;
            it.kind = isEscape ? InteractKind.EscapeGate : InteractKind.LockedDoor;
            it.requiredKeyId = keyId;
            return g;
        }

        void SpawnGenerator(Vector3 pos)
        {
            var g = PlaceModel("Models/GeneratorConsole", "MainGenerator", pos, Vector3.zero, Vector3.one, "RustedMetal", addCollider: true);
            if (g == null) { g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.position = pos + Vector3.up * 0.9f; g.transform.localScale = new Vector3(2f, 1.8f, 1.2f); }
            var it = g.AddComponent<Interactable>();
            it.id = "generator_main";
            it.label = "Main Generator";
            it.kind = InteractKind.Generator;
            var beacon = MakeLight("GenBeacon", pos + Vector3.up * 2.6f, new Color(1f, 0.25f, 0.15f), 8f, 4f, LightType.Point, false);
            gm.generatorBeacon = beacon;
        }

        void SpawnSwitch(string id, string label, Vector3 pos, int order, Color c)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = id;
            g.transform.position = pos;
            g.transform.localScale = new Vector3(0.48f, 0.72f, 0.32f);
            var m = new Material(baseMat); m.SetColor("_BaseColor", c);
            g.GetComponent<Renderer>().material = m;
            MakeLight(id + "_light", pos + Vector3.forward * 0.4f, c, 4.5f, 2.8f, LightType.Point, false).transform.SetParent(g.transform);
            var it = g.AddComponent<Interactable>();
            it.id = id; it.label = label; it.kind = InteractKind.PuzzleSwitch; it.puzzleOrder = order;
        }

        void SpawnNote(string noteId, string label, Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = noteId;
            g.transform.position = pos;
            g.transform.localScale = new Vector3(0.45f, 0.08f, 0.58f);
            var m = new Material(baseMat); m.SetColor("_BaseColor", new Color(0.95f, 0.90f, 0.72f));
            g.GetComponent<Renderer>().material = m;
            MakeLight(noteId + "_glow", pos + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.65f), 3.5f, 1.5f, LightType.Point, false).transform.SetParent(g.transform);
            var it = g.AddComponent<Interactable>();
            it.id = noteId; it.noteId = noteId; it.label = label; it.kind = InteractKind.LoreNote;
        }

        void SpawnWeapon(string id, string label, string weaponId, Vector3 pos)
        {
            var g = PlaceModel("Models/WeaponRifle", id, pos, new Vector3(0, 45, 0), Vector3.one * 1.4f, "RustedMetal", addCollider: false);
            if (g == null) { g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.position = pos; g.transform.localScale = new Vector3(0.3f, 0.25f, 1.0f); }
            var box = g.AddComponent<BoxCollider>(); box.size = new Vector3(0.8f, 0.8f, 1.2f);
            MakeLight(id + "_glow", pos + Vector3.up * 0.6f, new Color(0.35f, 0.95f, 1f), 4f, 2f, LightType.Point, false).transform.SetParent(g.transform);
            var it = g.AddComponent<Interactable>();
            it.id = id; it.label = label; it.weaponId = weaponId; it.kind = InteractKind.PickupWeapon;
        }

        void SpawnCrate(string id, Vector3 pos)
        {
            var g = PlaceModel("Models/WoodenCrate", id, pos, Vector3.zero, Vector3.one, "Wood", addCollider: true);
            if (g == null) { g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.position = pos; }
            var it = g.AddComponent<Interactable>();
            it.id = id; it.label = "Supply Crate"; it.kind = InteractKind.SupplyCrate;
        }

        GameObject SpawnPickup(string id, InteractKind kind, string label, Vector3 pos, Color glowColor, string modelRes, int amount, string keyId = null)
        {
            var g = PlaceModel(modelRes, id, pos, Vector3.zero, Vector3.one * 1.15f, "RustedMetal", addCollider: false);
            if (g == null) { g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = id; g.transform.position = pos; g.transform.localScale = Vector3.one * 0.48f; }
            var col = g.AddComponent<SphereCollider>(); col.radius = 0.55f; col.isTrigger = true;
            var m = new Material(baseMat); m.SetColor("_BaseColor", glowColor);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.material = m;
            MakeLight(id + "_glow", pos + Vector3.up * 0.45f, glowColor, 3.8f, 2.0f, LightType.Point, false).transform.SetParent(g.transform);
            var it = g.AddComponent<Interactable>();
            it.id = id; it.kind = kind; it.label = label; it.amount = amount; it.requiredKeyId = keyId;
            return g;
        }

        void PlaceBox(string name, Vector3 pos, Vector3 scale, string matName, Vector2 tiling)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.position = pos;
            g.transform.localScale = scale;
            var m = LoadMaterial(matName);
            m.SetTextureScale("_BaseMap", tiling);
            g.GetComponent<Renderer>().material = m;
        }

        GameObject PlaceModel(string resPath, string name, Vector3 pos, Vector3 rot, Vector3 scale, string matName, bool addCollider = false)
        {
            var prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return null;
            var g = Instantiate(prefab, pos, Quaternion.Euler(rot));
            g.name = name;
            g.transform.localScale = scale;
            var m = LoadMaterial(matName);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.material = m;
            if (!addCollider)
            {
                foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            return g;
        }

        Material LoadMaterial(string matName)
        {
            var m = Resources.Load<Material>("Materials/" + matName);
            if (m != null) return new Material(m);
            var legacy = Resources.Load<Material>(matName);
            if (legacy != null) return new Material(legacy);
            return new Material(baseMat);
        }

        void ApplyMat(GameObject g, string matName, Color tint)
        {
            var m = LoadMaterial(matName);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            g.GetComponent<Renderer>().material = m;
        }

        Light MakeLight(string name, Vector3 pos, Color color, float range, float intensity, LightType type, bool flicker)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.position = pos;
            l.type = type;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            if (flicker) l.gameObject.AddComponent<LightFlicker>();
            return l;
        }
    }

    public class LightFlicker : MonoBehaviour
    {
        Light lightRef;
        float baseIntensity;
        void Start() { lightRef = GetComponent<Light>(); if (lightRef != null) baseIntensity = lightRef.intensity; }
        void Update()
        {
            if (lightRef != null)
                lightRef.intensity = baseIntensity * (0.72f + 0.28f * Mathf.PerlinNoise(Time.time * 5.8f, transform.position.z));
        }
    }
}
