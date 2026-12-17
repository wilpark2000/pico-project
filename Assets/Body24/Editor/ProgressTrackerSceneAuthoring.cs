using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Body24.UIEffects;

namespace Body24.Editor
{
    public static class ProgressTrackerSceneAuthoring
    {
        [MenuItem("BODY 24/UI/Preview Progress Body")]public static void Body()=>Preview(false);
        [MenuItem("BODY 24/UI/Preview Progress Mind")]public static void Mind()=>Preview(true);
        static void Preview(bool mind)
        {
            if(EditorApplication.isPlaying)return;
            var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();Materialize(app);
            app.uiLayout.progressTracker.showMind=mind;UILayoutSetup.Menu();
            EditorSceneManager.SaveScene(app.gameObject.scene);Selection.activeGameObject=app.uiLayout.progressTracker.frontUI.gameObject;
        }
        public static void MaterializeBothScenes()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Use Edit Mode.");
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
            {var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);if(s.isDirty)EditorSceneManager.SaveScene(s);}
            string backup="Backups/BeforeProgressTracker/"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
            foreach(string path in new[]{Body24Builder.ScenePath,Body24QuestBuilder.ScenePath})
            {
                if(!File.Exists(path))continue;File.Copy(path,backup+"/"+Path.GetFileName(path));
                var scene=EditorSceneManager.OpenScene(path);var app=UnityEngine.Object.FindAnyObjectByType<Body24App>();
                Materialize(app);UILayoutSetup.Menu();EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();Selection.activeGameObject=UnityEngine.Object.FindAnyObjectByType<Body24App>().uiLayout.progressTracker.frontUI.gameObject;
        }
        static void Materialize(Body24App app)
        {
            if(app.uiLayout.progressTracker)
            {
                var existing=app.uiLayout.progressTracker;
                foreach(var graphic in existing.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                {
                    if(!graphic.GetComponent<CanvasRenderer>())graphic.gameObject.AddComponent<CanvasRenderer>();
                    graphic.SetAllDirty();
                }
                foreach(var button in existing.periodButtons){button.label.textWrappingMode=TextWrappingModes.NoWrap;button.label.fontSize=24;}
                Axes(app,existing.holdGraph,"m");Axes(app,existing.puzzlesGraph,"");Axes(app,existing.averageGraph,"s");
                WeeklyGoalSceneAuthoring.Upgrade(app);
                return;
            }
            Undo.RecordObject(app.uiLayout,"Bind editable progress UI");Undo.RecordObject(app.contact,"Register progress tabs");
            var root=Rect("Progress Tracker UI",app.cards[0].transform.parent,Vector2.zero,new Vector2(1600,1600));
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Create editable progress tracker");
            var tracker=root.gameObject.AddComponent<ProgressTracker>();tracker.app=app;tracker.showMind=true;app.uiLayout.progressTracker=tracker;
            tracker.frontUI=Rect("Front Stats Pivot",root,Vector2.zero,new Vector2(1500,1600));
            tracker.frontUI.localScale=app.title.transform.parent.localScale;
            tracker.floorUI=Rect("Floor Tabs",root,Vector2.zero,new Vector2(1200,300));
            tracker.FollowPlayzone();
            Text(app,tracker.frontUI,"Progress Title","YOUR PROGRESS",new Vector2(-190,1485),new Vector2(920,70),44,TextAlignmentOptions.Left);
            tracker.periodCaption=Text(app,tracker.frontUI,"Period Caption","EDITOR PREVIEW / SAMPLE DATA",new Vector2(-190,1425),new Vector2(920,40),20,TextAlignmentOptions.Left);
            tracker.periodCaption.color=new Color(.62f,.76f,.79f,1);
            tracker.bodyButton=Button(app,tracker.floorUI,"Body Tab","BODY",new Vector2(-130,-85),new Vector2(240,70));
            tracker.mindButton=Button(app,tracker.floorUI,"Mind Tab","MIND",new Vector2(130,-85),new Vector2(240,70));
            string[] names={"MONTH","YEAR","ALL TIME"};
            for(int i=0;i<3;i++)tracker.periodButtons[i]=Button(app,tracker.floorUI,names[i]+" Range",names[i],new Vector2((i-1)*178,-170),new Vector2(160,60));
            var body=Panel("Body - Plank Time",tracker.frontUI,new Vector2(-190,1000),new Vector2(920,740));tracker.bodyPanel=body.gameObject;
            Text(app,body,"Title","TOTAL PLANK TIME",new Vector2(0,300),new Vector2(800,50),26,TextAlignmentOptions.Left);
            tracker.holdValue=Text(app,body,"Value","42m 18s",new Vector2(0,222),new Vector2(800,110),64,TextAlignmentOptions.Left);tracker.holdValue.color=app.config.mint;
            Text(app,body,"Graph Caption","EVERY SESSION ADDS UP",new Vector2(0,140),new Vector2(800,40),20,TextAlignmentOptions.Left).color=new Color(.62f,.76f,.79f,1);
            tracker.holdGraph=Graph(body,"Cumulative Plank Time",new Vector2(0,-60),new Vector2(760,330),app.config.mint);
            tracker.graphStartLabels[0]=Text(app,body,"Range Start","1 DEC",new Vector2(-285,-265),new Vector2(200,35),20,TextAlignmentOptions.Left);
            tracker.graphEndLabels[0]=Text(app,body,"Range End","31 DEC",new Vector2(285,-265),new Vector2(200,35),20,TextAlignmentOptions.Right);
            Text(app,body,"Unit","CUMULATIVE MINUTES",new Vector2(0,-320),new Vector2(800,30),18,TextAlignmentOptions.Left).color=new Color(.62f,.76f,.79f,1);
            var mind=Rect("Mind Graphs",tracker.frontUI,Vector2.zero,Vector2.zero);tracker.mindPanels=mind.gameObject;
            var puzzles=Panel("Puzzles Solved",mind,new Vector2(-190,1195),new Vector2(920,350));
            SmallChart(app,tracker,puzzles,"PUZZLES SOLVED",1,out tracker.puzzlesValue,out tracker.puzzlesGraph);
            var average=Panel("Average Solve Time",mind,new Vector2(-190,805),new Vector2(920,350));
            SmallChart(app,tracker,average,"AVERAGE SOLVE TIME",2,out tracker.averageValue,out tracker.averageGraph);
            var weekly=Panel("Weekly Goal",tracker.frontUI,new Vector2(500,1000),new Vector2(340,740));
            Text(app,weekly,"Title","WEEKLY GOAL",new Vector2(0,300),new Vector2(290,50),30,TextAlignmentOptions.Center);
            Text(app,weekly,"Flexible Days","ANY 3 DAYS THIS WEEK",new Vector2(0,250),new Vector2(290,35),18,TextAlignmentOptions.Center).color=new Color(.62f,.76f,.79f,1);
            tracker.weeklyHold=Text(app,weekly,"Plank Time","Plank time: --",new Vector2(0,175),new Vector2(290,40),22,TextAlignmentOptions.Left);
            tracker.weeklyPuzzles=Text(app,weekly,"Puzzles Solved","Puzzles Solved: --",new Vector2(0,125),new Vector2(290,40),22,TextAlignmentOptions.Left);
            tracker.weeklyDays=Text(app,weekly,"Days Count","0 / 3 TRAINING DAYS",new Vector2(0,60),new Vector2(290,35),20,TextAlignmentOptions.Left);tracker.weeklyDays.color=app.config.mint;
            var line=Rect("Vertical Progress Line",weekly,new Vector2(-105,-115),new Vector2(3,250)).gameObject.AddComponent<UnityEngine.UI.Image>();line.color=new Color(.26f,.47f,.46f,.8f);line.raycastTarget=false;
            var sphere=WeeklyGoalSceneAuthoring.CircleSprite();
            for(int i=0;i<3;i++)
            {
                float y=10-i*125;
                tracker.goalSpheres[i]=Rect("Day "+(i+1)+" Sphere",weekly,new Vector2(-105,y),new Vector2(36,36)).gameObject.AddComponent<UnityEngine.UI.Image>();
                tracker.goalSpheres[i].sprite=sphere;tracker.goalSpheres[i].raycastTarget=false;
                tracker.goalLabels[i]=Text(app,weekly,"Day "+(i+1)+" Label","DAY "+(i+1),new Vector2(40,y),new Vector2(205,65),23,TextAlignmentOptions.Left);
            }
            var targets=new List<HoldTarget>(app.contact.targets);
            foreach(var b in new[]{tracker.bodyButton,tracker.mindButton,tracker.periodButtons[0],tracker.periodButtons[1],tracker.periodButtons[2]})targets.Add(b);
            app.contact.targets=targets.ToArray();Axes(app,tracker.holdGraph,"m");Axes(app,tracker.puzzlesGraph,"");Axes(app,tracker.averageGraph,"s");WeeklyGoalSceneAuthoring.Upgrade(app);tracker.Refresh();
            EditorUtility.SetDirty(app.uiLayout);EditorUtility.SetDirty(app.contact);EditorUtility.SetDirty(tracker);
            EditorSceneManager.MarkSceneDirty(app.gameObject.scene);
        }
        static void SmallChart(Body24App app,ProgressTracker tracker,RectTransform panel,string title,int index,out TMP_Text value,out ProgressGraph graph)
        {
            Text(app,panel,"Title",title,new Vector2(0,130),new Vector2(800,35),23,TextAlignmentOptions.Left);
            value=Text(app,panel,"Value","--",new Vector2(0,82),new Vector2(800,60),42,TextAlignmentOptions.Left);value.color=app.config.mint;
            graph=Graph(panel,"Graph",new Vector2(0,-35),new Vector2(760,140),app.config.mint);
            tracker.graphStartLabels[index]=Text(app,panel,"Range Start","1 DEC",new Vector2(-285,-140),new Vector2(200,30),19,TextAlignmentOptions.Left);
            tracker.graphEndLabels[index]=Text(app,panel,"Range End","31 DEC",new Vector2(285,-140),new Vector2(200,30),19,TextAlignmentOptions.Right);
        }
        static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
        }
        static RectTransform Panel(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var rect=Rect(name,parent,position,size);rect.gameObject.AddComponent<CanvasRenderer>();var face=rect.gameObject.AddComponent<JellyButtonGraphic>();
            face.color=new Color(.025f,.055f,.073f,.96f);face.Accent=new Color(.22f,.43f,.44f,.55f);face.raycastTarget=false;return rect;
        }
        static TMP_Text Text(Body24App app,Transform parent,string name,string content,Vector2 position,Vector2 size,float fontSize,TextAlignmentOptions alignment)
        {
            var rect=Rect(name,parent,position,size);var text=rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font=app.title.font;text.text=content;text.fontSize=fontSize;text.color=Color.white;text.alignment=alignment;text.raycastTarget=false;
            text.textWrappingMode=TextWrappingModes.NoWrap;return text;
        }
        static ProgressGraph Graph(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {var graph=Rect(name,parent,position,size).gameObject.AddComponent<ProgressGraph>();graph.color=color;graph.raycastTarget=false;return graph;}
        static void Axes(Body24App app,ProgressGraph graph,string unit)
        {
            if(graph.maximumLabel)return;
            var rect=graph.rectTransform;var p=rect.anchoredPosition;
            graph.unit=unit;
            graph.maximumLabel=Text(app,rect.parent,"Graph Maximum","--",new Vector2(p.x-410,p.y+rect.rect.height*.5f),new Vector2(55,30),16,TextAlignmentOptions.Right);
            graph.maximumLabel.color=new Color(.6f,.73f,.77f,.85f);
            Text(app,rect.parent,"Graph Zero","0",new Vector2(p.x-410,p.y-rect.rect.height*.5f),new Vector2(55,30),16,TextAlignmentOptions.Right).color=new Color(.6f,.73f,.77f,.85f);
        }
        static HoldTarget Button(Body24App app,Transform parent,string name,string label,Vector2 position,Vector2 size)
        {
            var b=UnityEngine.Object.Instantiate(app.uiLayout.playButton,parent,false);b.name=name;b.transform.localScale=Vector3.one;b.transform.localRotation=Quaternion.identity;
            b.surface.anchorMin=b.surface.anchorMax=b.surface.pivot=new Vector2(.5f,.5f);b.SetSize(size);b.surface.anchoredPosition=position;b.SetLabel(label);
            b.label.fontSize=size.x<200?24:27;b.label.textWrappingMode=TextWrappingModes.NoWrap;b.label.enableAutoSizing=false;b.activateOnPress=true;b.gameplay=false;b.Fill(0);b.gameObject.SetActive(true);return b;
        }
        static Sprite SphereSprite()
        {
            const string path="Assets/Body24/UIEffects/Weekly Goal Sphere.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(existing)return existing;
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Weekly Goal Sphere Texture",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float nx=(x+ .5f-32)/30,ny=(y+.5f-32)/30,r=nx*nx+ny*ny;
                float alpha=Mathf.Clamp01((1-r)*12);float nz=Mathf.Sqrt(Mathf.Clamp01(1-r));
                float shade=.18f+.7f*Mathf.Max(0,Vector3.Dot(new Vector3(nx,ny,nz),new Vector3(-.3f,.55f,.78f).normalized));
                shade+=.45f*Mathf.Pow(Mathf.Max(0,1-((nx+.28f)*(nx+.28f)+(ny-.38f)*(ny-.38f))*6),6);
                pixels[y*64+x]=new Color(shade,shade,shade,alpha);
            }
            texture.SetPixels(pixels);texture.Apply();AssetDatabase.CreateAsset(texture,"Assets/Body24/UIEffects/Weekly Goal Sphere Texture.asset");
            var sprite=Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100);sprite.name="Weekly Goal Sphere";AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
    }
}
