using UnityEngine;
using UnityEngine.AI;

public class Enemy : MonoBehaviour {
    public enum Kind { Walker, Runner, Brute }
    public float hp;
    float maxHp, chase, damage, alert, nextHit, stagger, strikeAt;
    NavMeshAgent agent; Game game; Vector3 home, lastSeen; CharacterVisual visual;

    public static Enemy Spawn(Vector3 p, Game g, Kind k) {
        var o = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        o.name = k.ToString(); o.transform.position = p + Vector3.up;
        var e = o.AddComponent<Enemy>(); e.game = g; e.home = p;
        e.maxHp = e.hp = k == Kind.Brute ? 600 : k == Kind.Runner ? 70 : 100;
        e.chase = k == Kind.Runner ? 4.3f : k == Kind.Brute ? 2.6f : 3.2f;
        e.damage = k == Kind.Brute ? 34 : k == Kind.Runner ? 12 : 18;
        g.Paint(o, k == Kind.Brute ? new Color(.3f, .08f, .06f) : k == Kind.Runner ? new Color(.45f, .35f, .25f) : new Color(.3f, .36f, .27f));
        if (k == Kind.Brute) o.transform.localScale = Vector3.one * 1.4f;
        e.visual = new CharacterVisual(o.transform, k.ToString(), -1);
        if (e.visual.Has) o.GetComponent<Renderer>().enabled = false;
        e.agent = o.AddComponent<NavMeshAgent>(); e.agent.baseOffset = 1;
        return e;
    }
    public void Hear(Vector3 p) { if (hp > 0 && Vector3.Distance(p, transform.position) < 20) { lastSeen = p; alert = 9; } }
    public void Damage(float d) {
        if (hp <= 0) return;
        hp -= d; alert = 9; lastSeen = game.player.transform.position;
        if (maxHp < 500) { stagger = .25f; strikeAt = 0; }   // the boss cannot be stunlocked
        visual.Play(hp > 0 ? "Hit" : "Die");
        if (hp > 0) return;
        if (!visual.Has) { gameObject.SetActive(false); return; }
        agent.enabled = false; GetComponent<Collider>().enabled = false;
    }
    public void Restore(float health, Vector3 pos) {
        hp = health; if (hp <= 0) { gameObject.SetActive(false); return; }
        agent.Warp(pos - Vector3.up);
    }
    void Update() {
        if (hp <= 0 || !agent.isOnNavMesh) return;
        var p = game.player; var to = p.transform.position + Vector3.up - transform.position;
        float d = to.magnitude;
        bool sees = p.hp > 0 && d < 14 && (d < 3 || Vector3.Angle(transform.forward, to) < 65)
            && !Physics.Raycast(transform.position, to.normalized, d - .5f, ~(1 << 2));
        if (sees) { alert = 9; lastSeen = p.transform.position; }
        alert -= Time.deltaTime; stagger -= Time.deltaTime;
        agent.isStopped = stagger > 0 || strikeAt > 0;
        bool enraged = maxHp >= 500 && hp < maxHp / 2;
        agent.speed = alert > 0 ? chase * (enraged ? 1.5f : 1) : 1.2f;
        if (sees) agent.SetDestination(lastSeen);
        else if (!agent.pathPending && agent.remainingDistance < 1) {   // search last position, else patrol home
            var r = Random.insideUnitCircle * 5;
            agent.SetDestination((alert > 0 ? lastSeen : home) + new Vector3(r.x, 0, r.y));
        } else if (alert > 8.9f) agent.SetDestination(lastSeen);
        float reach = maxHp >= 500 ? 2.5f : 1.8f;
        if (sees && d < reach && Time.time > nextHit && stagger <= 0) { nextHit = Time.time + 1.4f; strikeAt = Time.time + .5f; visual.Play("Attack"); }
        if (strikeAt > 0 && Time.time >= strikeAt) { strikeAt = 0; if (d < reach + .4f) p.Hurt(damage); }
        visual.Move(agent.velocity.magnitude, false);
    }
}
