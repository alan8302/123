using UnityEngine;

/// Runtime mobile touch and lifecycle controls for iOS/Android.
public class MobileControls : MonoBehaviour
{
    private float twoFingerScale;

    private void Update()
    {
        if (Application.isMobilePlatform)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (Input.touchCount == 2)
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);
            float distance = Vector2.Distance(a.position, b.position);
            if (twoFingerScale > 0f)
            {
                Camera camera = Camera.main;
                if (camera != null && camera.orthographic)
                    camera.orthographicSize = Mathf.Clamp(camera.orthographicSize * (twoFingerScale / distance), 5f, 12f);
            }
            twoFingerScale = distance;
        }
        else
        {
            twoFingerScale = 0f;
        }

        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase != TouchPhase.Began) return;
            Ray ray = Camera.main.ScreenPointToRay(touch.position);
            if (!Physics.Raycast(ray, out RaycastHit hit)) return;

            // Blue-green pads are selected by name for runtime-primitive boards.
            if (hit.collider.gameObject.name == "Build pad")
                Debug.Log("Tower build pad tapped at " + hit.point);
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused) Physics.SyncTransforms();
    }
}
