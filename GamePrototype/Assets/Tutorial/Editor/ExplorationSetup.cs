using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GamePrototype.Tutorial.Editor
{
    public static class ExplorationSetup
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tutorial/Apply Movement and Extended Rooms")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before applying exploration changes.");
            HeroSpriteImporter.Import();
            var textures = new[] { "LibraryWarm", "LibraryRift", "LibraryEntrance", "Ruins" }
                .Select(name => "Assets/Tutorial/Art/Extended/" + name + ".png").Select(path => {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Default;
                    importer.mipmapEnabled = false; importer.isReadable = false;
                    importer.maxTextureSize = 4096;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                }).ToArray();
            var scene = SceneManager.GetSceneByPath(TutorialSceneBuilder.ScenePath);
            bool loaded = scene.IsValid() && scene.isLoaded;
            if (!loaded) scene = EditorSceneManager.OpenScene(TutorialSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var controller = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TutorialController>(true)).Single();
                HeroSpriteImporter.Assign(controller);
                controller.backgrounds = textures;
                var serialized = new SerializedObject(controller);
                var background = (RawImage)serialized.FindProperty("background").objectReferenceValue;
                var nextBackground = (RawImage)serialized.FindProperty("nextBackground").objectReferenceValue;
                var player = (Image)serialized.FindProperty("player").objectReferenceValue;
                background.texture = nextBackground.texture = textures[0];
                controller.ConfigureExploration();
                player.sprite = controller.apprenticeIdle;
                player.rectTransform.anchoredPosition = new Vector2(180, -420);
                player.rectTransform.sizeDelta = new Vector2(TutorialController.PlayerHeight * player.sprite.rect.width / player.sprite.rect.height, TutorialController.PlayerHeight);
                Verify(controller, player);
                EditorUtility.SetDirty(controller);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Exploration applied: four directions, horizontal Shift run, extended rooms and scrolling camera.");
            }
            finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
        }

        static void Verify(TutorialController controller, Image player)
        {
            var type = typeof(TutorialController);
            var move = type.GetMethod("MovePlayer", Private);
            var phase = type.GetField("phase", Private);
            var oldPhase = phase.GetValue(controller);
            var initial = player.rectTransform.anchoredPosition;
            void Reset(Vector2 at)
            {
                player.rectTransform.anchoredPosition = at;
                type.GetField("velocity", Private).SetValue(controller, 0f);
                type.GetField("depthVelocity", Private).SetValue(controller, 0f);
                type.GetField("depthFacing", Private).SetValue(controller, 0);
                type.GetField("walkTime", Private).SetValue(controller, 0f);
                type.GetField("running", Private).SetValue(controller, false);
            }
            void Step(Vector2 input, bool shift, int frames)
            {
                for (int i = 0; i < frames; i++) move.Invoke(controller, new object[] { input, shift, 1f / 60f });
            }
            void Check(bool result, string message)
            {
                if (!result) throw new InvalidOperationException("Exploration verification: " + message);
            }
            try
            {
                Check(controller.apprenticeWalk.Length == 8 && controller.apprenticeWalkFront.Length == 4 && controller.apprenticeWalkBack.Length == 4, "missing animation frames");
                phase.SetValue(controller, Enum.Parse(phase.FieldType, "Book"));
                Reset(new Vector2(180, -420));
                Step(Vector2.left, true, 120);
                Check(Mathf.Approximately(player.rectTransform.anchoredPosition.x, -320), "desk can be crossed in rear lane");
                Step(Vector2.down, false, 40);
                Check(Mathf.Approximately(player.rectTransform.anchoredPosition.y, -480), "front floor boundary");
                Step(Vector2.left, true, 100);
                Check(player.rectTransform.anchoredPosition.x < -1080, "cannot go around desk in front lane");
                Step(Vector2.up, false, 70);
                Check(Mathf.Approximately(player.rectTransform.anchoredPosition.y, -405), "bookshelf floor boundary");
                Reset(new Vector2(800, -460)); Step(Vector2.up, false, 15);
                float normalY = player.rectTransform.anchoredPosition.y;
                Reset(new Vector2(800, -460)); Step(Vector2.up, true, 15);
                Check(Mathf.Approximately(normalY, player.rectTransform.anchoredPosition.y), "Shift accelerates front/back movement");
                Check(controller.apprenticeWalkBack.Contains(player.sprite), "up key does not show back animation");
                Reset(new Vector2(800, -420)); Step(Vector2.down, true, 15);
                Check(controller.apprenticeWalkFront.Contains(player.sprite), "down key does not show front animation");
                Reset(new Vector2(800, -420)); Step(Vector2.right, true, 30);
                Check((float)type.GetField("velocity", Private).GetValue(controller) > 300 &&
                    controller.apprenticeWalk.Contains(player.sprite) && Quaternion.Angle(player.rectTransform.localRotation, Quaternion.identity) > 0,
                    "horizontal run speed or animation");
                Reset(new Vector2(800, -420)); Step(Vector2.one, true, 15);
                Check(!(bool)type.GetField("running", Private).GetValue(controller), "diagonal input runs");
                foreach (string libraryPhase in new[] { "Book", "Door" })
                {
                    phase.SetValue(controller, Enum.Parse(phase.FieldType, libraryPhase));
                    Reset(new Vector2(0, -460));
                    Step(Vector2.one, false, 140);
                    Check(Mathf.Approximately(player.rectTransform.anchoredPosition.y, -405), "diagonal movement enters bookshelves");
                }
                phase.SetValue(controller, Enum.Parse(phase.FieldType, "Exit"));
                Reset(new Vector2(800, -420));
                Step(Vector2.up, false, 60);
                Check(Mathf.Approximately(player.rectTransform.anchoredPosition.y, -350), "ruins back floor boundary");
                Reset(new Vector2(800, -420)); Step(Vector2.right, true, 200);
                Check(Mathf.Approximately(player.rectTransform.anchoredPosition.x, 1760), "right room boundary");
                Step(Vector2.left, true, 500);
                Check(Mathf.Approximately(player.rectTransform.anchoredPosition.x, -1760), "left room boundary");
                var target = type.GetMethod("CameraTarget", BindingFlags.Static | BindingFlags.NonPublic);
                Check((float)target.Invoke(null, new object[] { 1800f }) == 960f &&
                    (float)target.Invoke(null, new object[] { -1800f }) == -960f, "camera extends past room edges");
                Debug.Log("Exploration verification passed: desk collision/bypass, floor/world bounds, front/back sprites, horizontal-only run, camera limits.");
            }
            finally
            {
                Reset(initial);
                phase.SetValue(controller, oldPhase);
                type.GetField("facingLeft", Private).SetValue(controller, false);
                player.sprite = controller.apprenticeIdle;
                player.rectTransform.localScale = Vector3.one;
                player.rectTransform.sizeDelta = new Vector2(TutorialController.PlayerHeight * player.sprite.rect.width / player.sprite.rect.height, TutorialController.PlayerHeight);
            }
        }
    }
}
