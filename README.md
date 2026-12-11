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

## Run the calibrated avatar scene

Restore the original `Assets/Models/Avatars/Biped_Humanoid.fbx` beside its checked-in `.meta` file. If your Unity AI Assistant package includes `Modules/Unity.AI.Animate/Motion/Runtime/Prefabs/Actors/biped_v1/Biped_Humanoid.fbx`, that model also worked in the simulated test. Copy only the FBX and keep the project's existing import metadata.

Open `VIVETrackerAvatarRetargetTest.unity` in the diagnostic sample and enter Play. The Animator plays a static standing pose that supplies the base skeleton for all four IK constraints.

1. With all five trackers active, stand upright with your feet apart and match the avatar's starting arm and leg pose. The line between the feet sets the initial heading.
2. With the Game view or player focused, press **C** on the PC keyboard. The HMD status board should show **Calibrated**. If it requests a tracker or a wider stance, correct the pose and press **C** again.
3. Move one wrist toward your chest. The corresponding calibrated target and hand bone should move together. Then take a step and turn your hips. Press **C** again in the starting pose after adjusting a tracker mount.

Calibration aligns the avatar's hips to the waist tracker and stores each tracker-to-target offset. Wrist and foot IK use position weights, so rotation of a tracker affects its mount offset while the hand or foot keeps the rig's existing rotation behavior.

## Current test state

The five tracker position actions and their Unity transforms were observed changing together on the hardware. The dedicated avatar scene has a valid Humanoid Avatar and four configured Two Bone IK constraints. The avatar IK scene has not yet been verified during a real headset Play session.

The standalone build folders are intentionally excluded from Git. Build a fresh Windows player from the test scene after opening it in Unity.
