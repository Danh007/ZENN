/*
 * CoinPickup: a collectable coin that bobs and spins, pays into the wallet when the player touches it, and stays gone once collected
 * In practice: the ball rolls into a coin, the coin vanishes and the coin counter goes up by coinValue. After leaving and re-entering the level, that coin does not come back.
 * Used by: coin objects placed in level scenes
 * Depends on: Services.Wallet (Systems), LevelStateManager, a trigger collider on the coin, the "Player" tag on the player
 * Notes:
 * - coinId must be unique within a scene and stay stable: it is the key stored in the level save. In the Editor it is generated when blank or duplicated. Don't change it on a level the player has progressed in, or that coin will respawn.
 * - The wallet is saved immediately on pickup, but the level save only on pause or unload, so a crash right after a pickup could pay the same coin out again.
 * - The "already collected" check runs in Start, after LevelStateManager's Awake has loaded the save.
 */
using System;
using UnityEngine;
using ZENN.Systems;

namespace ZENN.Gameplay
{
    public class CoinPickup : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string coinId;

        [Header("Movement Settings")]
        [SerializeField] private float bobHeight = 0.25f;
        [SerializeField] private float bobSpeed = 3f;
        [SerializeField] private float rotationSpeed = 45f;

        [Header("Pickup Settings")]
        [SerializeField] private int coinValue = 1;

        private Vector3 startPosition;
        private bool isCollected;

        public string CoinId => coinId;

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Prefab assets keep a blank id; each coin placed in a scene gets its own
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this))
                return;

            // Generate an id if blank, or if this coin was duplicated and now shares one
            if (string.IsNullOrWhiteSpace(coinId) || IsDuplicateIdInScene())
            {
                coinId = GenerateUniqueCoinId();
                UnityEditor.EditorUtility.SetDirty(this);
            }
        }

        private bool IsDuplicateIdInScene()
        {
            if (string.IsNullOrWhiteSpace(coinId))
                return false;

            var allCoins = FindObjectsByType<CoinPickup>(FindObjectsInactive.Include);
            foreach (var other in allCoins)
            {
                if (other != null && other != this && other.coinId == coinId)
                    return true;
            }

            return false;
        }

        private static string GenerateUniqueCoinId()
        {
            return $"coin_{Guid.NewGuid().ToString("N")[..8]}";
        }
#endif

        private void Start()
        {
            // Runs after every Awake, so LevelStateManager has already loaded the save
            if (LevelStateManager.Current != null && LevelStateManager.Current.IsCoinCollected(coinId))
            {
                isCollected = true;
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            startPosition = transform.position;
        }

        private void Update()
        {
            // Destroy happens at the end of the frame, so a just-collected coin can still reach Update once
            if (isCollected) return;

            // Bob up and down around the start position
            float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(startPosition.x, newY, startPosition.z);

            if (rotationSpeed != 0f)
            {
                transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime, Space.World);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isCollected) return;

            if (other.CompareTag("Player"))
            {
                // Set first so a second trigger this frame can't pay out twice
                isCollected = true;
                Services.Wallet?.AddCoins(coinValue);
                LevelStateManager.Current?.MarkCoinCollected(coinId);
                Destroy(gameObject);
            }
        }
    }
}