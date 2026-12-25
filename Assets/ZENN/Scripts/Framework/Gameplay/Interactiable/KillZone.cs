/*
 * KillZone: a trigger that sends the player back to the active checkpoint. Make it thick so a fast fall can't skip it.
 */
using UnityEngine;

namespace ZENN.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
                LevelStateManager.Current?.RespawnPlayer();
        }
        private void OnDrawGizmos()
        {
            if (!TryGetComponent(out BoxCollider box)) return;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}