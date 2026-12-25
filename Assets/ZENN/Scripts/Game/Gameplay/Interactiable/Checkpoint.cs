/*
 * Checkpoint: touching it makes it the respawn point.
 * - number: unique per level, starting at 1, higher = further. Don't renumber once players have saves.
 * - spawnPoint: where the ball reappears; its forward aims the camera. Defaults to this object.
 */
using UnityEngine;

namespace ZENN.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        [Min(1)]
        [SerializeField] private int number = 1;
        [SerializeField] private Transform spawnPoint;

        public int Number => number;
        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
                LevelStateManager.Current?.SetCheckpoint(number);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(SpawnPoint.position, 0.5f);
        }
    }
}