using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;

/// <summary>
/// Forces the diagnostic XR scene to mirror the left eye into the host PC window.
/// This is deliberately scoped to the HTC tracker diagnostic scene.
/// </summary>
public sealed class TrackerDesktopMirrorMode : MonoBehaviour
{
    private void Start()
    {
        Application.runInBackground = true;
        Screen.fullScreenMode = FullScreenMode.Windowed;
        Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        XRSettings.gameViewRenderMode = GameViewRenderMode.LeftEye;

        var displays = new List<XRDisplaySubsystem>();
        SubsystemManager.GetSubsystems(displays);
        foreach (var display in displays)
        {
            if (!display.running)
                continue;

            display.SetPreferredMirrorBlitMode(XRMirrorViewBlitMode.LeftEye);
            Debug.Log($"[TrackerDesktopMirrorMode] Running XR display mirror blit mode: {display.GetPreferredMirrorBlitMode()}");
        }

        CreateDesktopCamera();
        Debug.Log($"[TrackerDesktopMirrorMode] Desktop windowed; XR game view mode: {XRSettings.gameViewRenderMode}");
    }

    private static void CreateDesktopCamera()
    {
        var headsetCamera = Camera.main;
        if (headsetCamera == null)
        {
            Debug.LogError("[TrackerDesktopMirrorMode] Main Camera was not found; desktop view was not created.");
            return;
        }

        var cameraObject = new GameObject("Desktop Tracker View Camera");
        cameraObject.transform.SetParent(headsetCamera.transform, false);

        var desktopCamera = cameraObject.AddComponent<Camera>();
        desktopCamera.CopyFrom(headsetCamera);
        desktopCamera.stereoTargetEye = StereoTargetEyeMask.None;
        desktopCamera.targetDisplay = 0;
        desktopCamera.targetTexture = null;
        desktopCamera.depth = headsetCamera.depth + 1;
        desktopCamera.enabled = true;

        Debug.Log("[TrackerDesktopMirrorMode] Created a mono desktop camera that follows the HMD camera.");
    }
}
