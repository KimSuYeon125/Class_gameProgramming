using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GamePrototype.Tutorial.Editor
{
    [InitializeOnLoad]
    public static class TutorialSceneBuilder
    {
        const string Art = "Assets/Tutorial/Art/";
        public const string ScenePath = "Assets/Scenes/Tutorial.unity";
        static TutorialSceneBuilder() { EditorApplication.delayCall += PrepareOnce; }

        static void PrepareOnce()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += PrepareOnce; return; }
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            if (!File.Exists(Art + "ApprenticeSheet.png") || !File.Exists(Art + "TeacherPortrait.png")) return;
            Build();
        }

        [MenuItem("Tutorial/Build and Open Tutorial")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode before rebuilding the tutorial."); return; }
            var previous = SceneManager.GetActiveScene();
            bool canOpen = !previous.isDirty;
            try
            {
                AssetDatabase.Refresh();
                foreach (string file in Directory.GetFiles(Art,"*.png")) ConfigureTexture(file.Replace('\\','/'));
                HeroSpriteImporter.Import();
                foreach (string file in new[] {"BookClosed","BookOpen","Door","Monument","TeacherPortrait"}) SliceSingle(file);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var cameraObject = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));
                cameraObject.tag="MainCamera"; cameraObject.transform.position=new Vector3(0,0,-10);
                var camera=cameraObject.GetComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=5;
                camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.07f,.08f,.12f);
                var root=new GameObject("Tutorial - Library and Ruins");
                var controller=root.AddComponent<TutorialController>();
                controller.backgrounds=new[] {"LibraryWarm","LibraryRift","LibraryEntrance","Ruins"}.Select(n=>AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Extended/"+n+".png")).ToArray();
                HeroSpriteImporter.Assign(controller);
                controller.teacherPortrait=Sprite("TeacherPortrait");
                controller.bookClosed=Sprite("BookClosed"); controller.bookOpen=Sprite("BookOpen");
                controller.entranceDoor=Sprite("Door"); controller.monument=Sprite("Monument");
                controller.numberBubble=Sprite("NumberBubble");
                controller.koreanFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Tutorial/Fonts/MaruBuri-Regular.ttf");
                controller.BuildVisuals();
                EditorUtility.SetDirty(controller);
                EditorSceneManager.SaveScene(scene,ScenePath);
                var builds=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).ToList();
                builds.Insert(0,new EditorBuildSettingsScene(ScenePath,true)); EditorBuildSettings.scenes=builds.ToArray();
                if(canOpen) { if(previous.IsValid()) EditorSceneManager.CloseScene(previous,true); }
                else { EditorSceneManager.CloseScene(scene,true); SceneManager.SetActiveScene(previous); }
                AssetDatabase.SaveAssets();
                Debug.Log("Tutorial ready: Assets/Scenes/Tutorial.unity. Arrow keys: walk; F: interact; click/Space: dialogue. No opening or name entry.");
            }
            catch(Exception e) { Debug.LogException(e); if(previous.IsValid()) SceneManager.SetActiveScene(previous); }
        }

        static Sprite Sprite(string name) => AssetDatabase.LoadAllAssetsAtPath(Art+name+".png").OfType<Sprite>().First();

        static void ConfigureTexture(string path)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null) return;
            importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true; importer.mipmapEnabled=false; importer.isReadable=true;
            importer.maxTextureSize=2048; importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.filterMode=FilterMode.Bilinear; importer.wrapMode=TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        static void SliceSheet()
        {
            string path=Art+"ApprenticeSheet.png";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var names=new[] {"Idle","Walk0","Walk1","Walk2","Walk3","Portrait"};
            var data=new SpriteMetaData[6];
            for(int i=0;i<6;i++)
            {
                int w=texture.width/3,h=texture.height/2;
                Rect cell=new Rect((i%3)*w,texture.height-(i/3+1)*h,w,h);
                data[i]=new SpriteMetaData {name=names[i],rect=VisibleBounds(texture,cell),alignment=(int)SpriteAlignment.BottomCenter,pivot=new Vector2(.5f,0)};
            }
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.spriteImportMode=SpriteImportMode.Multiple;
#pragma warning disable 0618
            importer.spritesheet=data;
#pragma warning restore 0618
            importer.SaveAndReimport();
        }

        static void SliceSingle(string name)
        {
            string path=Art+name+".png";
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var bounds=VisibleBounds(texture,new Rect(0,0,texture.width,texture.height));
            var importer=(TextureImporter)AssetImporter.GetAtPath(path); importer.spriteImportMode=SpriteImportMode.Multiple;
#pragma warning disable 0618
            importer.spritesheet=new[] {new SpriteMetaData {name=name,rect=bounds,alignment=(int)SpriteAlignment.BottomCenter,pivot=new Vector2(.5f,0)}};
#pragma warning restore 0618
            importer.SaveAndReimport();
        }

        static Rect VisibleBounds(Texture2D texture,Rect cell)
        {
            var pixels=texture.GetPixels32();
            int minX=(int)cell.xMax,minY=(int)cell.yMax,maxX=(int)cell.xMin,maxY=(int)cell.yMin;
            for(int y=(int)cell.yMin;y<(int)cell.yMax;y++)
                for(int x=(int)cell.xMin;x<(int)cell.xMax;x++)
                    if(pixels[y*texture.width+x].a>180) { minX=Math.Min(minX,x); minY=Math.Min(minY,y); maxX=Math.Max(maxX,x); maxY=Math.Max(maxY,y); }
            if(maxX<minX || maxY<minY) throw new InvalidOperationException("No visible sprite in "+texture.name+" cell "+cell);
            minX=Math.Max((int)cell.xMin,minX-3); minY=Math.Max((int)cell.yMin,minY-3);
            maxX=Math.Min((int)cell.xMax-1,maxX+3); maxY=Math.Min((int)cell.yMax-1,maxY+3);
            return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
        }
    }
}
