using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.Animations.Rigging;
using UnityEngine.XR;
using System.Collections.Generic;

namespace EgoTunnelTrackerPrototype
{
    /// <summary>
    /// PC-only authoring aid: keyboard simulation for the five body poses and a simple
    /// timeline for the mirror apparition. Press F8 to toggle simulation at runtime.
    /// </summary>
    public sealed class EgoTunnelPcPrototypeDriver : MonoBehaviour
    {
        [Header("PC simulation")]
        public bool simulateOnStart = true;
        public float moveSpeed = 0.8f;
        public float turnSpeed = 100f;

        [Header("Mirror drama")]
        public Transform avatarRoot;
        public float mirrorApproachDistance = 1.1f;
        public float bodyHeight = 1.7f;

        private TrackerBodyCalibration rig;
        private TrackedPoseDriver[] poseDrivers;
        private bool[] originalDriverEnabled;
        private Vector3[] homePositions = new Vector3[5];
        private Quaternion[] homeRotations = new Quaternion[5];
        private Vector3 avatarHomePosition;
        private Quaternion avatarHomeRotation;
        private Vector3 avatarHomeLocalPosition;
        private Quaternion avatarHomeLocalRotation;
        private Vector3 avatarHomeScale;
        private Vector3 waistHomePosition;
        private Quaternion waistHomeRotation;
        private Vector3 avatarRootOffsetInWaistSpace;
        private Transform[] avatarIkTargets = new Transform[5];
        private MaterialPropertyBlock block;
        private Renderer[] avatarRenderers;
        private Color[] avatarColors;
        private Camera previewCamera;
        private Vector3 simulatedViewerPosition;
        private bool showHud = true;
        private bool inputModeSelected;
        private int stage;
        private float stageStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallInOpenScene()
        {
            var rig = Object.FindFirstObjectByType<TrackerBodyCalibration>();
            if (rig && !rig.GetComponent<EgoTunnelPcPrototypeDriver>())
                rig.gameObject.AddComponent<EgoTunnelPcPrototypeDriver>();
        }

        private void Start()
        {
            rig = GetComponent<TrackerBodyCalibration>();
            var driverList = new List<TrackedPoseDriver>();
            foreach (var slot in rig.body)
            {
                if (slot == null || !slot.inputPose) continue;
                var driver = slot.inputPose.GetComponent<TrackedPoseDriver>();
                if (driver && !driverList.Contains(driver)) driverList.Add(driver);
            }
            poseDrivers = driverList.ToArray();
            originalDriverEnabled = new bool[poseDrivers.Length];
            for (int i = 0; i < poseDrivers.Length; i++) originalDriverEnabled[i] = poseDrivers[i].enabled;

            for (int i = 0; i < rig.body.Length; i++)
            {
                var t = rig.body[i].inputPose;
                if (!t) continue;
                homePositions[i] = t.position;
                homeRotations[i] = t.rotation;
            }

            avatarRoot = avatarRoot ? avatarRoot : GameObject.Find("Biped Humanoid Avatar")?.transform;
            if (avatarRoot)
            {
                avatarHomePosition = avatarRoot.position;
                avatarHomeRotation = avatarRoot.rotation;
                avatarHomeLocalPosition = avatarRoot.localPosition;
                avatarHomeLocalRotation = avatarRoot.localRotation;
                avatarHomeScale = avatarRoot.localScale;
                var waistPose = rig.body[0].inputPose;
                waistHomePosition = waistPose ? waistPose.position : avatarHomePosition;
                waistHomeRotation = waistPose ? waistPose.rotation : avatarHomeRotation;
                avatarRootOffsetInWaistSpace = Quaternion.Inverse(waistHomeRotation) * (avatarHomePosition - waistHomePosition);
                avatarRenderers = avatarRoot.GetComponentsInChildren<Renderer>(true);
                avatarColors = new Color[avatarRenderers.Length];
                for (int i = 0; i < avatarRenderers.Length; i++) avatarColors[i] = avatarRenderers[i].sharedMaterial ? avatarRenderers[i].sharedMaterial.color : Color.white;
                SetupAvatarIkTargets();
            }
            block = new MaterialPropertyBlock();
            previewCamera = Camera.main;
            if (rig.headPose)
            {
                var waistPose = rig.body[0].inputPose;
                simulatedViewerPosition = waistPose
                    ? new Vector3(waistPose.position.x, bodyHeight, waistPose.position.z)
                    : new Vector3(0f, bodyHeight, -2f);
            }
            // Prefer live OpenXR tracking whenever an XR runtime is active.
            // The PC simulation disables each TrackedPoseDriver, so leaving it on
            // at startup prevents tracker actions from moving the body rig.
            if (XRSettings.isDeviceActive)
            {
                simulateOnStart = false;
                inputModeSelected = true;
            }
            SetSimulation(simulateOnStart);
        }

