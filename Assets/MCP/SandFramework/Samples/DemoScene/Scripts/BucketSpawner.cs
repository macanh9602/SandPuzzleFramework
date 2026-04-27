using MCP.SandFramework.Runtime;
using UnityEngine;
using MCP.SandFramework.Runtime.Core;

namespace MCP.SandFramework.Samples
{
    public class BucketSpawner : MonoBehaviour
    {
        [Header("Setup")]
        public GameObject bucketPrefab;
        public SandSimulationController simulationController;
        public BucketShowcaseUIController showcaseUI;

        [Header("Spawn Transform")]
        public Vector3 spawnOffset = new Vector3(0, 5, 0);

        private GameObject spawnedBucket;

        public Bucket SpawnBucket()
        {
            Debug.Log($"<color=green>Ping</color>");
            if (bucketPrefab == null)
            {
                Debug.LogError("[BucketSpawner] Bucket Prefab is not assigned.");
                return null;
            }

            if (simulationController == null)
            {
                simulationController = Object.FindFirstObjectByType<SandSimulationController>();
                if (simulationController == null)
                {
                    Debug.LogError("[BucketSpawner] No SandSimulationController found in scene.");
                    return null;
                }
            }

            if (spawnedBucket != null)
            {
                RemoveBucket();
            }

            Vector3 spawnPos = simulationController.transform.position + spawnOffset;
            spawnedBucket = Instantiate(bucketPrefab, spawnPos, Quaternion.Euler(0, 0, 0));

            Bucket bucketComp = spawnedBucket.GetComponent<Bucket>();
            if (bucketComp != null)
            {
                bucketComp.BindSimulation(simulationController);
            }

            BucketMouseFollower follower = spawnedBucket.GetComponent<BucketMouseFollower>();
            if (follower == null)
            {
                follower = spawnedBucket.AddComponent<BucketMouseFollower>();
            }
            follower.followMouse = false; // default

            if (showcaseUI != null)
            {
                showcaseUI.BindToBucket(bucketComp, follower);
            }

            return bucketComp;
        }

        public void RemoveBucket()
        {
            if (spawnedBucket != null)
            {
                Destroy(spawnedBucket);
                spawnedBucket = null;
            }
        }

        public bool HasSpawnedBucket => spawnedBucket != null;
    }
}

