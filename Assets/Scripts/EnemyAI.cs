using UnityEngine;
using UnityEngine.AI;

namespace NightfallUltra
{
    public class EnemyAI : MonoBehaviour
    {
        public string saveId;
        public EnemyKind kind;
        public EnemyState state = EnemyState.Patrol;
        public float hp;
        public float maxHp;
        public string displayName;

        float chaseSpeed;
        float damage;
        float attackReach;
        float windupDuration;
        float alertTimer;
        float staggerTimer;
        float nextAttackTime;
        float strikeTime;
        float chargeTimer;
        float groanCooldown;
        bool enraged;
        bool hasSpottedPlayer;

        NavMeshAgent agent;
        CharacterRig rig;
        Collider col;
        Vector3 homePos;
        Vector3 lastSeenPos;
        Vector3 chargeDir;
        GameManager gm;

        public bool IsDead => hp <= 0f;
        public bool IsBoss => kind == EnemyKind.WardenBoss;

        public static EnemyAI Spawn(string id, Vector3 pos, EnemyKind k, GameManager manager)
        {
            var go = new GameObject($"Enemy_{k}_{id}");
            go.transform.position = pos;

            var col = go.AddComponent<CapsuleCollider>();
            float h = k == EnemyKind.WardenBoss ? 2.6f : (k == EnemyKind.Brute ? 2.2f : 1.85f);
            float r = k == EnemyKind.WardenBoss ? 0.65f : (k == EnemyKind.Brute ? 0.52f : 0.36f);
            col.height = h;
            col.radius = r;
            col.center = Vector3.up * (h * 0.5f);

            var e = go.AddComponent<EnemyAI>();
            e.saveId = id;
            e.kind = k;
            e.gm = manager;
            e.homePos = pos;
            e.col = col;

            switch (k)
            {
                case EnemyKind.Walker:
                    e.displayName = "Hollow Walker";
                    e.maxHp = e.hp = 100f; e.chaseSpeed = 3.0f; e.damage = 16f; e.attackReach = 1.9f; e.windupDuration = 0.48f;
                    break;
                case EnemyKind.Runner:
                    e.displayName = "Night Stalker";
                    e.maxHp = e.hp = 72f; e.chaseSpeed = 4.6f; e.damage = 12f; e.attackReach = 1.85f; e.windupDuration = 0.30f;
                    break;
                case EnemyKind.Brute:
                    e.displayName = "Armored Brute";
                    e.maxHp = e.hp = 260f; e.chaseSpeed = 2.6f; e.damage = 28f; e.attackReach = 2.2f; e.windupDuration = 0.65f;
                    break;
                case EnemyKind.WardenBoss:
                    e.displayName = "THE IRON WARDEN";
                    e.maxHp = e.hp = 900f; e.chaseSpeed = 2.95f; e.damage = 34f; e.attackReach = 2.9f; e.windupDuration = 0.62f;
                    break;
            }

            string meshPath = k switch
            {
                EnemyKind.Runner => "Models/Characters/EnemyRunner",
                EnemyKind.Brute => "Models/Characters/EnemyBruteBoss",
                EnemyKind.WardenBoss => "Models/Characters/EnemyBruteBoss",
                _ => "Models/Characters/EnemyWalker"
            };
            Color tint = k switch
            {
                EnemyKind.Runner => new Color(0.56f, 0.45f, 0.36f),
                EnemyKind.Brute => new Color(0.32f, 0.28f, 0.26f),
                EnemyKind.WardenBoss => new Color(0.45f, 0.14f, 0.12f),
                _ => new Color(0.40f, 0.46f, 0.36f)
            };
            float visualScale = k == EnemyKind.WardenBoss ? 1.18f : (k == EnemyKind.Brute ? 0.96f : 1.0f);
            var mat = Resources.Load<Material>("Materials/SkinInfected");
            if (mat == null) mat = Resources.Load<Material>("Base");

            e.rig = new CharacterRig(go.transform, k.ToString(), meshPath, mat, tint, 0f, visualScale);

            // Stylized fallback silhouette only if OBJ model wasn't imported yet
            if (!e.rig.HasMesh)
            {
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localPosition = Vector3.up * (h * 0.5f);
                body.transform.localScale = new Vector3(r * 1.9f, h * 0.5f, r * 1.9f);
                if (mat != null)
                {
                    var m = new Material(mat);
                    m.SetColor("_BaseColor", tint);
                    body.GetComponent<Renderer>().material = m;
                }
            }

            // Glowing eyes / beacon on boss for terrifying silhouette in fog
            if (k == EnemyKind.WardenBoss)
            {
                var eyeGlow = new GameObject("BossAura").AddComponent<Light>();
                eyeGlow.transform.SetParent(go.transform, false);
                eyeGlow.transform.localPosition = Vector3.up * 2.2f + Vector3.forward * 0.4f;
                eyeGlow.color = new Color(1f, 0.18f, 0.08f);
                eyeGlow.range = 9f;
                eyeGlow.intensity = 4.5f;
            }

            e.agent = go.AddComponent<NavMeshAgent>();
            e.agent.radius = r;
            e.agent.height = h;
            e.agent.speed = 1.25f;
            e.agent.acceleration = 10f;
            e.agent.angularSpeed = 360f;
            e.agent.stoppingDistance = e.attackReach * 0.72f;
            return e;
        }