        private void Update()
        {
            if (!rig) return;
            // XR initialization can finish after this component's Start method.
            // Switch from the PC simulator once the headset runtime becomes active.
            if (!inputModeSelected && XRSettings.isDeviceActive)
            {
                inputModeSelected = true;
                SetSimulation(false);
            }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f8Key.wasPressedThisFrame) SetSimulation(!simulateOnStart);
            if (kb.f1Key.wasPressedThisFrame) showHud = !showHud;
            if (kb.digit1Key.wasPressedThisFrame) SetStage(0);
            if (kb.digit2Key.wasPressedThisFrame) SetStage(1);
            if (kb.digit3Key.wasPressedThisFrame) SetStage(2);
            if (kb.digit4Key.wasPressedThisFrame) SetStage(3);
            if (kb.digit5Key.wasPressedThisFrame) SetStage(4);
            if (kb.digit6Key.wasPressedThisFrame) SetStage(5);
            if (kb.digit0Key.wasPressedThisFrame) SetStage(-1);
            if (kb.spaceKey.wasPressedThisFrame) SetStage((stage + 1) % 6);
            if (kb.rKey.wasPressedThisFrame) ResetPrototype();

            if (simulateOnStart) UpdateSimulatedTrackers(kb);
            UpdateDrama();
            UpdateAvatarIkTargets();
            // Keep the tracked XR camera under HMD control when an XR device is active.
            if (simulateOnStart && !XRSettings.isDeviceActive) FrameDesktopPreview();
        }

        private void SetupAvatarIkTargets()
        {
            if (!avatarRoot || rig.body == null || rig.body.Length < 5) return;

            for (int i = 1; i < rig.body.Length; i++)
            {
                var slot = rig.body[i];
                if (slot == null || !slot.inputPose) continue;
                var targetObject = new GameObject($"Avatar IK Target - {slot.label}");
                targetObject.transform.SetParent(rig.transform, true);
                targetObject.transform.SetPositionAndRotation(slot.inputPose.position, slot.inputPose.rotation);
                avatarIkTargets[i] = targetObject.transform;
            }

            bool changed = false;
            var constraints = avatarRoot.GetComponentsInChildren<TwoBoneIKConstraint>(true);
            foreach (var constraint in constraints)
            {
                for (int i = 1; i < rig.body.Length; i++)
                {
                    if (!avatarIkTargets[i] || constraint.data.target != rig.body[i].inputPose) continue;
                    var data = constraint.data;
                    data.target = avatarIkTargets[i];
                    constraint.data = data;
                    changed = true;
                }
            }

            if (changed)
            {
                var builder = avatarRoot.GetComponent<RigBuilder>();
                if (builder && !builder.Build()) Debug.LogWarning("Avatar IK target remapping could not rebuild the RigBuilder graph.", this);
            }
        }

        private void UpdateAvatarIkTargets()
        {
            if (!avatarRoot || rig.body == null || rig.body.Length < 5 || !rig.body[0].inputPose) return;
            var waistPose = rig.body[0].inputPose;
            bool inMirrorDrama = stage > 0;
            var bodyBasis = avatarRoot.rotation * Quaternion.Inverse(avatarHomeRotation) * waistPose.rotation;
            float returnBlend = stage == 4 ? Mathf.SmoothStep(0f, 1f, (Time.time - stageStarted) / 2f) : stage >= 5 ? 1f : 0f;
            for (int i = 1; i < rig.body.Length; i++)
            {
                int mirroredSourceIndex = i == 1 ? 2 : i == 2 ? 1 : i == 3 ? 4 : i == 4 ? 3 : i;
                var source = rig.body[i]?.inputPose;
                var target = avatarIkTargets[i];
                if (!source || !target) continue;

                if (!inMirrorDrama)
                {
                    target.SetPositionAndRotation(source.position, source.rotation);
                    continue;
                }

                var mirroredSource = rig.body[mirroredSourceIndex]?.inputPose;
                if (!mirroredSource) mirroredSource = source;
                Vector3 normalLocalPosition = Quaternion.Inverse(waistPose.rotation) * (source.position - waistPose.position) - avatarRootOffsetInWaistSpace;
                Vector3 mirroredLocalPosition = Quaternion.Inverse(waistPose.rotation) * (mirroredSource.position - waistPose.position) - avatarRootOffsetInWaistSpace;
                mirroredLocalPosition.x = -mirroredLocalPosition.x;
                Vector3 avatarLocalPosition = Vector3.Lerp(mirroredLocalPosition, normalLocalPosition, returnBlend);
                Quaternion normalLocalRotation = Quaternion.Inverse(waistPose.rotation) * source.rotation;
                Quaternion mirroredLocalRotation = Quaternion.Inverse(waistPose.rotation) * mirroredSource.rotation;
                Quaternion avatarLocalRotation = Quaternion.Slerp(mirroredLocalRotation, normalLocalRotation, returnBlend);
                target.SetPositionAndRotation(
                    avatarRoot.position + bodyBasis * avatarLocalPosition,
                    bodyBasis * avatarLocalRotation);
            }
        }

