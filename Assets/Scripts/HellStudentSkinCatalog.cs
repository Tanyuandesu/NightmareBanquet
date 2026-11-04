using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>Character art only. Never selects combat role or stats.</summary>
    public sealed class HellStudentSkinDefinition
    {
        public string SkinId { get; private set; }
        public HellStudentSkinDefinition(string id) { SkinId = id; }

        public Texture2D Load(string name)
        {
            Texture2D art = Resources.Load<Texture2D>(
                "HellStudent/" + SkinId + "/" + name);
            if (art != null || SkinId != "StudentA") return art;

            // Student A's existing root-level PNG files must keep working.
            string legacy;
            switch (name)
            {
                case "Body": legacy = "StudentA"; break;
                case "BatOverlay": legacy = "BatOverlay"; break;
                case "MegaphoneOverlay": legacy = "MegaphoneOverlay"; break;
                case "BatAttackSouth": legacy = "StudentA_BatAttackSouth"; break;
                case "BatAttackSouth_Weapon":
                    legacy = "StudentA_BatAttackSouth_Weapon"; break;
                case "MegaphoneAttackSouth":
                    legacy = "StudentA_MegaphoneAttackSouth"; break;
                case "FingerAttackSouth":
                    legacy = "StudentA_RedPenAttackSouth"; break;
                case "BookAttackSouth":
                    legacy = "StudentA_BookAttackSouth"; break;
                default: return null;
            }
            return Resources.Load<Texture2D>("HellStudent/" + legacy);
        }

        public string ExpectedPath(string name)
        {
            return "Assets/Resources/HellStudent/" + SkinId + "/" + name + ".png";
        }

        // Optional StudentB/WeaponGrip.txt: batX,batY,megaphoneX,megaphoneY.
        // Pixel coordinates are relative to the TOP-LEFT of the South 124px cell.
        // No grip data for B..S means keep the authored overlay position
        // without applying Student A's procedural weapon pivot.
        public bool TryGetGrip(bool bat, out Vector2 pixels)
        {
            pixels = new Vector2(47f, 74f); // existing Student A pivot
            TextAsset asset = Resources.Load<TextAsset>(
                "HellStudent/" + SkinId + "/WeaponGrip");
            if (asset == null) return SkinId == "StudentA";
            string[] values = asset.text.Trim().Split(',');
            int offset = bat ? 0 : 2;
            if (values.Length != 4 ||
                !float.TryParse(values[offset].Trim(),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float x) ||
                !float.TryParse(values[offset + 1].Trim(),
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float y) ||
                x < 0f || x >= 124f || y < 0f || y >= 124f)
            {
                HellStudentSkinCatalog.WarnOnce(
                    SkinId + "/WeaponGrip-invalid",
                    "HELL PixelLab [" + SkinId +
                    "]: invalid WeaponGrip.txt; using aligned static overlay.");
                return SkinId == "StudentA";
            }
            pixels = new Vector2(x, y);
            return true;
        }
    }

    /// <summary>Discovers StudentA through StudentS from imported Resources.</summary>
    public static class HellStudentSkinCatalog
    {
        public const string DefaultSkinId = "StudentA";
        private static readonly HashSet<string> warned = new HashSet<string>();

        public static HellStudentSkinDefinition Resolve(string requested)
        {
            string id = string.IsNullOrEmpty(requested)
                ? DefaultSkinId : requested.Trim();
            if (id.Length != 8 || !id.StartsWith("Student") ||
                id[7] < 'A' || id[7] > 'S')
            {
                WarnOnce("bad-id:" + id,
                    "HELL PixelLab: invalid skinId " + id +
                    " (expected StudentA..StudentS); using StudentA.");
                id = DefaultSkinId;
            }
            return new HellStudentSkinDefinition(id);
        }

        public static List<string> AvailableSkinIds()
        {
            var result = new List<string>();
            for (char letter = 'A'; letter <= 'S'; letter++)
            {
                var skin = new HellStudentSkinDefinition("Student" + letter);
                Texture2D body = skin.Load("Body");
                if (body != null && body.width == 1116 && body.height == 2108)
                    result.Add(skin.SkinId);
            }
            return result;
        }

        // Independent random draw for a future opt-in formal mode.
        // Production currently uses legacy art until Unity acceptance.
        public static string PickRandomSkin(System.Random rng)
        {
            List<string> list = AvailableSkinIds();
            return list.Count == 0 ? DefaultSkinId : list[rng.Next(list.Count)];
        }

        public static void WarnOnce(string key, string message)
        {
            if (warned.Add(key)) Debug.LogWarning(message);
        }
    }

}
