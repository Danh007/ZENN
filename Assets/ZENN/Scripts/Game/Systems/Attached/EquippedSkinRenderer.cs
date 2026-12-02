/*
 * EquippedSkinRenderer: keeps a mesh's material in sync with the skin the player has equipped
 * In practice: put it on the player's ball; buy a new skin in the shop and the ball's material changes to match, including the next time a level loads.
 * Used by: objects with a MeshRenderer that should wear the equipped skin (the player ball)
 * Depends on: Services.Skins (Systems), SkinDefinition (Core), MeshRenderer
 * Notes:
 * - Swaps one material slot (materialIndex, Element 0 by default) and leaves the other slots alone.
 * - Needs Services.Skins to exist, so the game must start through Bootstrap (PlayFromBootstrap does this in the Editor).
 */
using UnityEngine;
using ZENN.Core;
using ZENN.Systems;

namespace ZENN.Gameplay
{
    [RequireComponent(typeof(MeshRenderer))]
    public class EquippedSkinRenderer : MonoBehaviour
    {
        [Tooltip("Material slot index on the MeshRenderer (Element 0 by default).")]
        [SerializeField] private int materialIndex = 0;

        private MeshRenderer targetRenderer;

        private void Awake()
        {
            targetRenderer = GetComponent<MeshRenderer>();
        }

        private void OnEnable()
        {
            Services.Skins.OnEquippedSkinChanged += HandleEquippedSkinChanged;
            RefreshSkin();
        }

        private void OnDisable()
        {
            Services.Skins.OnEquippedSkinChanged -= HandleEquippedSkinChanged;
        }

        // The event passes the skin id; reading the equipped skin again doesn't need it
        private void HandleEquippedSkinChanged(string _)
        {
            RefreshSkin();
        }

        public void RefreshSkin()
        {
            if (!Services.Skins.TryGetEquippedSkin(out SkinDefinition equippedSkin) || equippedSkin.material == null)
                return;

            // sharedMaterials swaps the asset itself, so no per-object material copy is created
            Material[] materials = targetRenderer.sharedMaterials;
            if (materialIndex < 0 || materialIndex >= materials.Length)
                return;

            if (materials[materialIndex] == equippedSkin.material)
                return;

            materials[materialIndex] = equippedSkin.material;
            targetRenderer.sharedMaterials = materials;
        }
    }
}