        public void Hear(Vector3 sourcePos, float radius)
        {
            if (IsDead) return;
            float dist = Vector3.Distance(transform.position, sourcePos);
            if (dist <= radius)
            {
                lastSeenPos = sourcePos;
                alertTimer = Mathf.Max(alertTimer, IsBoss ? 18f : 10f);
                if (state == EnemyState.Patrol)
                {
                    state = EnemyState.Investigate;
                    PlayGroan();
                }
            }
        }

        public void ForceAggro(Vector3 targetPos)
        {
            if (IsDead) return;
            lastSeenPos = targetPos;
            alertTimer = 25f;
            state = EnemyState.Chase;
            if (IsBoss) AudioManager.Instance?.Play3D("sfx_boss_roar", transform.position, 1.0f);
            else PlayGroan();
        }

        public void TakeDamage(float dmg, Vector3 hitPoint)
        {
            if (IsDead) return;
            hp -= dmg;
            alertTimer = 14f;
            if (gm.player != null) lastSeenPos = gm.player.transform.position;
            rig?.Trigger("Hit");
            AudioManager.Instance?.Play3D("sfx_hit_enemy", hitPoint, 0.7f);

            if (hp <= 0f)
            {
                hp = 0f;
                state = EnemyState.Dead;
                strikeTime = 0f;
                rig?.Trigger("Die");
                if (agent != null && agent.enabled) agent.enabled = false;
                if (col != null) col.enabled = false;
                gm.OnEnemyDefeated(this);
                return;
            }

            // Boss phase 2 enrage at 50% HP
            if (IsBoss && !enraged && hp <= maxHp * 0.5f)
            {
                enraged = true;
                AudioManager.Instance?.Play3D("sfx_boss_roar", transform.position, 1.0f);
                gm.ShowToast("THE IRON WARDEN ENRAGES!");
                gm.SetStormMood(enraged: true);
            }

            // Normal enemies stagger briefly; boss resists stunlock
            if (!IsBoss && kind != EnemyKind.Brute)
            {
                staggerTimer = 0.28f;
                strikeTime = 0f;
                state = EnemyState.Stagger;
            }
        }

        public void RestoreState(float savedHp, Vector3 savedPos, bool dead)
        {
            hp = savedHp;
            if (dead || hp <= 0f)
            {
                hp = 0f;
                state = EnemyState.Dead;
                if (agent != null && agent.enabled) agent.enabled = false;
                if (col != null) col.enabled = false;
                gameObject.SetActive(false);
                return;
            }
            gameObject.SetActive(true);
            if (col != null) col.enabled = true;
            if (agent != null)
            {
                agent.enabled = true;
                if (agent.isOnNavMesh) agent.Warp(savedPos);
                else transform.position = savedPos;
            }
            rig?.ResetAlive();
            enraged = IsBoss && hp <= maxHp * 0.5f;
        }

