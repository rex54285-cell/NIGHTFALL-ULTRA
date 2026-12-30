using UnityEngine;
using UnityEngine.AI;

namespace NightfallUltra
{
    public class Interactable : MonoBehaviour
    {
        public string id;
        public InteractKind kind;
        public string label = "Interact";
        public string requiredKeyId;
        public string noteId;
        public string weaponId;
        public int amount = 1;
        public int puzzleOrder; // 1, 2, 3 for belltower circuit puzzle
        public bool isOpen;
        public bool isSolved;

        Quaternion closedRot;
        Quaternion openRot;
        bool hasRot;
        NavMeshObstacle obstacle;
        Renderer cachedRenderer;
        Light indicatorLight;

        void Start()
        {
            closedRot = transform.rotation;
            openRot = closedRot * Quaternion.Euler(0, 95f, 0);
            hasRot = true;
            obstacle = GetComponent<NavMeshObstacle>();
            cachedRenderer = GetComponentInChildren<Renderer>();
            indicatorLight = GetComponentInChildren<Light>();
        }

        public void SetDoorOpen(bool open)
        {
            isOpen = open;
            if (!hasRot) { closedRot = transform.rotation; openRot = closedRot * Quaternion.Euler(0, 95f, 0); hasRot = true; }
            if (obstacle != null) obstacle.enabled = !open;
        }

        public void SetSwitchLit(bool lit)
        {
            isSolved = lit;
            if (cachedRenderer != null)
                cachedRenderer.material.SetColor("_BaseColor", lit ? new Color(0.2f, 0.95f, 0.45f) : DefaultSwitchColor());
            if (indicatorLight != null)
                indicatorLight.color = lit ? new Color(0.2f, 1f, 0.45f) : DefaultSwitchColor();
        }

        Color DefaultSwitchColor() => puzzleOrder switch
        {
            1 => new Color(0.95f, 0.65f, 0.12f), // Amber
            2 => new Color(0.90f, 0.16f, 0.18f), // Crimson
            _ => new Color(0.18f, 0.55f, 0.98f)  // Cobalt
        };

        void Update()
        {
            if (kind == InteractKind.LockedDoor || kind == InteractKind.EscapeGate)
            {
                if (hasRot)
                    transform.rotation = Quaternion.Slerp(transform.rotation, isOpen ? openRot : closedRot, Time.deltaTime * 4.5f);
            }
            else if (kind == InteractKind.PickupKey || kind == InteractKind.PickupFuse || kind == InteractKind.PickupMedkit || kind == InteractKind.PickupBattery)
            {
                transform.Rotate(0, Time.deltaTime * 38f, 0, Space.World);
            }
        }

        public string GetPrompt(InventorySystem inv)
        {
            return kind switch
            {
                InteractKind.LockedDoor => isOpen ? "" : (string.IsNullOrEmpty(requiredKeyId) || inv.HasKey(requiredKeyId)
                    ? $"[E] Open {label}"
                    : $"[E] Locked — needs {requiredKeyId.Replace("_", " ").ToUpperInvariant()}"),
                InteractKind.EscapeGate => isOpen ? "" : (inv.HasKey("chapel_emblem")
                    ? "[E] Unlock Escape Gate"
                    : "[E] Sealed — defeat Warden for Gate Emblem"),
                InteractKind.Generator => GameManager.Instance != null && GameManager.Instance.generatorPowered
                    ? "Generator running"
                    : (inv.FuseCount >= 2 ? "[E] Install Fuses & Restore Power" : $"[E] Needs 2 Fuses ({inv.FuseCount}/2)"),
                InteractKind.PuzzleSwitch => isSolved ? $"{label} (Active)" : $"[E] Throw {label}",
                InteractKind.LoreNote => $"[E] Read {label}",
                InteractKind.SupplyCrate => "[E] Search Supply Crate",
                _ => $"[E] Take {label}"
            };
        }
    }
}
