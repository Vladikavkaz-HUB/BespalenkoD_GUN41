using UnityEngine;

namespace Tactics
{
    [RequireComponent(typeof(Camera))]
    public sealed class BoardCameraFit : MonoBehaviour
    {
        private Camera boardCamera;
        private float lastAspect = -1;

        private void Awake() => boardCamera = GetComponent<Camera>();

        private void LateUpdate()
        {
            float aspect = (float)boardCamera.pixelWidth / Mathf.Max(1f, boardCamera.pixelHeight);
            if (Mathf.Approximately(aspect, lastAspect))
                return;
            lastAspect = aspect;
            boardCamera.orthographicSize = Mathf.Max(4.55f, 4.57f / Mathf.Max(0.1f, aspect));
        }
    }
}
