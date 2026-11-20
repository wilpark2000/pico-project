using UnityEngine;
namespace Body24
{
    public class PlayzoneView : MonoBehaviour
    {
        const float LaneLength = .3f, LaneTopOffset = .3f;
        public static float LaneCenterDepth(float depth) => depth - LaneTopOffset - LaneLength * .5f;
        public LineRenderer outline, centre, leftLane, rightLane;
        public float LaneHalfThickness(int hand)
        {
            var line=hand==0 ? leftLane : rightLane;
            return line ? Mathf.Max(line.startWidth,line.endWidth)*.5f : 0;
        }
        readonly ParticleSystem[][] laneParticles = new ParticleSystem[2][];
        readonly UnityEngine.UI.Graphic[] handOutlines = new UnityEngine.UI.Graphic[2];
        readonly LineRenderer[] cachedLanes = new LineRenderer[2];

        void CacheLaneIndicators(int hand)
        {
            var lane = hand == 0 ? leftLane : rightLane;
            if (cachedLanes[hand] == lane && laneParticles[hand] != null) return;
            cachedLanes[hand] = lane;
            laneParticles[hand] = lane ? lane.GetComponentsInChildren<ParticleSystem>(true) : new ParticleSystem[0];
            handOutlines[hand] = null;
            if (!lane) return;
            foreach (var graphic in lane.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                if (graphic.name == "Hand Outlines") { handOutlines[hand] = graphic; break; }
        }
        public void UpdateLaneHighlights(bool leftOccupied, bool rightOccupied, bool awaitingStart)
        {
            for (int hand = 0; hand < 2; hand++)
            {
                CacheLaneIndicators(hand);
                var handOutline = handOutlines[hand];
                bool occupied = hand == 0 ? leftOccupied : rightOccupied;
                bool play = awaitingStart && isActiveAndEnabled && !occupied && handOutline &&
                    handOutline.isActiveAndEnabled && handOutline.color.a > 0;
                foreach (var particles in laneParticles[hand])
                {
                    if (!particles) continue;
                    if (play && particles.gameObject.activeInHierarchy)
                    {
                        if (!particles.isPlaying) particles.Play(false);
                    }
                    else if (particles.isPlaying || particles.particleCount > 0)
                        particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }
        void OnDisable() => UpdateLaneHighlights(false, false, false);
        public void Layout(float depth, float halfWidth, float lane)
        {
            Set(outline, new[] { new Vector3(-halfWidth, 0, 0), new Vector3(-halfWidth, 0, depth), new Vector3(halfWidth, 0, depth), new Vector3(halfWidth, 0, 0), new Vector3(-halfWidth, 0, 0) });
            Set(centre, new[] { new Vector3(0, 0, 0), new Vector3(0, 0, depth) });
            SetLane(leftLane, -lane, depth);
            SetLane(rightLane, lane, depth);
        }
        public void ShowLanes(bool visible)
        {
            if (!visible) UpdateLaneHighlights(false, false, false);
            leftLane.gameObject.SetActive(visible); rightLane.gameObject.SetActive(visible);
        }
        void SetLane(LineRenderer line, float x, float depth)
        {
            var top = new Vector3(x, 0, depth - LaneTopOffset);
            var bottom = top - Vector3.forward * LaneLength;
            var worldBottom = outline.transform.TransformPoint(bottom);
            var worldTop = outline.transform.TransformPoint(top);
            Set(line, line.useWorldSpace
                ? new[] { worldBottom, worldTop }
                : new[] { line.transform.InverseTransformPoint(worldBottom), line.transform.InverseTransformPoint(worldTop) });
            var icon = line.transform.Find("Hand Icon");
            if (icon != null)
                icon.position = (worldBottom + worldTop) * .5f;
        }
        public bool ContainsPalm(int hand, Vector3 palm, float palmRadius)
        {
            var line = hand == 0 ? leftLane : rightLane;
            if (!line || line.positionCount < 2) return false;
            Vector3 start = PointInWorld(line, 0), end = PointInWorld(line, 1);
            var axis = Vector3.ProjectOnPlane(end - start, Vector3.up);
            float length = axis.magnitude;
            if (length <= Mathf.Epsilon) return false;
            axis /= length;
            var offset = Vector3.ProjectOnPlane(palm - start, Vector3.up);
            float along = Vector3.Dot(offset, axis);
            float across = (offset - axis * along).magnitude;
            return along >= 0 && along <= length && across <= Mathf.Lerp(line.startWidth, line.endWidth, along / length) * .5f + palmRadius;
        }
        static Vector3 PointInWorld(LineRenderer line, int index)
        {
            var point = line.GetPosition(index);
            return line.useWorldSpace ? point : line.transform.TransformPoint(point);
        }
        void Set(LineRenderer line, Vector3[] points) { line.positionCount = points.Length; line.SetPositions(points); }
    }
}
