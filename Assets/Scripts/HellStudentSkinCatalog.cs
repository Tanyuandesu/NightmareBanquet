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
            if (art != null) return art;

            // Overlay art is a shared WEAPON, not a character identity.
            // Student A's old paths take priority for full compatibility.
            if (name == "BatOverlay" || name == "MegaphoneOverlay")
            {
                if (SkinId == "StudentA")
                {
                    art = Resources.Load<Texture2D>("HellStudent/" + name);
                    if (art != null) return art;
                }
                art = Resources.Load<Texture2D>(
                    "HellStudent/Shared/" + name);
                if (art != null) return art;
                return Resources.Load<Texture2D>("HellStudent/" + name);
            }
            // Never borrow another student's body, attacks, or attack
            // weapon overlay: those must match the actual character poses.
            if (SkinId != "StudentA") return null;

            // Student A's existing root-level PNG files must keep working.
            string legacy;
            switch (name)
            {
                case "Body": legacy = "StudentA"; break;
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


        /// <summary>
        /// A character may use a different VISUAL melee prop without creating
        /// a new Rusher combat class. Add MeleeStyle.txt containing "Fists"
        /// beside that character's Body and FistAttackSouth PNG.
        /// </summary>
        public bool UsesFistMelee
        {
            get
            {
                TextAsset marker = Resources.Load<TextAsset>(
                    "HellStudent/" + SkinId + "/MeleeStyle");
                return marker != null &&
                    string.Equals(marker.text.Trim(), "Fists",
                        System.StringComparison.OrdinalIgnoreCase);
            }
        }

        public string ExpectedPath(string name)
        {
            return "Assets/Resources/HellStudent/" + SkinId + "/" + name + ".png";
        }

        // Optional StudentB/WeaponGrip.txt: batX,batY,megaphoneX,megaphoneY.
        // Pixel coordinates are relative to the TOP-LEFT of the South 124px cell.
        // Missing grip keeps character-owned overlays static. Borrowed
        // overlays may use Student A's pivot as a provisional preview.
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

        // Optional per-skin hand alignment for shared overlay atlases.
        // Format: Role, DirectionIndex, FrameIndex, DeltaX, DeltaY
        // Role = Bat/Megaphone; direction 0..7, frame 0..8; * matches all.
        // Pixel delta is in SOURCE image coordinates: +X right, +Y down.
        // Specific entries should appear after broad wildcard defaults.
        public Vector2[,] LoadWeaponOffsets(string role)
        {
            var offsets = new Vector2[8, 9];
            TextAsset asset = Resources.Load<TextAsset>(
                "HellStudent/" + SkinId + "/WeaponOffsets");
            if (asset == null) return offsets;
            string[] lines = asset.text.Replace("\r", "").Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] cells = line.Split(',');
                // Lines for other weapon roles do not apply here.
                if (cells.Length > 0 &&
                    !string.Equals(cells[0].Trim(), role,
                        System.StringComparison.OrdinalIgnoreCase))
                    continue;
                int direction = -1, frame = -1;
                float dx = 0f, dy = 0f;
                bool valid = cells.Length == 5 &&
                    TryParseAxis(cells[1].Trim(), 7, out direction) &&
                    TryParseAxis(cells[2].Trim(), 8, out frame) &&
                    float.TryParse(cells[3].Trim(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out dx) &&
                    float.TryParse(cells[4].Trim(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out dy);
                if (!valid)
                {
                    HellStudentSkinCatalog.WarnOnce(
                        SkinId + "/offset-line-" + index,
                        "HELL PixelLab [" + SkinId +
                        "]: invalid WeaponOffsets.txt line " + (index + 1) +
                        "; expected Bat,*,*,dx,dy or Megaphone,0,4,dx,dy.");
                    continue;
                }
                // Reject non-finite values and accidental large corrections.
                if (float.IsNaN(dx) || float.IsInfinity(dx) ||
                    float.IsNaN(dy) || float.IsInfinity(dy) ||
                    Mathf.Abs(dx) > 124f || Mathf.Abs(dy) > 124f)
                {
                    HellStudentSkinCatalog.WarnOnce(
                        SkinId + "/offset-range-" + index,
                        "HELL PixelLab [" + SkinId +
                        "]: WeaponOffsets.txt line " + (index + 1) +
                        " exceeds the supported +/-124 pixel correction.");
                    continue;
                }
                for (int d = 0; d < 8; d++)
                    if (direction < 0 || direction == d)
                        for (int f = 0; f < 9; f++)
                            if (frame < 0 || frame == f)
                                offsets[d, f] = new Vector2(dx, dy);
            }
            return offsets;
        }


        // Optional real South melee trajectory. Hand position still comes
        // from BatAttack entries in WeaponOffsets.txt; these orient the bat.
        // A positive Unity Z angle raises a down-pointing bat IMAGE LEFT.
        public bool TryLoadBatAttackAngles(out float[] angles)
        {
            angles = null;
            TextAsset asset = Resources.Load<TextAsset>(
                "HellStudent/" + SkinId + "/BatAttackAngles");
            if (asset == null) return false;
            string[] parts = asset.text.Trim().Split(',');
            if (parts.Length != 9)
            {
                HellStudentSkinCatalog.WarnOnce(SkinId + "/bad-bat-angles",
                    "HELL PixelLab [" + SkinId +
                    "]: BatAttackAngles.txt needs 9 comma-separated degrees.");
                return false;
            }
            float[] loaded = new float[9];
            for (int i = 0; i < loaded.Length; i++)
            {
                float angle;
                if (!float.TryParse(parts[i].Trim(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out angle) ||
                    float.IsNaN(angle) || float.IsInfinity(angle) ||
                    angle < -180f || angle > 180f)
                {
                    HellStudentSkinCatalog.WarnOnce(SkinId + "/bad-bat-angles",
                        "HELL PixelLab [" + SkinId +
                        "]: invalid BatAttackAngles.txt at frame " + i +
                        "; using legacy procedural rotation.");
                    return false;
                }
                loaded[i] = angle;
            }
            angles = loaded;
            return true;
        }

        private static bool TryParseAxis(string token, int max, out int index)
        {
            index = -1;
            if (token == "*") return true;
            return int.TryParse(token,
                        System.Globalization.NumberStyles.Integer,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out index) && index >= 0 && index <= max;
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

        /// <summary>
        /// Deliberate first formal playtest cohort, not every installed skin.
        /// Only A/B/C/D/E can be drawn after the matching visual assets validate.
        /// Reject incomplete art packs as a WHOLE so each identity can appear
        /// independently in any combat class without invisible/fallback roles.
        /// </summary>
        public static List<string> AvailableFormalSkinIds()
        {
            string[] candidates = { "StudentA", "StudentB", "StudentC", "StudentD", "StudentE" };
            var ready = new List<string>();
            foreach (string id in candidates)
            {
                var skin = Resolve(id);
                var missing = new List<string>();
                CheckFormalSheet(skin, "Body", 1116, 2108, missing);
                // Rusher remains the SAME melee enemy. The visible weapon
                // can be a bat or the student's two bare fists.
                bool bareFists = skin.UsesFistMelee;
                // Both male students are explicitly unarmed by art design.
                // Do not silently equip one with the shared bat when a
                // missing marker would otherwise trigger the bat branch.
                if ((id == "StudentD" || id == "StudentE") && !bareFists)
                    missing.Add("MeleeStyle.txt must specify Fists");
                if (bareFists)
                    CheckFormalSheet(skin, "FistAttackSouth", 1116, 124, missing);
                else
                {
                    CheckFormalSheet(skin, "BatOverlay", 1116, 992, missing);
                    CheckFormalSheet(skin, "BatAttackSouth", 1116, 124, missing);
                }
                // Shooter always keeps its separate megaphone overlay.
                CheckFormalSheet(skin, "MegaphoneOverlay", 1116, 992, missing);
                CheckFormalSheet(skin, "FingerAttackSouth", 1116, 124, missing);
                CheckFormalSheet(skin, "BookAttackSouth", 1116, 124, missing);
                if (missing.Count == 0) ready.Add(id);
                else WarnOnce("formal-missing-" + id,
                    "HELL FORMAL ART [" + id + "] excluded from random pool: " +
                    string.Join(", ", missing.ToArray()) +
                    ". Gameplay remains unchanged.");
            }
            return ready;
        }

        private static void CheckFormalSheet(HellStudentSkinDefinition skin,
                                             string asset, int width, int height,
                                             List<string> missing)
        {
            Texture2D texture = skin.Load(asset);
            if (texture == null || texture.width != width ||
                texture.height != height)
                missing.Add(asset + " (" + width + "x" + height + ")");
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
