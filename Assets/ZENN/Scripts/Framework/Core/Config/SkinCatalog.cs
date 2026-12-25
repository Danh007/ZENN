/*
 * SkinCatalog: the list of all skins in the game, plus which one is the default, edited in the Inspector
 * In practice: add an entry with an id, name, icon, material and price, and the shop shows a new card for it; its material is what the ball wears when it is equipped.
 * Used by: Bootstrap (assigned in the Inspector, passed to SkinService)
 * Depends on: UnityEngine
 * Notes:
 * - Everything about a skin (name, icon, material, price) lives in its entry here.
 * - Also defines SkinDefinition (one skin's data), which has no file of its own.
 * - Skin ids are the keys stored in the save. They are matched ignoring case and surrounding spaces. Keep them unique, and don't rename one that players may already own.
 * - The default skin is the one named by defaultSkinId, or the first entry if that id isn't in the list.
 */
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace ZENN.Core
{
    [Serializable]
    public struct SkinDefinition
    {
        [Tooltip("Stable unique ID used for saving & equipping (e.g., 'default', 'blue_shader').")]
        public string id;

        [Tooltip("Shown in the Shop UI.")]
        public string displayName;

        [Tooltip("Optional preview icon for horizontal scroll cards.")]
        public Sprite icon;

        [Tooltip("Material applied to the sphere's MeshRenderer (Element 0).")]
        public Material material;

        [Tooltip("Price in coins. 0 means free.")]
        [Min(0)]
        // Renamed from fallbackCost; this keeps values already saved in the catalog asset
        // (safe to remove once the asset has been re-saved)
        [FormerlySerializedAs("fallbackCost")]
        public int cost;
    }

    [CreateAssetMenu(menuName = "Game/Skin Catalog", fileName = "SkinCatalog")]
    public class SkinCatalog : ScriptableObject
    {
        [SerializeField] private string defaultSkinId = "default";
        [SerializeField] private List<SkinDefinition> skins = new();

        public IReadOnlyList<SkinDefinition> Skins => skins;

        public bool TryGetSkin(string skinId, out SkinDefinition skin)
        {
            if (!string.IsNullOrWhiteSpace(skinId))
            {
                string wanted = skinId.Trim();

                for (int i = 0; i < skins.Count; i++)
                {
                    // Same matching rule as the rest of the skin code: ignore case and surrounding spaces
                    if (string.Equals(skins[i].id?.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
                    {
                        skin = skins[i];
                        return true;
                    }
                }
            }

            skin = default;
            return false;
        }

        public bool TryGetDefaultSkin(out SkinDefinition skin)
        {
            if (TryGetSkin(defaultSkinId, out skin))
            {
                return true;
            }

            // The configured default id isn't in the list: use the first skin instead
            if (skins.Count > 0)
            {
                skin = skins[0];
                return true;
            }

            skin = default;
            return false;
        }
    }
}