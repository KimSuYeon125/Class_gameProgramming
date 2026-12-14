using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace GamePrototype.Tutorial.Editor
{
    public static class HeroSpriteImporter
    {
        const string WalkPath = "Assets/Tutorial/Art/Hero/ApprenticeWalk.png";
        const string IdlePath = "Assets/Tutorial/Art/Hero/ApprenticeIdlePortrait.png";
        const string RunPath = "Assets/Tutorial/Art/Hero/ApprenticeRun.png";
        const string DepthPath = "Assets/Tutorial/Art/Hero/ApprenticeDepthWalk.png";

        public static void Import()
        {
            AssetDatabase.Refresh();
            ImportRegisteredSheet(WalkPath, "Walk");
            ImportRegisteredSheet(RunPath, "Run");

            var idle = Prepare(IdlePath);
            int cellWidth = idle.width / 2;
            var standing = Bounds(idle, new Rect(0, 0, cellWidth, idle.height));
            // Same padding fraction as walking so visible body height stays consistent.
            float padding = .01f * standing.height;
            standing = new Rect(standing.xMin - padding, standing.yMin - padding,
                standing.width + padding * 2, standing.height + padding * 2);
            var portrait = Bounds(idle, new Rect(cellWidth, 0, idle.width - cellWidth, idle.height));
            Save(IdlePath, new[] { Frame("Idle", standing), Frame("Portrait", portrait) });
            ImportRegisteredSheet(DepthPath, "Depth", horizontalInset: 24);
        }

        // The walk and run sheets already share a frame origin and scale.
        static void ImportRegisteredSheet(string path, string prefix, int horizontalInset = 0)
        {
            var texture = Prepare(path);
            int width = texture.width / 4;
            int height = texture.height / 2;
            var frames = new SpriteMetaData[8];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Frame(prefix + i, new Rect(i % 4 * width + horizontalInset, (1 - i / 4) * height, width - 2 * horizontalInset, height));
            Save(path, frames);
        }

        public static void Assign(TutorialController controller)
        {
            var idle = AssetDatabase.LoadAllAssetsAtPath(IdlePath).OfType<Sprite>().ToArray();
            var walk = AssetDatabase.LoadAllAssetsAtPath(WalkPath).OfType<Sprite>().ToArray();
            controller.apprenticeIdle = idle.Single(s => s.name == "Idle");
            controller.apprenticePortrait = idle.Single(s => s.name == "Portrait");
            controller.apprenticeWalk = Enumerable.Range(0, 8).Select(i => walk.Single(s => s.name == "Walk" + i)).ToArray();
            var run = AssetDatabase.LoadAllAssetsAtPath(RunPath).OfType<Sprite>().ToArray();
            var depth = AssetDatabase.LoadAllAssetsAtPath(DepthPath).OfType<Sprite>().ToArray();
            controller.apprenticeRun = Enumerable.Range(0, 8).Select(i => run.Single(s => s.name == "Run" + i)).ToArray();
            controller.apprenticeWalkFront = Enumerable.Range(0, 4).Select(i => depth.Single(s => s.name == "Depth" + i)).ToArray();
            controller.apprenticeWalkBack = Enumerable.Range(4, 4).Select(i => depth.Single(s => s.name == "Depth" + i)).ToArray();
        }

        [MenuItem("Tutorial/Apply Updated Apprentice")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before updating the apprentice.");
            Import();
            var scene = SceneManager.GetSceneByPath(TutorialSceneBuilder.ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if (!wasLoaded) scene = EditorSceneManager.OpenScene(TutorialSceneBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var controller = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TutorialController>(true)).Single();
                Assign(controller);
                var serialized = new SerializedObject(controller);
                var player = (Image)serialized.FindProperty("player").objectReferenceValue;
                var portrait = (Image)serialized.FindProperty("leftPortrait").objectReferenceValue;
                player.sprite = controller.apprenticeIdle;
                player.rectTransform.sizeDelta = new Vector2(TutorialController.PlayerHeight * player.sprite.rect.width / player.sprite.rect.height, TutorialController.PlayerHeight);
                portrait.sprite = controller.apprenticePortrait;
                Verify(controller, player);
                EditorUtility.SetDirty(controller);
                EditorUtility.SetDirty(player);
                EditorUtility.SetDirty(player.rectTransform);
                EditorUtility.SetDirty(portrait);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("Apprentice updated: hat idle + hat portrait + 8 registered walk frames.");
            }
            finally { if (!wasLoaded) EditorSceneManager.CloseScene(scene, true); }
        }

        static void Verify(TutorialController controller, Image player)
        {
            if (controller.apprenticeWalk.Length != 8 || controller.apprenticeIdle == null || controller.apprenticePortrait == null)
                throw new InvalidOperationException("Incomplete apprentice sprites.");
            var type = typeof(TutorialController);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var phase = type.GetField("walkTime", flags);
            var facing = type.GetField("facingLeft", flags);
            var animate = type.GetMethod("AnimatePlayer", flags);
            var position = player.rectTransform.anchoredPosition;
            Vector2 size = Vector2.zero;
            for (int i = 0; i < 8; i++)
            {
                phase.SetValue(controller, 0f);
                facing.SetValue(controller, false);
                animate.Invoke(controller, new object[] { true, 240f * (i + .25f) / 8f });
                if (i == 0) size = player.rectTransform.sizeDelta;
                if (player.sprite != controller.apprenticeWalk[i] || player.rectTransform.sizeDelta != size ||
                    !Mathf.Approximately(player.rectTransform.anchoredPosition.x, position.x) ||
                    !Mathf.Approximately(player.rectTransform.anchoredPosition.y, position.y))
                    throw new InvalidOperationException("Walk registration or playback failed at frame " + i);
            }
            facing.SetValue(controller, true);
            animate.Invoke(controller, new object[] { true, 0f });
            if (player.rectTransform.localScale.x != -1) throw new InvalidOperationException("Left-facing flip failed.");
            animate.Invoke(controller, new object[] { false, 0f });
            if (player.sprite != controller.apprenticeIdle || player.rectTransform.localScale != Vector3.one)
                throw new InvalidOperationException("Hat idle transition failed.");
            player.rectTransform.anchoredPosition = position;
            Debug.Log("Apprentice verification passed: 8 frames, fixed size/baseline, left flip, hat idle transition.");
        }

        static Texture2D Prepare(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.isReadable = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static SpriteMetaData Frame(string name, Rect rect) => new SpriteMetaData {
            name = name, rect = rect, alignment = (int)SpriteAlignment.BottomCenter, pivot = new Vector2(.5f, 0)
        };

        static void Save(string path, SpriteMetaData[] frames)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var previous = provider.GetSpriteRects();
            var rects = frames.Select(frame => new SpriteRect {
                name = frame.name, rect = frame.rect, alignment = SpriteAlignment.BottomCenter,
                pivot = new Vector2(.5f, 0),
                spriteID = previous.FirstOrDefault(p => p.name == frame.name)?.spriteID ?? GUID.Generate()
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }

        static Rect Bounds(Texture2D texture, Rect cell)
        {
            var pixels = texture.GetPixels32();
            int minX = (int)cell.xMax, minY = (int)cell.yMax, maxX = -1, maxY = -1;
            for (int y = Mathf.CeilToInt(cell.yMin); y < Mathf.FloorToInt(cell.yMax); y++)
                for (int x = Mathf.CeilToInt(cell.xMin); x < Mathf.FloorToInt(cell.xMax); x++)
                    if (pixels[y * texture.width + x].a > 180)
                    {
                        minX = Math.Min(minX, x); minY = Math.Min(minY, y);
                        maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
                    }
            if (maxX < minX) throw new InvalidOperationException("Empty character cell: " + texture.name);
            return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
