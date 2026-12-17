using TMPro;
using UnityEditor;
using UnityEngine;

namespace Body24.Editor
{
    public static class ResultsTextAuthoring
    {
        public static void Materialize(Body24App app)
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Use Edit Mode.");
            var ui=app.uiLayout;if(ui.HasSeparateResultValues)return;
            var template=app.resultsLabel;
            var parent=template.rectTransform;
            Undo.RecordObject(ui,"Bind separate result values");Undo.RecordObject(template,"Split statistics text");
            var glow=ValueMaterial(template,app.config.mint);
            var values=new TMP_Text[4];var names=new[]{"Time","Score","Puzzles","Average Solve"};
            var labels=new[]{"Time:","Score:","Puzzles:","Average solve:"};
            for(int i=0;i<4;i++)
            {
                var row=new GameObject(names[i],typeof(RectTransform));Undo.RegisterCreatedObjectUndo(row,"Create result row");
                var rect=row.GetComponent<RectTransform>();rect.SetParent(parent,false);
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.pivot=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(parent.rect.width,parent.rect.height/4);
                rect.anchoredPosition=new Vector2(0,-parent.rect.height*(i+.5f)/4);
                var label=Text(template,rect,"Label",labels[i]);label.color=Color.white;
                label.alignment=TextAlignmentOptions.MidlineRight;
                Stretch(label.rectTransform,0,.55f);
                var value=Text(template,rect,"Value","--");value.color=app.config.mint;
                value.fontSharedMaterial=glow;value.extraPadding=true;value.alignment=TextAlignmentOptions.MidlineLeft;
                Stretch(value.rectTransform,.58f,1);
                value.UpdateMeshPadding();values[i]=value;
            }
            ui.resultTimeValue=values[0];ui.resultScoreValue=values[1];
            ui.resultPuzzlesValue=values[2];ui.resultAverageValue=values[3];
            template.enabled=false;template.text="";
            EditorUtility.SetDirty(ui);EditorUtility.SetDirty(template);
        }
        static TMP_Text Text(TMP_Text source,Transform parent,string name,string content)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
            go.layer=source.gameObject.layer;go.transform.SetParent(parent,false);
            var text=go.GetComponent<TextMeshProUGUI>();EditorUtility.CopySerialized(source,text);
            text.enabled=true;text.text=content;text.raycastTarget=false;text.margin=Vector4.zero;
            text.textWrappingMode=TextWrappingModes.NoWrap;
            Undo.RegisterCreatedObjectUndo(go,"Create editable result text");return text;
        }
        static void Stretch(RectTransform rect,float left,float right)
        {
            rect.anchorMin=new Vector2(left,0);rect.anchorMax=new Vector2(right,1);
            rect.offsetMin=rect.offsetMax=Vector2.zero;rect.localRotation=Quaternion.identity;rect.localScale=Vector3.one;
        }
        static Material ValueMaterial(TMP_Text source,Color brand)
        {
            string directory="Assets/Body24/UIEffects";
            string path=directory+"/Results Value Glow "+source.font.name.Replace('/','_')+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing)return existing;
            var material=new Material(source.fontSharedMaterial){name="Results Value Glow "+source.font.name};
            material.shader=Shader.Find("TextMeshPro/Distance Field");
            material.SetColor("_FaceColor",Color.white);material.SetFloat("_OutlineWidth",0);
            material.DisableKeyword("UNDERLAY_ON");material.DisableKeyword("UNDERLAY_INNER");material.DisableKeyword("BEVEL_ON");
            material.EnableKeyword("GLOW_ON");material.SetColor("_GlowColor",new Color(brand.r,brand.g,brand.b,.18f));
            material.SetFloat("_GlowOffset",0);material.SetFloat("_GlowInner",.015f);
            material.SetFloat("_GlowOuter",.07f);material.SetFloat("_GlowPower",.8f);
            AssetDatabase.CreateAsset(material,path);return material;
        }
    }
}
