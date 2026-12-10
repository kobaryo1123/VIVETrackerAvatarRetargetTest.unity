# EgoTunnelTrackerPrototype

Unity prototype for a video-passthrough MR experience using a VIVE Pro 2 and five HTC VIVE Tracker 3.0 devices. The current development slice verifies OpenXR tracker poses and applies them to a Humanoid avatar with Animation Rigging IK.

## Unity version and packages

- Unity 6000.6.7f1
- HTC VIVE OpenXR Plugin 2.5.1
- Unity OpenXR Plugin 1.18.0
- Unity Animation Rigging 6.6.0

Open the project folder in Unity Hub. To inspect the current tracker-to-avatar test, open `Assets/Diagnostics/HTCTrackerSample/VIVETrackerAvatarRetargetTest.unity`.

## Current hardware roles

- Waist tracker: drives the avatar root
- Left Shoulder and Right Shoulder OpenXR tracker roles: used for the wearer's left and right wrist trackers
- Left Foot and Right Foot: drive the avatar leg IK targets

The HTC sample action names the wrist roles “Shoulder”; this project maps those role poses to hand targets.

## Current test state

The five tracker position actions and their Unity transforms were observed changing together on the hardware. The dedicated avatar scene has a valid Humanoid Avatar and four configured Two Bone IK constraints. The avatar IK scene has not yet been verified during a real headset Play session.

The standalone build folders are intentionally excluded from Git. Build a fresh Windows player from the test scene after opening it in Unity.