        void PlayGroan()
        {
            if (groanCooldown > 0f) return;
            groanCooldown = Random.Range(4.5f, 8f);
            AudioManager.Instance?.Play3D(IsBoss ? "sfx_boss_roar" : "sfx_enemy_alert", transform.position, IsBoss ? 0.95f : 0.65f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            groanCooldown -= dt;
            if (IsDead) { rig?.Tick(0f, false, dt); return; }
            if (gm.State != GameState.Playing || agent == null || !agent.enabled || !agent.isOnNavMesh)
            {
                rig?.Tick(0f, false, dt);
                return;
            }

            var player = gm.player;
            Vector3 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;
            Vector3 flatTo = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float sightRange = player.IsCrouching ? 10.5f : 16f;
            bool inCone = dist < 3.2f || Vector3.Angle(transform.forward, flatTo.normalized) < 70f;
            bool hasLos = player.hp > 0f && dist < sightRange && inCone &&
                          !Physics.Raycast(transform.position + Vector3.up * 1.3f, (toPlayer + Vector3.up * 0.2f).normalized, dist - 0.5f, ~(1 << 2));

            if (hasLos)
            {
                if (!hasSpottedPlayer) { hasSpottedPlayer = true; PlayGroan(); }
                alertTimer = IsBoss ? 22f : 11f;
                lastSeenPos = player.transform.position;
                state = EnemyState.Chase;
                if (IsBoss && !gm.bossTriggered) gm.TriggerBossEncounter(this);
            }
            else if (alertTimer > 0f)
            {
                alertTimer -= dt;
                if (alertTimer <= 0f) { state = EnemyState.Patrol; hasSpottedPlayer = false; }
            }

            if (staggerTimer > 0f)
            {
                staggerTimer -= dt;
                agent.isStopped = true;
                rig?.Tick(0f, false, dt);
                return;
            }

            // Enraged Boss charge lunge
            if (IsBoss && enraged && chargeTimer <= 0f && dist > 5.5f && dist < 13f && hasLos && Time.time > nextAttackTime + 1.2f)
            {
                chargeTimer = 0.85f;
                chargeDir = flatTo.normalized;
                nextAttackTime = Time.time + 3.6f;
                state = EnemyState.Charge;
                AudioManager.Instance?.Play3D("sfx_boss_roar", transform.position, 0.9f);
            }

            if (state == EnemyState.Charge)
            {
                chargeTimer -= dt;
                agent.isStopped = true;
                transform.position += chargeDir * (chaseSpeed * 2.55f * dt);
                transform.rotation = Quaternion.LookRotation(chargeDir);
                if (dist < 2.2f)
                {
                    player.TakeDamage(damage * 1.15f);
                    chargeTimer = 0f;
                    state = EnemyState.Chase;
                }
                else if (chargeTimer <= 0f) state = EnemyState.Chase;
                rig?.Tick(chaseSpeed * 2.2f, false, dt);
                return;
            }

            // Attack windup & telegraph
            if (strikeTime > 0f)
            {
                agent.isStopped = true;
                if (flatTo.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatTo.normalized), dt * 8f);
                if (Time.time >= strikeTime)
                {
                    strikeTime = 0f;
                    if (dist <= attackReach + 0.55f && player.hp > 0f)
                    {
                        player.TakeDamage(enraged ? damage * 1.2f : damage);
                        if (IsBoss) player.AddCameraShake(0.32f);
                    }
                    state = EnemyState.Chase;
                }
                rig?.Tick(0f, false, dt);
                return;
            }

            agent.isStopped = false;
            float speedMul = enraged ? 1.38f : 1f;
            agent.speed = (state == EnemyState.Chase || state == EnemyState.Investigate) ? chaseSpeed * speedMul : 1.25f;

            if (hasLos)
            {
                agent.SetDestination(lastSeenPos);
                if (dist <= attackReach && Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + (enraged ? 1.15f : 1.55f);
                    strikeTime = Time.time + windupDuration;
                    state = EnemyState.Windup;
                    rig?.Trigger("Attack");
                }
            }
            else if (state == EnemyState.Investigate || state == EnemyState.Chase)
            {
                agent.SetDestination(lastSeenPos);
                if (!agent.pathPending && agent.remainingDistance < 1.2f)
                {
                    Vector2 wander = Random.insideUnitCircle * 4f;
                    agent.SetDestination(lastSeenPos + new Vector3(wander.x, 0f, wander.y));
                }
            }
            else
            {
                if (!agent.pathPending && agent.remainingDistance < 1.2f)
                {
                    Vector2 wander = Random.insideUnitCircle * 6f;
                    agent.SetDestination(homePos + new Vector3(wander.x, 0f, wander.y));
                }
            }

            rig?.Tick(agent.velocity.magnitude, false, dt);
        }
    }
}
