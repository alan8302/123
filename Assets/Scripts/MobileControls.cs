using UnityEngine;

/// Mobile touch helpers for iOS and Android.
[DefaultExecutionOrder(-100)]
public class MobileControls : MonoBehaviour
{
    public static bool HasTouchFocus { get; private set; }

    private void Update()
    {
        if (Input.touchCount == 0)
        {
            HasTouchFocus = false;
            return;
        }

        if (Input.touchCount > 1)
        {
            // Prevent accidental browser zoom and keep the game camera stable.
            foreach (Touch touch in Input.touches)
                if (touch.phase == TouchPhase.Began) HasTouchFocus = true;
        }
        else
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
                HasTouchFocus = true;
        }

        if (Application.isMobilePlatform)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            return;

        // Re-acquire focus after returning from an app switch.
        Physics.SyncTransforms();
    }

    private void OnGUI()
    {
        if (!Application.isMobilePlatform) return;

        float size = Mathf.Clamp(Screen.width * 0.12f, 56f, 104f);
        Rect quitRect = new Rect(Screen.width - size - 18f, Screen.height - size - 18f, size, size);

        if (GUI.Button(quitRect, "MENU"))
        {
            if (Unity.Netcode.NetworkManager.Singleton != null)
                Unity.Netcode.NetworkManager.Singleton.Shutdown();
            Application.Quit();
        }
    }
}
