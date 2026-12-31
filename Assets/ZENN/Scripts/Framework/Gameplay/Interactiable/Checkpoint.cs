/*
 * Checkpoint: touching it makes it the respawn point.
 * - number: unique per level, starting at 1, higher = further. Don't renumber once players have saves.
 * - spawnPoint: where the ball reappears; its forward aims the camera. Defaults to this object.
 * - label: optional 3D TextMeshPro that shows the number and faces the camera.
 * - The highest number in a level is its finish line (see LevelStateManager).
 */
using TMPro;
using UnityEngine;

namespace ZENN.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {

        //---------------------------Public API-------------------------------
        public int Number => number;
        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

        //---------------------------Inspector Configuration-------------------------------
        [Min(1)]
        [SerializeField] private int number = 1;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private TMP_Text label;

        //---------------------------Runtime State-------------------------------
        private Transform cameraTransform;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Start()
        {
            if (Camera.main != null) cameraTransform = Camera.main.transform;
            if (label != null) label.text = number.ToString();
        }

        private void LateUpdate()
        {
            // Match the camera's rotation so the number always reads flat and unmirrored
            if (label != null && cameraTransform != null)
                label.transform.rotation = cameraTransform.rotation;
        }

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