using UnityEngine;

namespace MCP.SandFramework.Samples
{
    public class BucketMouseFollower : MonoBehaviour
    {
        [Header("Settings")]
        public bool followMouse = false;
        public LayerMask displayLayerMask = -1;
        public float smoothSpeed = 10f;
        public float heightOffset = 0f;

        private Camera mainCamera;
        private Vector3 targetPosition;

        private void Start()
        {
            mainCamera = Camera.main;
            targetPosition = transform.position;
        }

        private void Update()
        {
            if (!followMouse) return;

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null) return;
            }

            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f, displayLayerMask))
            {
                targetPosition = hit.point + hit.normal * heightOffset;
            }

            // Smooth follow
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * smoothSpeed);
        }
    }
}
