using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

/// <summary>
/// Shows the official sample's tracker Input System values and tracked transforms in the HMD.
/// Kept in the diagnostic sample only; it does not move or replace any tracker objects.
/// </summary>
public sealed class TrackerPoseStatusBoard : MonoBehaviour
{
    private sealed class TrackerRow
    {
        public string label;
        public string actionName;
        public InputAction action;
        public Transform trackedTransform;
    }

    private readonly List<TrackerRow> rows = new();
    private Text statusText;
    private TrackerAvatarCalibration calibration;
    private float nextRefreshTime;

    private void Start()
    {
        var hmdCamera = Camera.main;
        if (hmdCamera == null)
        {
            Debug.LogError("[TrackerPoseStatusBoard] Main Camera not found.");
            return;
        }

        var manager = GetComponent<InputActionManager>();
        calibration = GetComponentInChildren<TrackerAvatarCalibration>();
        AddRow(manager, "Waist", "WaistPosition", "Waist");
        AddRow(manager, "Left Foot", "LeftFootPosition", "LeftFoot");
        AddRow(manager, "Right Foot", "RightFootPosition", "RightFoot");
        AddRow(manager, "Left Shoulder", "LeftShoulderPosition", "LeftShoulder");
        AddRow(manager, "Right Shoulder", "RightShoulderPosition", "RightShoulder");
        AddRow(manager, "Chest", "ChestPosition", "Chest");

        var board = new GameObject("Tracker Pose Status Board", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image));
        board.transform.SetParent(hmdCamera.transform, false);
        board.transform.localPosition = new Vector3(-0.50f, 0.28f, 0.95f);
        board.transform.localRotation = Quaternion.identity;
        board.transform.localScale = Vector3.one * 0.001f;

        var canvas = board.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = hmdCamera;
        canvas.sortingOrder = 100;

        var rect = board.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1000f, 620f);

        var background = board.GetComponent<Image>();
        background.color = new Color(0.02f, 0.04f, 0.08f, 0.82f);
        background.raycastTarget = false;

        var textObject = new GameObject("Status Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(board.transform, false);
        var textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 14f);
        textRect.offsetMax = new Vector2(-18f, -14f);

        statusText = textObject.GetComponent<Text>();
        // Use Unity's built-in runtime font so this diagnostic remains readable in
        // standalone builds even when the project has no TMP Settings/font asset.
        statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        statusText.fontSize = 28;
        statusText.color = Color.white;
        statusText.alignment = TextAnchor.UpperLeft;
        statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
        statusText.verticalOverflow = VerticalWrapMode.Overflow;
        statusText.raycastTarget = false;

        RefreshText();
    }

    private void AddRow(InputActionManager manager, string label, string actionName, string transformName)
    {
        InputAction action = null;
        if (manager != null && manager.actionAssets != null)
        {
            foreach (var asset in manager.actionAssets)
            {
                if (asset == null)
                    continue;

                action = asset.FindAction(actionName, false);
                if (action != null)
                    break;
            }
        }

        rows.Add(new TrackerRow
        {
            label = label,
            actionName = actionName,
            action = action,
            trackedTransform = transform.Find(transformName)
        });
    }

    private void LateUpdate()
    {
        if (statusText == null || Time.unscaledTime < nextRefreshTime)
            return;

        nextRefreshTime = Time.unscaledTime + 0.1f;
        RefreshText();
    }

    private void RefreshText()
    {
        if (statusText == null)
            return;

        var lines = new List<string>
        {
            "HTC VIVE Tracker Input Probe",
            "InputActionManager: " + (GetComponent<InputActionManager>() != null ? "PRESENT" : "MISSING"),
            "Move one tracker; compare INPUT and OBJECT columns:",
            calibration != null ? calibration.Status : ""
        };

        foreach (var row in rows)
        {
            string actionState;
            if (row.action == null)
            {
                actionState = "ACTION NOT FOUND";
            }
            else if (!row.action.enabled)
            {
                actionState = "DISABLED";
            }
            else
            {
                var inputPosition = row.action.ReadValue<Vector3>();
                actionState = $"INPUT {Format(inputPosition)}  controls:{row.action.controls.Count}";
            }

            var objectPosition = row.trackedTransform != null
                ? Format(row.trackedTransform.position)
                : "OBJECT NOT FOUND";
            lines.Add($"{row.label,-14} {actionState}  OBJECT {objectPosition}");
        }

        statusText.text = string.Join("\n", lines);
    }

    private static string Format(Vector3 value)
    {
        return $"({value.x:F2}, {value.y:F2}, {value.z:F2})";
    }
}
