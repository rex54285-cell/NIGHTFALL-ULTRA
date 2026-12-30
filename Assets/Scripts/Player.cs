using UnityEngine;
using System.Collections;
using UnityEngine.Rendering.Universal;

[System.Serializable]
public class Weapon {
    public string name; public int clip, size, reserve, pellets; public float damage, delay, spread;
}

public class Player : MonoBehaviour {
    public float hp = 100; public int medkits = 1, current; public bool hasFuse, aiming, reloading;
    public Weapon[] weapons = {
        new Weapon { name = "Pistol", clip = 12, size = 12, reserve = 36, pellets = 1, damage = 34, delay = .3f, spread = .01f },
        new Weapon { name = "Shotgun", clip = 4, size = 4, reserve = 12, pellets = 8, damage = 14, delay = .9f, spread = .07f } };
    CharacterController cc; Camera cam; float yaw, pitch = 8, next; CharacterVisual visual;
    public Weapon W => weapons[current];

    public void Init(Vector3 pos) {
        transform.position = pos; gameObject.layer = 2;
        cc = gameObject.AddComponent<CharacterController>(); cc.center = Vector3.up * .9f; cc.height = 1.8f; cc.radius = .35f;
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(body.GetComponent<Collider>()); body.transform.SetParent(transform, false);
        body.transform.localPosition = Vector3.up * .9f; body.transform.localScale = new Vector3(.6f, .9f, .6f);
        Game.I.Paint(body, new Color(.1f, .18f, .25f));
        visual = new CharacterVisual(transform, "Player", 0);
        if (visual.Has) Destroy(body);
        cam = Camera.main ? Camera.main : new GameObject("Cam").AddComponent<Camera>();
        cam.tag = "MainCamera"; cam.GetUniversalAdditionalCameraData().renderPostProcessing = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor;
        if (!cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
        var torch = cam.gameObject.AddComponent<Light>();
        torch.type = LightType.Spot; torch.range = 25; torch.spotAngle = 55; torch.intensity = 25; torch.shadows = LightShadows.Soft;
    }

    public void Tick(Vector2 move, Vector2 look, bool fire) {
        if (hp <= 0 || Time.timeScale == 0) return;
        yaw += look.x; pitch = Mathf.Clamp(pitch - look.y, -35, 55);
        var flat = Quaternion.Euler(0, yaw, 0);
        cc.SimpleMove(flat * new Vector3(move.x, 0, move.y) * (aiming ? 2f : 4.5f));
        transform.rotation = flat; visual.Move(move.magnitude * (aiming ? 2f : 4.5f), aiming);
        var rot = Quaternion.Euler(pitch, yaw, 0);
        var pivot = transform.position + Vector3.up * 1.6f + flat * Vector3.right * (aiming ? .65f : .35f);
        float dist = aiming ? 1.6f : 3.5f;
        if (Physics.SphereCast(pivot, .2f, rot * Vector3.back, out var h, dist)) dist = h.distance;
        cam.transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist, rot);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, aiming ? 45 : 62, 10 * Time.deltaTime);
        if (fire) Shoot();
    }

    void Shoot() {
        if (reloading || Time.time < next) return;
        if (W.clip == 0) { Reload(); return; }
        next = Time.time + W.delay; W.clip--; visual.Play("Shoot");
        // start the ray at the player's depth so nothing behind them can be hit
        var origin = cam.transform.position + cam.transform.forward * Vector3.Dot(transform.position + Vector3.up * 1.6f - cam.transform.position, cam.transform.forward);
        for (int i = 0; i < W.pellets; i++) {
            var dir = cam.transform.forward + Random.insideUnitSphere * W.spread * (aiming ? .5f : 1.5f);
            if (Physics.Raycast(origin, dir, out var hit, 60, ~(1 << 2)))
                hit.collider.GetComponentInParent<Enemy>()?.Damage(W.damage);
        }
        foreach (var e in Game.I.enemies) e.Hear(transform.position);
    }
    public void Reload() { if (!reloading && W.clip < W.size && W.reserve > 0) StartCoroutine(Reloading()); }
    IEnumerator Reloading() {
        reloading = true; var w = W; visual.Play("Reload");
        yield return new WaitForSeconds(1.4f);
        int n = Mathf.Min(w.size - w.clip, w.reserve); w.clip += n; w.reserve -= n; reloading = false;
    }
    public void Hurt(float d) { if (hp <= 0) return; hp -= d; visual.Play(hp > 0 ? "Hit" : "Die"); }
    public void Swap() { if (!reloading) current = (current + 1) % weapons.Length; }
    public void Heal() { if (medkits > 0 && hp > 0 && hp < 100) { medkits--; hp = Mathf.Min(100, hp + 50); } }
    public void Interact() {
        foreach (var c in Physics.OverlapSphere(transform.position + Vector3.up, 1.8f))
            if (c.TryGetComponent(out Interactable it)) { Game.I.Use(it); return; }
    }
    public void Teleport(Vector3 p) { cc.enabled = false; transform.position = p; cc.enabled = true; }
}
