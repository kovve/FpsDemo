using System.Text;
using UnityEngine;

namespace Unity.FPS.UI
{
    public static class ReplayTrackIdUtility
    {
        public static string BuildTrackId(Transform target)
        {
            if (target == null)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            Transform current = target;
            while (current != null)
            {
                builder.Insert(0, "/" + current.GetSiblingIndex() + ":" + current.name);
                current = current.parent;
            }

            return builder.ToString();
        }

        public static float NormalizeAngle(float angle)
        {
            if (angle > 180f)
            {
                angle -= 360f;
            }

            return angle;
        }
    }
}
