using UnityEngine;

namespace TaninSokuJigoku
{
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
