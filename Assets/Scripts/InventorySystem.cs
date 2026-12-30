using System.Collections.Generic;
using UnityEngine;

namespace NightfallUltra
{
    public class InventorySystem : MonoBehaviour
    {
        public readonly List<InventoryItem> items = new List<InventoryItem>();
        public readonly HashSet<string> keys = new HashSet<string>();
        public readonly HashSet<string> fuses = new HashSet<string>();
        public readonly List<string> readNoteIds = new List<string>();
        public readonly Dictionary<string, string> noteTitles = new Dictionary<string, string>();
        public readonly Dictionary<string, string> noteBodies = new Dictionary<string, string>();

        public int medkits = 2;
        public int batteries = 1;

        public void ResetAll()
        {
            items.Clear();
            keys.Clear();
            fuses.Clear();
            readNoteIds.Clear();
            noteTitles.Clear();
            noteBodies.Clear();
            medkits = 2;
            batteries = 1;
        }

        public void AddItem(string id, string title, string description, string category, int amount = 1)
        {
            var existing = items.Find(i => i.id == id);
            if (existing != null) existing.count += amount;
            else items.Add(new InventoryItem { id = id, title = title, description = description, category = category, count = amount });
        }

        public void AddKey(string keyId, string title, string description)
        {
            if (keys.Add(keyId))
                AddItem(keyId, title, description, "Key", 1);
        }

        public bool HasKey(string keyId) => keys.Contains(keyId);

        public void AddFuse(string fuseId, string title, string description)
        {
            if (fuses.Add(fuseId))
                AddItem(fuseId, title, description, "Quest", 1);
        }

        public int FuseCount => fuses.Count;

        public void AddNote(string noteId, string title, string body)
        {
            if (!readNoteIds.Contains(noteId))
            {
                readNoteIds.Add(noteId);
                noteTitles[noteId] = title;
                noteBodies[noteId] = body;
                AddItem(noteId, title, "Readable field note", "Note", 1);
            }
        }

        public void Restore(SaveData data)
        {
            ResetAll();
            medkits = data.medkits;
            batteries = data.batteries;
            if (data.keys != null)
            {
                foreach (var k in data.keys)
                {
                    if (k.StartsWith("fuse_"))
                        AddFuse(k, PrettyName(k), "High-voltage substation cartridge fuse.");
                    else
                        AddKey(k, PrettyName(k), "Recovered village key item.");
                }
            }
            if (data.readNoteIds != null)
            {
                foreach (var nid in data.readNoteIds)
                    AddNote(nid, PrettyName(nid), LoreCatalog.GetBody(nid));
            }
        }

        public string[] ExportKeysAndFuses()
        {
            var list = new List<string>(keys);
            list.AddRange(fuses);
            return list.ToArray();
        }

        static string PrettyName(string id)
        {
            return id.Replace("_", " ").ToUpperInvariant();
        }
    }

    public static class LoreCatalog
    {
        public static string GetTitle(string id)
        {
            return id switch
            {
                "note_watchman" => "WATCHMAN'S LOG — NOV 12",
                "note_chapel" => "CHAPEL BELLTOWER ORDER",
                "note_substation" => "SUBSTATION WARNING",
                _ => "TORN FIELD NOTE"
            };
        }

        public static string GetBody(string id)
        {
            return id switch
            {
                "note_watchman" =>
                    "Ravenshollow went silent before midnight.\n\n" +
                    "The north gate runs on the Substation Generator, but someone pulled both fuses.\n" +
                    "I locked the Farmhouse door with the RUSTY KEY on the west porch.\n" +
                    "Find the key inside the yard crates, check the Chapel for the circuit code, " +
                    "and stay out of the rain when the belltower groans.",
                "note_chapel" =>
                    "BELLTOWER CIRCUIT SEQUENCE:\n\n" +
                    "Throw the three brass breakers in order:\n" +
                    "   1. AMBER (West Pillar)\n" +
                    "   2. CRIMSON (Center Altar)\n" +
                    "   3. COBALT (East Pillar)\n\n" +
                    "Once sealed, the Chapel iron reliquary releases the IRON KEY to the Crypt Cellar.\n" +
                    "Forgive us — something in armor patrols the North Courtyard.",
                "note_substation" =>
                    "HIGH VOLTAGE NOTICE:\n\n" +
                    "Both FUSE A (Substation Yard) and FUSE B (Crypt Cellar) are required to energize the North Gate.\n" +
                    "Expect surges. If the Warden wakes, aim for staggered shots and keep moving around the stone pillars.\n" +
                    "A tactical carbine was left by the north barricade.",
                _ => "The ink has bled into the rainwater."
            };
        }
    }
}
