using UnityEngine;
using ByteDance.PICO.XR;

namespace CupToss
{
    /// <summary>
    /// Polls the PICO OS 6 hand-tracking API (ByteDance.PICO.XR.PXR_HandTracking)
    /// for both hands and turns the raw joint data into a simple per-hand state:
    /// tracking status, pinch position/strength and aim ray.
    /// Joint poses are reported by the SDK in the same world space as the XR origin.
    /// </summary>
    public static class HandInput
    {
        public struct HandState
        {
            public bool tracked;
            public Vector3 pinchPosition;
            public float pinchAmount; // 0 = open, 1 = fully pinched
            public Vector3 aimOrigin;
            public Vector3 aimDirection;
            public bool aimValid;
        }

        // Pinch distances (normalised by hand scale) with hysteresis built in by the caller.
        public const float PinchCloseDistance = 0.025f;
        public const float PinchOpenDistance = 0.055f;

        public static HandState Sample(HandType hand)
        {
            var state = new HandState();

            var joints = new HandJointLocations();
            bool jointsOk = PXR_HandTracking.GetJointLocations(hand, ref joints);
            state.tracked = jointsOk
                            && joints.isActive == 1
                            && joints.jointCount > (uint)HandJoint.JointIndexTip;

            if (state.tracked)
            {
                float scale = joints.handScale > 0.0001f ? joints.handScale : 1f;
                Vector3 thumb = joints.jointLocations[(int)HandJoint.JointThumbTip].pose.Position.ToVector3();
                Vector3 index = joints.jointLocations[(int)HandJoint.JointIndexTip].pose.Position.ToVector3();
                state.pinchPosition = (thumb + index) * 0.5f;
                float d = Vector3.Distance(thumb, index) / scale;
                state.pinchAmount = Mathf.Clamp01(1f - (d - PinchCloseDistance) / (PinchOpenDistance - PinchCloseDistance));
            }

            var aim = new HandAimState();
            if (PXR_HandTracking.GetAimState(hand, ref aim))
            {
                state.aimOrigin = aim.aimRayPose.Position.ToVector3();
                state.aimDirection = aim.aimRayPose.Orientation.ToQuat() * Vector3.forward;
                state.aimValid = state.tracked;
            }

            return state;
        }
    }
}
