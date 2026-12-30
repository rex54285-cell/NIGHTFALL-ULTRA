using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NightfallUltra
{
    public class PlayerController : MonoBehaviour
    {
        public float hp = 100f;
        public float maxHp = 100f;
        public float stamina = 100f;
        public float maxStamina = 100f;
        public float flashlightBattery = 100f;
        public bool flashlightOn = true;
        public bool aiming;
        public bool sprinting;
        public bool crouching;
        public bool reloading;

        public int activeWeaponIndex = 0;
        public WeaponData[] weapons;

        public float damageFlashAlpha;
        public float hitMarkerAlpha;
        public float currentSpreadVisual;
        public Interactable FocusedInteractable { get; private set; }
        public bool IsCrouching => crouching;
        public WeaponData ActiveWeapon => weapons[activeWeaponIndex];

        CharacterController cc;
        Camera cam;
        Light flashlight;
        GameObject flashlightCone;
        Light muzzleLight;
        GameObject muzzleQuad;
        LineRenderer tracer;
        CharacterRig rig;

        public float yaw;
        public float pitch = 6f;
        float nextFireTime;
        float footstepTimer;
        float cameraShake;
        float recoilPitchOffset;
        float muzzleTimer;
        float tracerTimer;
        float shoulderSide = 1f;
        GameManager gm;

        public void Init(Vector3 spawnPos, GameManager manager)
        {
            gm = manager;
            transform.position = spawnPos;
            gameObject.layer = 2; // Ignore Raycast for player body

            weapons = new[]
            {
                new WeaponData {
                    id = "pistol", displayName = "M9 Service Pistol", unlocked = true,
                    clip = 12, clipSize = 12, reserve = 48, pellets = 1, damage = 36f,
                    fireDelay = 0.28f, reloadTime = 1.25f, spread = 0.012f, recoilKick = 1.6f,
                    range = 65f, noiseRadius = 24f, fireSfx = "sfx_pistol"
                },
                new WeaponData {
                    id = "shotgun", displayName = "Tactical Shotgun", unlocked = true,
                    clip = 6, clipSize = 6, reserve = 18, pellets = 8, damage = 15f,
                    fireDelay = 0.85f, reloadTime = 1.75f, spread = 0.068f, recoilKick = 4.2f,
                    range = 28f, noiseRadius = 32f, fireSfx = "sfx_shotgun"
                },
                new WeaponData {
                    id = "rifle", displayName = "Carbine Rifle", unlocked = false,
                    clip = 24, clipSize = 24, reserve = 48, pellets = 1, damage = 26f,
                    fireDelay = 0.13f, reloadTime = 1.65f, spread = 0.020f, recoilKick = 1.15f,
                    range = 80f, noiseRadius = 30f, fireSfx = "sfx_rifle"
                }
            };

            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.36f;
            cc.center = Vector3.up * 0.9f;
            cc.stepOffset = 0.35f;

            var coatMat = Resources.Load<Material>("Materials/FabricCoat");
            if (coatMat == null) coatMat = Resources.Load<Material>("Base");
            rig = new CharacterRig(transform, "Player", "Models/Characters/PlayerSurvivor", coatMat, new Color(0.18f, 0.22f, 0.28f), 0f, 1.0f);

            if (!rig.HasMesh)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(transform, false);
                body.transform.localPosition = Vector3.up * 0.9f;
                body.transform.localScale = new Vector3(0.58f, 0.9f, 0.58f);
                if (coatMat != null) body.GetComponent<Renderer>().material = coatMat;
            }

            // Camera setup
            cam = Camera.main != null ? Camera.main : new GameObject("MainCamera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 160f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            var urpCam = cam.GetUniversalAdditionalCameraData();
            if (urpCam != null) urpCam.renderPostProcessing = true;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            // Flashlight + volumetric cone
            var flObj = new GameObject("Flashlight");
            flObj.transform.SetParent(cam.transform, false);
            flObj.transform.localPosition = new Vector3(0.16f, -0.10f, 0.15f);
            flashlight = flObj.AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.range = 32f;
            flashlight.spotAngle = 58f;
            flashlight.innerSpotAngle = 28f;
            flashlight.color = new Color(1.0f, 0.94f, 0.80f);
            flashlight.intensity = 42f;
            flashlight.shadows = LightShadows.Soft;

            var coneShader = Shader.Find("Nightfall/VolumetricCone");
            if (coneShader != null)
            {
                flashlightCone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(flashlightCone.GetComponent<Collider>());
                flashlightCone.transform.SetParent(flObj.transform, false);
                flashlightCone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                flashlightCone.transform.localPosition = new Vector3(0f, 0f, 4.5f);
                flashlightCone.transform.localScale = new Vector3(2.2f, 4.5f, 2.2f);
                flashlightCone.GetComponent<Renderer>().material = new Material(coneShader);
            }

            // Muzzle flash light & quad
            var mObj = new GameObject("MuzzleFlash");
            mObj.transform.SetParent(transform, false);
            mObj.transform.localPosition = new Vector3(0.32f, 1.38f, 0.72f);
            muzzleLight = mObj.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = new Color(1f, 0.76f, 0.35f);
            muzzleLight.range = 10f;
            muzzleLight.intensity = 18f;
            muzzleLight.enabled = false;

            var flashTex = Resources.Load<Texture2D>("Sprites/MuzzleFlash");
            if (flashTex != null)
            {
                muzzleQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(muzzleQuad.GetComponent<Collider>());
                muzzleQuad.transform.SetParent(mObj.transform, false);
                muzzleQuad.transform.localScale = Vector3.one * 0.42f;
                var fm = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                fm.SetTexture("_BaseMap", flashTex);
                fm.SetColor("_BaseColor", new Color(1f, 0.85f, 0.6f, 0.9f));
                muzzleQuad.GetComponent<Renderer>().material = fm;
                muzzleQuad.SetActive(false);
            }

            // Bullet tracer line
            var trObj = new GameObject("Tracer");
            tracer = trObj.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.025f;
            tracer.endWidth = 0.006f;
            tracer.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            tracer.material.SetColor("_BaseColor", new Color(1f, 0.85f, 0.48f, 0.85f));
            tracer.enabled = false;
        }

        public void Tick(Vector2 moveInput, Vector2 lookDelta, bool fireHeld)
        {
            float dt = Time.deltaTime;
            if (hp <= 0f || gm.State != GameState.Playing)
            {
                AudioManager.Instance?.SetLowHealth(false);
                rig?.Tick(0f, false, dt);
                return;
            }

            // Look + recoil recovery
            yaw += lookDelta.x;
            pitch = Mathf.Clamp(pitch - lookDelta.y, -38f, 58f);
            recoilPitchOffset = Mathf.Lerp(recoilPitchOffset, 0f, dt * 11f);
            cameraShake = Mathf.MoveTowards(cameraShake, 0f, dt * 2.4f);

            Quaternion flatRot = Quaternion.Euler(0f, yaw, 0f);
            bool moving = moveInput.sqrMagnitude > 0.04f;
            if (sprinting && moving && !aiming && !crouching && stamina > 2f)
                stamina = Mathf.Max(0f, stamina - dt * 22f);
            else
            {
                if (stamina <= 2f) sprinting = false;
                stamina = Mathf.Min(maxStamina, stamina + dt * 15f);
            }

            float targetSpeed = crouching ? 2.1f : (aiming ? 2.35f : (sprinting ? 6.2f : 4.2f));
            Vector3 velocity = flatRot * new Vector3(moveInput.x, 0f, moveInput.y) * targetSpeed;
            cc.height = Mathf.Lerp(cc.height, crouching ? 1.25f : 1.8f, dt * 8f);
            cc.center = Vector3.up * (cc.height * 0.5f);
            cc.SimpleMove(velocity);
            transform.rotation = Quaternion.Slerp(transform.rotation, flatRot, dt * 18f);

            // Footstep audio
            if (moving && cc.isGrounded)
            {
                footstepTimer -= dt;
                if (footstepTimer <= 0f)
                {
                    footstepTimer = crouching ? 0.62f : (sprinting ? 0.28f : 0.44f);
                    string sfx = Mathf.Abs(transform.position.x) > 14f ? "sfx_footstep_wood" : "sfx_footstep_stone";
                    AudioManager.Instance?.Play3D(sfx, transform.position, crouching ? 0.25f : (sprinting ? 0.72f : 0.45f), 0.1f);
                }
            }

            // Over-the-shoulder camera with wall collision
            float eyeH = crouching ? 1.18f : 1.62f;
            Quaternion camRot = Quaternion.Euler(pitch - recoilPitchOffset, yaw, 0f);
            Vector3 shakeVec = Random.insideUnitSphere * cameraShake * 0.09f;
            Vector3 pivot = transform.position + Vector3.up * eyeH + flatRot * Vector3.right * ((aiming ? 0.72f : 0.42f) * shoulderSide);
            float dist = aiming ? 1.55f : 3.35f;
            if (Physics.SphereCast(pivot, 0.22f, camRot * Vector3.back, out var hit, dist, ~(1 << 2)))
                dist = Mathf.Max(0.45f, hit.distance - 0.08f);
            cam.transform.SetPositionAndRotation(pivot + camRot * Vector3.back * dist + shakeVec, camRot);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, aiming ? 44f : (sprinting ? 67f : 62f), dt * 10f);

            // Flashlight battery drain & low-power flicker
            if (flashlightOn && flashlightBattery > 0f)
            {
                flashlightBattery = Mathf.Max(0f, flashlightBattery - dt * 0.52f);
                bool flicker = flashlightBattery < 18f && Mathf.PerlinNoise(Time.time * 14f, 0f) < 0.35f;
                flashlight.enabled = !flicker;
                if (flashlightCone != null) flashlightCone.SetActive(!flicker);
            }
            else
            {
                flashlight.enabled = false;
                if (flashlightCone != null) flashlightCone.SetActive(false);
            }

            // Muzzle/tracer/HUD timers
            if (muzzleTimer > 0f)
            {
                muzzleTimer -= dt;
                if (muzzleTimer <= 0f) { muzzleLight.enabled = false; if (muzzleQuad != null) muzzleQuad.SetActive(false); }
            }
            if (tracerTimer > 0f)
            {
                tracerTimer -= dt;
                if (tracerTimer <= 0f) tracer.enabled = false;
            }
            damageFlashAlpha = Mathf.MoveTowards(damageFlashAlpha, 0f, dt * 1.8f);
            hitMarkerAlpha = Mathf.MoveTowards(hitMarkerAlpha, 0f, dt * 4.5f);
            currentSpreadVisual = Mathf.Lerp(currentSpreadVisual, aiming ? 0.4f : (moving ? 1.25f : 0.78f), dt * 9f);

            AudioManager.Instance?.SetLowHealth(hp <= 30f && hp > 0f);
            rig?.Tick(moving ? targetSpeed : 0f, aiming, dt);

            UpdateInteractFocus();
            if (fireHeld) TryShoot();
        }

        void UpdateInteractFocus()
        {
            FocusedInteractable = null;
            float best = float.MaxValue;
            foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up, 2.3f))
            {
                var it = c.GetComponentInParent<Interactable>();
                if (it == null) continue;
                string prompt = it.GetPrompt(gm.inventory);
                if (string.IsNullOrEmpty(prompt)) continue;
                float d = Vector3.Distance(transform.position, it.transform.position);
                if (d < best) { best = d; FocusedInteractable = it; }
            }
        }

        public void TryShoot()
        {
            var w = ActiveWeapon;
            if (reloading || Time.time < nextFireTime) return;
            if (w.clip <= 0)
            {
                if (w.reserve > 0) StartReload();
                else { nextFireTime = Time.time + 0.35f; AudioManager.Instance?.Play2D("sfx_empty_click", 0.65f); }
                return;
            }

            nextFireTime = Time.time + w.fireDelay;
            w.clip--;
            recoilPitchOffset += w.recoilKick;
            cameraShake = Mathf.Min(1f, cameraShake + w.recoilKick * 0.08f);
            muzzleTimer = 0.06f;
            muzzleLight.enabled = true;
            if (muzzleQuad != null) muzzleQuad.SetActive(true);
            rig?.Trigger("Shoot");
            AudioManager.Instance?.Play2D(w.fireSfx, 0.9f, Random.Range(0.95f, 1.06f));

            // Ray starts at player depth so objects behind the player camera cannot be hit
            float depth = Vector3.Dot((transform.position + Vector3.up * 1.55f) - cam.transform.position, cam.transform.forward);
            Vector3 origin = cam.transform.position + cam.transform.forward * Mathf.Max(0.2f, depth);
            bool hitEnemy = false;
            Vector3 tracerEnd = origin + cam.transform.forward * 28f;

            for (int i = 0; i < w.pellets; i++)
            {
                Vector3 dir = (cam.transform.forward + Random.insideUnitSphere * w.spread * (aiming ? 0.45f : 1.35f)).normalized;
                if (Physics.Raycast(origin, dir, out var hit, w.range, ~(1 << 2)))
                {
                    tracerEnd = hit.point;
                    var enemy = hit.collider.GetComponentInParent<EnemyAI>();
                    if (enemy != null)
                    {
                        enemy.TakeDamage(w.damage, hit.point);
                        hitEnemy = true;
                    }
                    else
                    {
                        var crate = hit.collider.GetComponentInParent<Interactable>();
                        if (crate != null && crate.kind == InteractKind.SupplyCrate)
                            gm.InteractWith(crate);
                    }
                }
            }

            if (hitEnemy) hitMarkerAlpha = 1f;
            tracer.SetPosition(0, muzzleLight.transform.position);
            tracer.SetPosition(1, tracerEnd);
            tracer.enabled = true;
            tracerTimer = 0.05f;

            foreach (var e in gm.enemies)
                if (e != null) e.Hear(transform.position, w.noiseRadius);
        }

        public void StartReload()
        {
            var w = ActiveWeapon;
            if (reloading || w.clip >= w.clipSize || w.reserve <= 0) return;
            StartCoroutine(ReloadRoutine(w));
        }

        IEnumerator ReloadRoutine(WeaponData w)
        {
            reloading = true;
            rig?.Trigger("Reload");
            AudioManager.Instance?.Play2D("sfx_reload", 0.78f);
            yield return new WaitForSeconds(w.reloadTime);
            int load = Mathf.Min(w.clipSize - w.clip, w.reserve);
            w.clip += load;
            w.reserve -= load;
            reloading = false;
        }

        public void SwapWeapon()
        {
            if (reloading) return;
            for (int step = 1; step <= weapons.Length; step++)
            {
                int idx = (activeWeaponIndex + step) % weapons.Length;
                if (weapons[idx].unlocked)
                {
                    activeWeaponIndex = idx;
                    AudioManager.Instance?.Play2D("sfx_ui_click", 0.55f, 1.15f);
                    return;
                }
            }
        }

        public void ToggleFlashlight()
        {
            flashlightOn = !flashlightOn;
            AudioManager.Instance?.Play2D("sfx_flashlight", 0.6f);
        }

        public void ToggleShoulder() => shoulderSide = -shoulderSide;

        public void Heal()
        {
            if (gm.inventory.medkits <= 0 || hp <= 0f || hp >= maxHp) return;
            gm.inventory.medkits--;
            hp = Mathf.Min(maxHp, hp + 55f);
            AudioManager.Instance?.Play2D("sfx_heal", 0.8f);
            gm.ShowToast("Medkit used (+55 HP)");
        }

        public void UseBattery()
        {
            if (gm.inventory.batteries <= 0 || flashlightBattery >= 98f) return;
            gm.inventory.batteries--;
            flashlightBattery = 100f;
            AudioManager.Instance?.Play2D("sfx_flashlight", 0.8f, 1.3f);
            gm.ShowToast("Battery replaced (100%)");
        }

        public void Interact()
        {
            if (FocusedInteractable != null) gm.InteractWith(FocusedInteractable);
        }

        public void TakeDamage(float dmg)
        {
            if (hp <= 0f) return;
            hp = Mathf.Max(0f, hp - dmg);
            damageFlashAlpha = Mathf.Clamp01(damageFlashAlpha + 0.72f);
            cameraShake = Mathf.Min(1f, cameraShake + 0.45f);
            rig?.Trigger(hp > 0f ? "Hit" : "Die");
            AudioManager.Instance?.Play2D("sfx_hit_player", 0.9f);
            if (hp <= 0f) gm.OnPlayerDied();
        }

        public void AddCameraShake(float amt) => cameraShake = Mathf.Min(1f, cameraShake + amt);

        public void Teleport(Vector3 pos)
        {
            if (cc != null) cc.enabled = false;
            transform.position = pos;
            if (cc != null) cc.enabled = true;
        }
    }
}
