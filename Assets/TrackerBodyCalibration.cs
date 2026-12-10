using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.Controls;

namespace EgoTunnelTrackerPrototype
{
    /// <summary>
    /// Five tracker body pose visualizer plus controller-driven mirror anchor.
    /// Bind pose transforms from SteamVR/OpenXR in the Inspector; the rig intentionally has no vendor SDK dependency.
    /// </summary>
    public sealed class TrackerBodyCalibration : MonoBehaviour
    {
        [System.Serializable] public class PoseSlot
        {
            public string label;
            public Transform inputPose;
            public Transform visual;
            [HideInInspector] public bool tracked;
        }

        [Header("Assign provider poses: waist, left/right hand, left/right foot")]
        public PoseSlot[] body = new PoseSlot[5]
        {
            new PoseSlot { label = "Waist" },
            new PoseSlot { label = "Left Hand" },
            new PoseSlot { label = "Right Hand" },
            new PoseSlot { label = "Left Foot" },
            new PoseSlot { label = "Right Foot" }
        };

        [Tooltip("Scene-space fallback marker positions used to show unassigned tracker slots in the Scene view.")]
        public Vector3[] unassignedMarkerPositions =
        {
            new Vector3(0, 1, 0), new Vector3(-.35f, 1.35f, 0), new Vector3(.35f, 1.35f, 0),
            new Vector3(-.12f, .08f, 0), new Vector3(.12f, .08f, 0)
        };
        public float markerSize = .08f;

        [Header("Head pose (usually XR camera)")]
        public Transform headPose;
        public Transform headVisual;
        [Min(0f)] public float smoothing = 20f;

        [Header("Controller mirror calibration")]
        public Transform controllerPose;
        public Transform mirrorAnchor;
        public Vector2 mirrorSize = new Vector2(1.2f, 2f);
        public KeyCode calibrateKey = KeyCode.M;
        public bool followControllerUntilCalibrated = true;
        [HideInInspector] public bool pcSimulationMode;

        private bool calibrated;

        private void LateUpdate()
        {
            Follow(headPose, headVisual);
            if (body != null) foreach (var slot in body)
            {
                if (slot == null) continue;
                slot.tracked = pcSimulationMode
                    ? slot.inputPose != null && slot.inputPose.gameObject.activeInHierarchy
                    : IsPoseTracked(slot.inputPose);
                Follow(slot.inputPose, slot.visual);
            }

            if (controllerPose && mirrorAnchor && (!calibrated && followControllerUntilCalibrated))
                mirrorAnchor.SetPositionAndRotation(controllerPose.position, controllerPose.rotation);
            if (Keyboard.current != null && Keyboard.current[Key.M].wasPressedThisFrame) CalibrateMirror();
        }

        private static bool IsPoseTracked(Transform pose)
        {
            if (!pose || !pose.gameObject.activeInHierarchy) return false;
            var driver = pose.GetComponent<TrackedPoseDriver>();
            var action = driver ? driver.positionInput.action : null;
            if (action == null || !action.enabled || action.controls.Count == 0) return false;
            var device = action.controls[0].device;
            try
            {
                var tracked = device.GetChildControl<ButtonControl>("isTracked");
                return tracked.isPressed;
            }
            catch { return false; }
        }

        private void Follow(Transform source, Transform target)
        {
            if (!source || !target) return;
            float t = smoothing <= 0 ? 1f : 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            target.position = Vector3.Lerp(target.position, source.position, t);
            target.rotation = Quaternion.Slerp(target.rotation, source.rotation, t);
        }

        [ContextMenu("Capture Mirror Pose From Controller")]
        public void CalibrateMirror()
        {
            if (!controllerPose || !mirrorAnchor) { Debug.LogWarning("Assign controllerPose and mirrorAnchor first.", this); return; }
            mirrorAnchor.SetPositionAndRotation(controllerPose.position, controllerPose.rotation);
            calibrated = true;
        }

        private void OnDrawGizmos()
        {
            if (body != null) for (int i = 0; i < body.Length; i++)
            {
                var slot = body[i];
                if (slot == null) continue;
                if (slot.inputPose && slot.inputPose.gameObject.activeInHierarchy)
                {
                    Gizmos.color = Application.isPlaying && !slot.tracked ? Color.red : Color.green;
                    Gizmos.DrawSphere(slot.inputPose.position, markerSize * .55f);
                    Gizmos.DrawLine(slot.inputPose.position, slot.inputPose.position + slot.inputPose.forward * .2f);
                }
                else
                {
                    Vector3 pos = i < unassignedMarkerPositions.Length ? unassignedMarkerPositions[i] : transform.position + Vector3.up * (i * .15f);
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(pos, markerSize);
                    Gizmos.DrawLine(pos - Vector3.right * markerSize, pos + Vector3.right * markerSize);
                    Gizmos.DrawLine(pos - Vector3.up * markerSize, pos + Vector3.up * markerSize);
                    #if UNITY_EDITOR
                    UnityEditor.Handles.color = Color.red;
                    UnityEditor.Handles.Label(pos + Vector3.up * (markerSize * 1.4f), (string.IsNullOrEmpty(slot.label) ? $"Tracker {i + 1}" : slot.label) + " : 未接続");
                    #endif
                }
            }
            if (headPose) { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(headPose.position, .08f); }
            if (mirrorAnchor)
            {
                Gizmos.color = Color.yellow; var old = Gizmos.matrix; Gizmos.matrix = mirrorAnchor.localToWorldMatrix;
                Gizmos.DrawWireCube(Vector3.zero, new Vector3(mirrorSize.x, mirrorSize.y, .02f));
                Gizmos.DrawRay(Vector3.zero, Vector3.forward * .25f); Gizmos.matrix = old;
            }
        }
    }
}
