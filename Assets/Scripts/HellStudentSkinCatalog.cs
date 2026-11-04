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

    /// <summary>
    /// Visual-only tag, assigned before enemy brain Initialize.
    /// Does not interact with NavMesh, projectiles, AI or damage.
    /// </summary>
    public sealed class HellStudentSkinTag : MonoBehaviour
    {
        [SerializeField] private string skinId = HellStudentSkinCatalog.DefaultSkinId;
        public string SkinId { get { return skinId; } }
        public void Assign(string id)
        {
            skinId = HellStudentSkinCatalog.Resolve(id).SkinId;
        }
    }
}
