using UnityEngine;

// Uses Resources/Characters/<name> (rigged prefab + Animator) when present.
public class CharacterVisual {
    readonly Animator a;
    public bool Has => a;
    public CharacterVisual(Transform parent, string name, float y) {
        var prefab = Resources.Load<GameObject>("Characters/" + name);
        if (!prefab) return;
        var m = Object.Instantiate(prefab, parent, false);
        m.transform.localPosition = Vector3.up * y;
        a = m.GetComponentInChildren<Animator>();
        if (a) a.applyRootMotion = false;
    }
    public void Move(float speed, bool aim) { if (!a) return; a.SetFloat("Speed", speed, .1f, Time.deltaTime); a.SetBool("Aim", aim); }
    public void Play(string trigger) { if (a) a.SetTrigger(trigger); }
}
