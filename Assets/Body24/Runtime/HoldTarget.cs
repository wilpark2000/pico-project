using UnityEngine;
using TMPro;
namespace Body24
{
    public class HoldTarget : MonoBehaviour
    {
        public RectTransform surface;
        public UnityEngine.UI.Image background, progress, border;
        public TMP_Text label, caption;
        public BoxCollider hitVolume;
        public Color normalColor;
        public Color highlightedFill = new Color(.07f,.28f,.25f,.98f);
        bool highlighted;
        public bool activateOnPress;
        public Body24.UIEffects.JellyButtonGraphic jelly;
        [System.NonSerialized] public System.Action<bool> action;
        [System.NonSerialized] public bool gameplay;
        public bool Interactable => isActiveAndEnabled && gameObject.activeInHierarchy && action != null;
        public bool Contains(HandSample hand, CapsuleCollider capsule)
        {
            if (!Interactable || !hand.valid || !capsule || !capsule.enabled || !capsule.gameObject.activeInHierarchy) return false;
            // Select only with the collider attached to the visible palm sphere.
            // Never create another invisible contact volume at the fingertip.
            return Physics.ComputePenetration(
                capsule, capsule.transform.position, capsule.transform.rotation,
                hitVolume, hitVolume.transform.position, hitVolume.transform.rotation,
                out _, out _);
        }
        public void Fill(float amount) { progress.fillAmount = amount; if (jelly) jelly.SetHold(amount); }
        public void Highlight(bool selected, Color color)
        {
            border.color = selected ? color : new Color(.22f, .38f, .43f, 1);
            highlighted=selected; UpdateFace();
            if (jelly) { jelly.SetSelected(selected); jelly.Accent = color; }
        }
        public void PressFeedback() { if (jelly) jelly.Pulse(); if(Body24Audio.Instance) Body24Audio.Instance.ButtonSelected(this); }
        void OnDisable() {if(Body24Audio.Instance) Body24Audio.Instance.EndFill(this);}
        public void SetCombined(bool combined) { if (jelly) jelly.SetCombined(combined); }
        void UpdateFace() { var face=highlighted ? highlightedFill : normalColor; background.color=face; if(jelly) jelly.color=face; }
        public void SetFaceColor(Color color) { normalColor=color; UpdateFace(); }
        public void ApplyJellyStyle(Color face, Color accent)
        {
            if (!jelly)
            {
                var existing = surface.Find("Jelly Surface");
                if (existing) jelly = existing.GetComponent<Body24.UIEffects.JellyButtonGraphic>();
                else
                {
                    var go = new GameObject("Jelly Surface",typeof(RectTransform),typeof(CanvasRenderer),typeof(Body24.UIEffects.JellyButtonGraphic));
                    go.layer=surface.gameObject.layer;
                    go.transform.SetParent(surface,false); go.transform.SetAsFirstSibling();
                    jelly = go.GetComponent<Body24.UIEffects.JellyButtonGraphic>();
                    var rect = jelly.rectTransform; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
                    rect.offsetMin=rect.offsetMax=Vector2.zero;
                }
            }
            jelly.raycastTarget=false; jelly.Accent=accent; SetFaceColor(face);
            background.enabled=false; border.enabled=false;
        }
        public void SetLabel(string text, string subtitle = "")
        {
            label.text=text;
            if(caption) {caption.text=subtitle;caption.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));}
            label.rectTransform.anchoredPosition=new Vector2(0,string.IsNullOrEmpty(subtitle) ? 0 : surface.rect.height*.09f);
        }
        public void SetSize(Vector2 size)
        {
            surface.sizeDelta = size;
            foreach (var image in new[] { background, progress })
            {
                var rect = image.rectTransform;
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.one * 3; rect.offsetMax = Vector2.one * -3;
            }
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, .5f);
            bool hasCaption=caption && !string.IsNullOrEmpty(caption.text);
            label.rectTransform.anchoredPosition = new Vector2(0, hasCaption ? size.y * .09f : 0);
            label.rectTransform.sizeDelta = new Vector2(size.x - 16, size.y * .62f);
            if (caption)
            {
                caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(.5f, .5f);
                caption.rectTransform.anchoredPosition = new Vector2(0, -size.y * .31f);
                caption.rectTransform.sizeDelta = new Vector2(size.x - 16, size.y * .22f);
            }
            hitVolume.size = new Vector3(size.x, size.y, 60);
            hitVolume.center = Vector3.zero;
        }
    }
}