        private void SetSimulation(bool enabled)
        {
            simulateOnStart = enabled;
            rig.pcSimulationMode = enabled;
            for (int i = 0; i < poseDrivers.Length; i++) poseDrivers[i].enabled = enabled ? false : originalDriverEnabled[i];
            if (enabled) ResetPoseTargets();
        }

        private void UpdateSimulatedTrackers(Keyboard kb)
        {
            MoveSlot(0, kb.aKey, kb.dKey, kb.sKey, kb.wKey, moveSpeed);
            MoveSlot(1, kb.jKey, kb.lKey, kb.uKey, kb.oKey, moveSpeed);
            MoveSlot(2, kb.leftArrowKey, kb.rightArrowKey, kb.downArrowKey, kb.upArrowKey, moveSpeed);
            MoveSlot(3, kb.zKey, kb.cKey, kb.xKey, kb.vKey, moveSpeed);
            MoveSlot(4, kb.nKey, kb.commaKey, kb.bKey, kb.mKey, moveSpeed);
            if (kb.leftShiftKey.isPressed && Mouse.current != null)
            {
                var rightHand = rig.body[2].inputPose;
                if (rightHand) rightHand.Rotate(Vector3.up, Mouse.current.delta.x.ReadValue() * turnSpeed * Time.deltaTime, Space.World);
            }
            for (int i = 0; i < rig.body.Length; i++) rig.body[i].tracked = rig.body[i].inputPose;
        }

        private void MoveSlot(int index, KeyControl left, KeyControl right, KeyControl back, KeyControl forward, float speed)
        {
            if (index >= rig.body.Length || !rig.body[index].inputPose) return;
            Vector3 move = Vector3.zero;
            if (left.isPressed) move -= Vector3.right;
            if (right.isPressed) move += Vector3.right;
            if (back.isPressed) move -= Vector3.forward;
            if (forward.isPressed) move += Vector3.forward;
            if (index == 0 && Keyboard.current.leftCtrlKey.isPressed) move.y -= 1;
            if (index == 0 && Keyboard.current.leftAltKey.isPressed) move.y += 1;
            rig.body[index].inputPose.position += move.normalized * speed * Time.deltaTime;
        }

        private void SetStage(int value) { stage = value; stageStarted = Time.time; }

