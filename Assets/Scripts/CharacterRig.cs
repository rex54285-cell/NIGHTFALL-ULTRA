using UnityEngine;

namespace NightfallUltra
{
    /// <summary>
    /// Supports both optional rigged Animator prefabs (Resources/Characters/<name>)
    /// AND our original procedural OBJ meshes with lifelike breathing, gait bob,
    /// aim lean, hit flash, recoil kick, and death collapse motion.
    /// </summary>
    public class CharacterRig
    {
        readonly Transform root;
        readonly Transform visualPivot;
        readonly Animator animator;
        readonly Renderer[] renderers;
        readonly Color[] baseColors;

        float bobPhase;
        float hitFlash;
        float recoil;
        float collapse;
        bool dead;

        public bool HasAnimator => animator != null;
        public bool HasMesh => visualPivot != null;

        public CharacterRig(Transform parent, string resourceName, string fallbackMeshResource, Material mat, Color tint, float yOffset = 0f, float scale = 1f)
        {
            root = parent;
            GameObject spawned = null;

            // Priority 1: full rigged Animator prefab if user supplies one
            var riggedPrefab = Resources.Load<GameObject>("Characters/" + resourceName);
            if (riggedPrefab != null)
            {
                spawned = Object.Instantiate(riggedPrefab, parent, false);
                spawned.transform.localPosition = Vector3.up * yOffset;
                animator = spawned.GetComponentInChildren<Animator>();
                if (animator != null) animator.applyRootMotion = false;
            }
            else if (!string.IsNullOrEmpty(fallbackMeshResource))
            {
                // Priority 2: original procedural OBJ imported into Resources/Models/Characters/
                var meshPrefab = Resources.Load<GameObject>(fallbackMeshResource);
                if (meshPrefab != null)
                {
                    spawned = Object.Instantiate(meshPrefab, parent, false);
                    spawned.transform.localPosition = Vector3.up * yOffset;
                    spawned.transform.localScale = Vector3.one * scale;
                    foreach (var col in spawned.GetComponentsInChildren<Collider>())
                        Object.Destroy(col);
                    foreach (var r in spawned.GetComponentsInChildren<Renderer>())
                    {
                        if (mat != null)
                        {
                            var inst = new Material(mat);
                            inst.SetColor("_BaseColor", tint);
                            r.material = inst;
                        }
                    }
                }
            }

            if (spawned != null)
            {
                visualPivot = spawned.transform;
                renderers = spawned.GetComponentsInChildren<Renderer>();
                baseColors = new Color[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i].material.HasProperty("_BaseColor"))
                        baseColors[i] = renderers[i].material.GetColor("_BaseColor");
                    else
                        baseColors[i] = Color.white;
                }
            }
            else
            {
                renderers = new Renderer[0];
                baseColors = new Color[0];
            }
        }

        public void Tick(float speed, bool aiming, float dt)
        {
            if (animator != null)
            {
                animator.SetFloat("Speed", speed, 0.1f, dt);
                animator.SetBool("Aim", aiming);
            }

            if (visualPivot != null)
            {
                if (dead)
                {
                    collapse = Mathf.MoveTowards(collapse, 1f, dt * 3.0f);
                    visualPivot.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(86f, 0f, 12f), collapse);
                    visualPivot.localPosition = new Vector3(0f, Mathf.Lerp(0f, 0.25f, collapse), 0f);
                }
                else
                {
                    float freq = speed > 0.2f ? Mathf.Lerp(6f, 11f, speed / 5.5f) : 1.7f;
                    bobPhase += dt * freq;
                    float amp = speed > 0.2f ? 0.05f : 0.015f;
                    float sway = speed > 0.2f ? Mathf.Sin(bobPhase * 0.5f) * 2.2f : 0f;
                    recoil = Mathf.MoveTowards(recoil, 0f, dt * 6.5f);
                    visualPivot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(bobPhase)) * amp, -recoil * 0.06f);
                    visualPivot.localRotation = Quaternion.Euler(aiming ? 4f : (speed * 1.1f), sway, 0f);
                }
            }

            if (hitFlash > 0f)
            {
                hitFlash = Mathf.Max(0f, hitFlash - dt * 5f);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && renderers[i].material.HasProperty("_BaseColor"))
                        renderers[i].material.SetColor("_BaseColor", Color.Lerp(baseColors[i], new Color(0.95f, 0.22f, 0.18f), hitFlash));
                }
            }
        }

        public void Trigger(string trig)
        {
            if (animator != null) animator.SetTrigger(trig);
            if (trig == "Shoot") recoil = 1f;
            if (trig == "Hit") hitFlash = 0.85f;
            if (trig == "Die") dead = true;
        }

        public void ResetAlive()
        {
            dead = false;
            collapse = 0f;
            hitFlash = 0f;
            if (visualPivot != null)
            {
                visualPivot.localPosition = Vector3.zero;
                visualPivot.localRotation = Quaternion.identity;
            }
        }
    }
}
