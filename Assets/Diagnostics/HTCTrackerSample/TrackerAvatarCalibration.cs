using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;

// The Input System updates the pose drivers before Update. Publish targets before
// RigBuilder synchronizes the rig and the Animator evaluates the IK constraints.
[DefaultExecutionOrder(-100)]
public sealed class TrackerAvatarCalibration : MonoBehaviour
{
    [System.Serializable]
    private sealed class Limb
    {
        public TrackedPoseDriver tracker;
        public Transform tip;
        public Transform target;

        private Vector3 restPosition;
        private Vector3 mountOffset;

        public void Initialize(Transform avatar)
        {
            restPosition = avatar.InverseTransformPoint(tip.position);
            target.position = tip.position;
        }

        public void Calibrate(Transform avatar)
        {
            mountOffset = tracker.transform.InverseTransformPoint(avatar.TransformPoint(restPosition));
        }

        public void Follow()
        {
            if (HasPose(tracker))
                target.position = tracker.transform.TransformPoint(mountOffset);
        }
    }

    [SerializeField] private TrackedPoseDriver waist;
    [SerializeField] private Transform hips;
    [SerializeField] private Limb leftHand, rightHand, leftFoot, rightFoot;

    private Vector3 restHips;
    private Vector3 restFootAxis;
    private Quaternion waistToAvatar;
    private Vector3 waistToRoot;
    private bool calibrated;
    public string Status { get; private set; } = "Stand in the avatar pose and press C";

    private void Awake()
    {
        restHips = transform.InverseTransformPoint(hips.position);
        restFootAxis = transform.InverseTransformDirection(rightFoot.tip.position - leftFoot.tip.position);
        leftHand.Initialize(transform);
        rightHand.Initialize(transform);
        leftFoot.Initialize(transform);
        rightFoot.Initialize(transform);
        var animator = GetComponent<Animator>();
        if (animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
        {
            Status = "Missing Humanoid Avatar - restore Biped_Humanoid.fbx";
            Debug.LogError(Status, this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
            Calibrate();

        if (!calibrated)
            return;

        if (HasPose(waist))
            transform.SetPositionAndRotation(waist.transform.TransformPoint(waistToRoot),
                waist.transform.rotation * waistToAvatar);

        leftHand.Follow();
        rightHand.Follow();
        leftFoot.Follow();
        rightFoot.Follow();
    }

    private void Calibrate()
    {
        if (!HasPose(waist) || !HasPose(leftHand.tracker) || !HasPose(rightHand.tracker)
            || !HasPose(leftFoot.tracker) || !HasPose(rightFoot.tracker))
        {
            Status = "Calibration needs all five tracked poses - then press C";
            return;
        }

        var origin = transform.parent;
        var footAxis = Vector3.ProjectOnPlane(rightFoot.tracker.transform.position
            - leftFoot.tracker.transform.position, origin.up);
        if (footAxis.sqrMagnitude < 0.0025f)
        {
            Status = "Stand with feet apart and press C";
            return;
        }

        float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(origin.TransformDirection(restFootAxis),
            origin.up), footAxis, origin.up);
        transform.rotation = Quaternion.AngleAxis(yaw, origin.up) * origin.rotation;
        transform.position += waist.transform.position - transform.TransformPoint(restHips);
        waistToRoot = waist.transform.InverseTransformPoint(transform.position);
        waistToAvatar = Quaternion.Inverse(waist.transform.rotation) * transform.rotation;

        leftHand.Calibrate(transform);
        rightHand.Calibrate(transform);
        leftFoot.Calibrate(transform);
        rightFoot.Calibrate(transform);
        calibrated = true;
        Status = "Calibrated - press C in the same pose to recalibrate";
    }

    private static bool HasPose(TrackedPoseDriver driver)
    {
        var action = driver.positionInput.action;
        if (!driver.isActiveAndEnabled || action == null || !action.enabled || action.controls.Count == 0)
            return false;

        var device = (action.activeControl ?? action.controls[0]).device;
        var tracked = device.TryGetChildControl<ButtonControl>("isTracked");
        var state = device.TryGetChildControl<IntegerControl>("trackingState");
        const int positionAndRotation = 3;
        return tracked != null && tracked.isPressed
            && (state == null || (state.ReadValue() & positionAndRotation) == positionAndRotation);
    }
}