        private void UpdateDrama()
        {
            if (!avatarRoot || stage < 0) return;
            // The waiting state is the live body overlay. Keep the avatar rooted under
            // the waist pose so its world position and orientation continue to track it.
            if (stage == 0)
            {
                avatarRoot.localPosition = avatarHomeLocalPosition;
                avatarRoot.localRotation = avatarHomeLocalRotation;
                avatarRoot.localScale = avatarHomeScale;
                RestoreAvatarColor();
                return;
            }
            float duration = Mathf.Max(0.01f, Time.time - stageStarted);
            Vector3 mirrorPos = rig.mirrorAnchor ? rig.mirrorAnchor.position : Vector3.zero;
            Vector3 mirrorForward = rig.mirrorAnchor ? rig.mirrorAnchor.forward : Vector3.forward;
            bool useSimulatedViewer = simulateOnStart && !XRSettings.isDeviceActive;
            Vector3 viewer = rig.headPose
                ? (useSimulatedViewer ? simulatedViewerPosition : rig.headPose.position)
                : new Vector3(0, bodyHeight, -2f);
            Vector3 start = mirrorPos + mirrorForward * 0.25f;
            Vector3 close = viewer + mirrorForward * 0.45f;
            Vector3 homeForward = avatarHomeRotation * Vector3.forward;
            Quaternion facingViewer = Quaternion.FromToRotation(homeForward, -mirrorForward) * avatarHomeRotation;
            Quaternion facingMirror = Quaternion.FromToRotation(homeForward, mirrorForward) * avatarHomeRotation;
            switch (stage)
            {
                case 1: avatarRoot.position = start; RestoreAvatarColor(); break;
                case 2: avatarRoot.position = Vector3.Lerp(start, close, Mathf.SmoothStep(0, 1, duration / 4f)); RestoreAvatarColor(); break;
                case 3: avatarRoot.position = close; SetAvatarColor(Color.black); break;
                case 4: avatarRoot.position = Vector3.Lerp(close, start, Mathf.SmoothStep(0, 1, duration / 4f)); RestoreAvatarColor(); break;
                case 5:
                    avatarRoot.position = Vector3.Lerp(start, mirrorPos + mirrorForward * 2.5f, Mathf.SmoothStep(0, 1, duration / 5f));
                    avatarRoot.localScale = avatarHomeScale * Mathf.Clamp01(1f - duration / 5f);
                    break;
            }
            if (stage < 4) avatarRoot.rotation = facingViewer;
            else if (stage == 4) avatarRoot.rotation = Quaternion.Slerp(facingViewer, facingMirror, Mathf.SmoothStep(0, 1, duration / 2f));
            else avatarRoot.rotation = facingMirror;
        }

        private void SetAvatarColor(Color color)
        {
            for (int i = 0; i < avatarRenderers.Length; i++) { avatarRenderers[i].GetPropertyBlock(block); block.SetColor("_BaseColor", color); block.SetColor("_Color", color); avatarRenderers[i].SetPropertyBlock(block); }
        }
        private void RestoreAvatarColor() { for (int i = 0; i < avatarRenderers.Length; i++) SetAvatarColor(avatarColors[i]); }
        private void ResetPoseTargets() { for (int i = 0; i < rig.body.Length; i++) if (rig.body[i].inputPose) rig.body[i].inputPose.SetPositionAndRotation(homePositions[i], homeRotations[i]); }
        private void ResetPrototype() { ResetPoseTargets(); if (avatarRoot) { avatarRoot.SetPositionAndRotation(avatarHomePosition, avatarHomeRotation); avatarRoot.localScale = avatarHomeScale; RestoreAvatarColor(); } SetStage(-1); }

        private void FrameDesktopPreview()
        {
            if (!previewCamera || !avatarRoot) return;
            Vector3 focus = avatarRoot.position + Vector3.up * 0.85f;
            previewCamera.transform.position = focus + new Vector3(0f, 0.2f, -3.2f);
            previewCamera.transform.rotation = Quaternion.LookRotation(focus - previewCamera.transform.position, Vector3.up);
        }

        private void OnGUI()
        {
            if (!showHud) { GUI.Label(new Rect(12, 10, 220, 24), "EgoTunnel PC | F1: HUD"); return; }
            GUILayout.BeginArea(new Rect(12, 12, 300, 250), GUI.skin.box);
            GUILayout.Label("EgoTunnel PC | F1: HUD | F8: Sim/Real");
            GUILayout.Label(simulateOnStart ? "入力: PCシミュレーション" : "入力: OpenXR実機");
            GUILayout.Label("1:待機  2:同期  3:接近  4:合体  5:分離  6:消失");
            GUILayout.Label("Space: 次の演出  0: 演出停止  R: リセット");
            GUILayout.Label("腰 A/D W/S | 左手首 J/L U/O | 右手首 矢印");
            GUILayout.Label("左足 Z/C X/V | 右足 N/, B/M | 腰上下 Ctrl/Alt");
            for (int i = 0; i < rig.body.Length; i++)
            {
                var slot = rig.body[i];
                string status = simulateOnStart ? (slot.tracked ? "SIM" : "SIM待機") : (slot.tracked ? "追跡中" : "未追跡");
                GUILayout.Label($"{slot.label}: {status} {(slot.inputPose ? slot.inputPose.position.ToString("F2") : "未割当")}");
            }
            GUILayout.EndArea();
        }
    }
}
