using TMPro;
using UnityEditor;
using UnityEngine;
using Body24.UIEffects;

namespace Body24.Editor
{
    public static class WeeklyGoalSceneAuthoring
    {
        [MenuItem("BODY 24/UI/Preview Weekly Goal Complete")]
        public static void Complete()=>Preview(3);
        [MenuItem("BODY 24/UI/Preview Weekly Goal In Progress")]
        public static void InProgress()=>Preview(2);
        static void Preview(int days)
        {
            if(EditorApplication.isPlaying)return;
            var app=Object.FindAnyObjectByType<Body24App>();var tracker=app.uiLayout.progressTracker;
            tracker.editorSampleData=true;tracker.editorTrainingDays=days;UILayoutSetup.Menu();
            Selection.activeGameObject=tracker.trainingDaysGroup.gameObject;
        }
        public static void Upgrade(Body24App app)
        {
            var tracker=app.uiLayout.progressTracker;if(tracker.trainingDaysGroup)return;
            Undo.RecordObject(tracker,"Group and restyle weekly training days");
            var weekly=(RectTransform)tracker.weeklyDays.transform.parent;
            var go=new GameObject("Training Days",typeof(RectTransform));Undo.RegisterCreatedObjectUndo(go,"Group training day indicator");
            var group=go.GetComponent<RectTransform>();group.SetParent(weekly,false);group.sizeDelta=weekly.rect.size;
            tracker.trainingDaysGroup=group;
            // Keep the user's weekly headings, summaries and count at their authored positions.
            Undo.SetTransformParent(tracker.weeklyDays.transform,group,"Group training days count");
            var oldLine=weekly.Find("Vertical Progress Line");if(oldLine)Undo.DestroyObjectImmediate(oldLine.gameObject);
            var circle=CircleSprite();var borderMaterial=BorderMaterial();
            float top=Mathf.Min(tracker.weeklyDays.rectTransform.anchoredPosition.y-tracker.weeklyDays.rectTransform.rect.height*.5f-30,20);
            float bottom=weekly.rect.yMin+40;
            float[] centers={top,(top+bottom)*.5f,bottom};
            float lineTop=top+18,lineBottom=bottom-18;
            for(int i=0;i<3;i++)
            {
                float a=i==0?lineTop:(centers[i-1]+centers[i])*.5f;
                float b=i==2?lineBottom:(centers[i]+centers[i+1])*.5f;
                var segment=Rect("Day "+(i+1)+" Line Segment",group,new Vector2(-105,(a+b)*.5f),new Vector2(9,a-b));
                segment.SetAsFirstSibling();tracker.goalSegments[i]=segment.gameObject.AddComponent<UnityEngine.UI.Image>();tracker.goalSegments[i].raycastTarget=false;
                var image=tracker.goalSpheres[i];Undo.RecordObject(image,"Use a flat UI circle");
                Undo.SetTransformParent(image.transform,group,"Group day circle");image.name="Day "+(i+1)+" Circle";
                image.sprite=circle;image.type=UnityEngine.UI.Image.Type.Simple;image.preserveAspect=true;
                image.rectTransform.anchoredPosition=new Vector2(-105,centers[i]);
                Undo.SetTransformParent(tracker.goalLabels[i].transform,group,"Group day label");
                var labelRect=tracker.goalLabels[i].rectTransform;Undo.RecordObject(labelRect,"Extend training day spacing");
                labelRect.anchoredPosition=new Vector2(labelRect.anchoredPosition.x,centers[i]);
                var border=Rect("Reached Wavy Border",image.transform,Vector2.zero,image.rectTransform.sizeDelta);
                tracker.goalBorders[i]=border.gameObject.AddComponent<WavyCircleBorder>();tracker.goalBorders[i].material=borderMaterial;
                tracker.goalBorders[i].phase=i*1.7f;tracker.goalBorders[i].raycastTarget=false;
            }
            if(tracker.periodCaption){Undo.RecordObject(tracker.periodCaption.gameObject,"Remove preview caption");tracker.periodCaption.gameObject.SetActive(false);}
            var title=tracker.frontUI.Find("Progress Title") as RectTransform;
            if(title){Undo.RecordObject(title,"Lower progress title");var pos=title.anchoredPosition;pos.y-=60;title.anchoredPosition=pos;}
            tracker.Refresh();EditorUtility.SetDirty(tracker);
        }
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.sizeDelta=size;rect.anchoredPosition=position;
            Undo.RegisterCreatedObjectUndo(go,"Create training day artwork");return rect;
        }
        static Material BorderMaterial()
        {
            const string path="Assets/Body24/UIEffects/Weekly Goal Wavy Border.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material)return material;
            material=new Material(Shader.Find("Body24/UI/Wavy Circle Border")){name="Weekly Goal Wavy Border"};AssetDatabase.CreateAsset(material,path);return material;
        }
        public static Sprite CircleSprite()
        {
            const string path="Assets/Body24/UIEffects/Weekly Goal Circle.asset";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite)return sprite;
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Weekly Goal Flat Circle",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float radius=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(32,32));pixels[y*64+x]=new Color(1,1,1,Mathf.Clamp01(30-radius));}
            texture.SetPixels(pixels);texture.Apply();AssetDatabase.CreateAsset(texture,"Assets/Body24/UIEffects/Weekly Goal Circle Texture.asset");
            sprite=Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100);sprite.name="Weekly Goal Circle";AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
    }
}
