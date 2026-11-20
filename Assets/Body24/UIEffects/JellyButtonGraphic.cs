using UnityEngine;
using UnityEngine.UI;

namespace Body24.UIEffects
{
    /// <summary>A reusable, four-vertex SDF button surface. Text, fill and hit geometry stay independent.</summary>
    [AddComponentMenu("UI/Effects/Jelly Button Graphic")]
    public sealed class JellyButtonGraphic : MaskableGraphic
    {
        [SerializeField, Min(0)] float cornerRadius = 16;
        [SerializeField, Min(1)] float glowPadding = 16;
        [SerializeField] Color accent = new Color(.35f, 1, .73f, 1);
        [SerializeField] bool outlineOnly;
        public bool OutlineOnly {get=>outlineOnly;set {outlineOnly=value;SetVerticesDirty();}}
        float hold, pulseTime = -1000;
        bool selected, combined;
        bool tutorialCue;
        bool victory;
        public void SetVictory(bool value) { if(victory==value)return;victory=value;SetVerticesDirty(); }
        static Material sharedMaterial;
        public override Material defaultMaterial
        {
            get
            {
                if (!sharedMaterial) sharedMaterial = Resources.Load<Material>("Body24Jelly");
                return sharedMaterial ? sharedMaterial : base.defaultMaterial;
            }
        }
        public Color Accent { get => accent; set { if (accent == value) return; accent = value; SetVerticesDirty(); } }
        public bool Combined => combined;
        public bool Selected => selected;
        public bool TutorialCue => tutorialCue;
        public void SetTutorialCue(bool value) { if(tutorialCue==value) return; tutorialCue=value;SetVerticesDirty(); }
        public float Hold => hold;
        public float PulseTime => pulseTime;
        public void SetHold(float value) { value = Mathf.Clamp01(value); if (hold == value) return; hold = value; SetVerticesDirty(); }
        public void SetSelected(bool value) { if (selected == value) return; selected = value; SetVerticesDirty(); }
        public void SetCombined(bool value) { if (combined == value) return; combined = value; SetVerticesDirty(); }
        public void Pulse() { pulseTime = Time.time; SetVerticesDirty(); }
        protected override void OnEnable() { base.OnEnable(); Channels(); }
        protected override void OnCanvasHierarchyChanged() { base.OnCanvasHierarchyChanged(); Channels(); }
        void Channels()
        {
            if (canvas) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1 |
                AdditionalCanvasShaderChannels.TexCoord2 | AdditionalCanvasShaderChannels.TexCoord3;
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Channels();
            Rect rect = GetPixelAdjustedRect(); Vector2 half = rect.size * .5f;
            if (half.x <= 0 || half.y <= 0) return;
            float radius = Mathf.Min(cornerRadius, Mathf.Min(half.x, half.y));
            for (int i = 0; i < 4; i++)
            {
                var v = UIVertex.simpleVert;
                Vector2 p = new Vector2(i < 2 ? -1 : 1, i == 0 || i == 3 ? -1 : 1) * (half + Vector2.one * glowPadding);
                v.position = rect.center + p; v.color = color;
                v.uv0 = new Vector4(p.x, p.y, (tutorialCue ? .28f : 0)+(victory ? 1f : 0), outlineOnly ? 0 : 1);
                v.uv1 = new Vector4(half.x, half.y, radius, glowPadding);
                v.uv2 = new Vector4(hold, selected ? 1 : 0, combined ? 1 : 0, pulseTime);
                v.uv3 = new Vector4(accent.r, accent.g, accent.b, accent.a);
                vh.AddVert(v);
            }
            vh.AddTriangle(0, 1, 2); vh.AddTriangle(2, 3, 0);
        }
    }
}
