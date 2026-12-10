using UnityEngine;
using UnityEngine.InputSystem;

namespace EgoTunnelTrackerPrototype
{
    /// <summary>Play-mode fallback demo: keyboard driven body targets and a visible mirror calibration plane.</summary>
    public sealed class TrackerCalibrationPlayDemo : MonoBehaviour
    {
        public TrackerBodyCalibration rig;
        public float moveSpeed = 1.2f;
        public float turnSpeed = 90f;
        public bool createTargetsOnStart = true;

        private void Start()
        {
            if (!rig) rig = GetComponent<TrackerBodyCalibration>();
            if (!rig && createTargetsOnStart) rig = gameObject.AddComponent<TrackerBodyCalibration>();
            if (!createTargetsOnStart || !rig) return;

            if (!rig.headPose) rig.headPose = CreateTarget("HMD Head", new Vector3(0, 1.68f, 0), Color.cyan);
            if (!rig.headVisual) rig.headVisual = CreateVisual("Head Visual", new Vector3(0, 1.68f, 0), .22f, Color.cyan);
            for (int i = 0; i < rig.body.Length; i++)
            {
                var slot = rig.body[i];
                if (slot.inputPose) continue;
                Vector3 p = i switch
                {
                    0 => new Vector3(0, 1.0f, 0),
                    1 => new Vector3(-.35f, 1.25f, 0),
                    2 => new Vector3(.35f, 1.25f, 0),
                    3 => new Vector3(-.12f, .08f, 0),
                    _ => new Vector3(.12f, .08f, 0)
                };
                slot.inputPose = CreateTarget(slot.label + " Input", p, Color.green);
                slot.visual = CreateVisual(slot.label + " Visual", p, .14f, new Color(.25f, .8f, 1f));
            }

            if (!rig.controllerPose) rig.controllerPose = CreateTarget("Mirror Controller (Demo)", new Vector3(0, 1.2f, 1.0f), Color.yellow);
            if (!rig.mirrorAnchor)
            {
                var anchor = new GameObject("Mirror Anchor"); anchor.transform.SetPositionAndRotation(new Vector3(0, 1.2f, 1.0f), Quaternion.identity);
                rig.mirrorAnchor = anchor.transform;
            }
            CreateMirror(rig.mirrorAnchor, rig.mirrorSize);
            if (!FindObjectOfType<Camera>()) CreateCamera();
            if (!FindObjectOfType<Light>()) CreateLight();
        }

        private void Update()
        {
            if (!rig) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            Transform waist = rig.body.Length > 0 ? rig.body[0].inputPose : null;
            Transform left = rig.body.Length > 1 ? rig.body[1].inputPose : null;
            Transform right = rig.body.Length > 2 ? rig.body[2].inputPose : null;
            Transform lf = rig.body.Length > 3 ? rig.body[3].inputPose : null;
            Transform rf = rig.body.Length > 4 ? rig.body[4].inputPose : null;
            float dt = Time.deltaTime;
            Move(waist, Axis(kb.aKey.isPressed || kb.leftArrowKey.isPressed, kb.dKey.isPressed || kb.rightArrowKey.isPressed), Axis(kb.sKey.isPressed || kb.downArrowKey.isPressed, kb.wKey.isPressed || kb.upArrowKey.isPressed), dt);
            Move(left, Axis(kb.jKey.isPressed, kb.lKey.isPressed), Axis(kb.uKey.isPressed, kb.oKey.isPressed), dt);
            Move(right, Axis(kb.leftArrowKey.isPressed, kb.rightArrowKey.isPressed), Axis(kb.downArrowKey.isPressed, kb.upArrowKey.isPressed), dt);
            Move(lf, Axis(kb.aKey.isPressed, kb.dKey.isPressed), Axis(kb.sKey.isPressed, kb.wKey.isPressed), dt);
            Move(rf, Axis(kb.fKey.isPressed, kb.hKey.isPressed), Axis(kb.gKey.isPressed, kb.tKey.isPressed), dt);
            if (rig.headPose && kb.leftShiftKey.isPressed)
                rig.headPose.Rotate(Vector3.up, (Mouse.current != null ? Mouse.current.delta.x.ReadValue() : 0f) * turnSpeed * dt, Space.World);
            if (rig.controllerPose && kb.cKey.isPressed)
                Move(rig.controllerPose, Axis(kb.aKey.isPressed, kb.dKey.isPressed), Axis(kb.sKey.isPressed, kb.wKey.isPressed), dt);
            if (kb.mKey.wasPressedThisFrame) rig.CalibrateMirror();
        }

        private float Axis(bool negative, bool positive) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private void Move(Transform t, Vector2 axes, float dt)
        {
            if (!t) return;
            t.position += new Vector3(axes.x, 0, axes.y) * (moveSpeed * dt);
        }

        private void Move(Transform t, float x, float z, float dt) => Move(t, new Vector2(x, z), dt);

        private Transform CreateTarget(string n, Vector3 p, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = n; go.transform.position = p; go.transform.localScale = Vector3.one * .09f;
            go.GetComponent<Renderer>().material.color = c; return go.transform;
        }

        private Transform CreateVisual(string n, Vector3 p, float size, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule); go.name = n; go.transform.position = p; go.transform.localScale = new Vector3(size, size * 1.5f, size);
            go.GetComponent<Renderer>().material.color = c; return go.transform;
        }

        private void CreateMirror(Transform anchor, Vector2 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Mirror Calibration Plane"; go.transform.SetParent(anchor, false);
            go.transform.localPosition = Vector3.zero; go.transform.localScale = new Vector3(size.x, size.y, .035f);
            go.GetComponent<Renderer>().material.color = new Color(.15f, .45f, .65f, .8f);
            if (!go.GetComponent<EgoTunnelMirrorRenderer>()) go.AddComponent<EgoTunnelMirrorRenderer>();
        }

        private void CreateCamera()
        {
            var go = new GameObject("Demo Camera"); go.tag = "MainCamera"; go.transform.position = new Vector3(0, 1.45f, -4f); go.transform.rotation = Quaternion.identity;
            go.AddComponent<Camera>();
        }

        private void CreateLight()
        {
            var go = new GameObject("Demo Light"); go.transform.rotation = Quaternion.Euler(50, -30, 0); go.AddComponent<Light>().type = LightType.Directional;
        }
    }
}
