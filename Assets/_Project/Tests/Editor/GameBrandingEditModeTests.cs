using System.IO;
using ITGI.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Tests.Editor
{
    public class GameBrandingEditModeTests
    {
        private const string BrandingFolder = "Assets/_Project/Art/UI/Branding";
        private const string CoverSquarePath = BrandingFolder + "/Cover_IThinkIGotIt_Square.png";
        private const string CoverSplashPath = BrandingFolder + "/Cover_Splash_16x9.png";
        private const string AppIconDefaultPath = BrandingFolder + "/AppIcon_Default.png";
        private const string AppIconAdaptiveBgPath = BrandingFolder + "/AppIcon_AndroidAdaptive_Bg.png";
        private const string AppIconAdaptiveFgPath = BrandingFolder + "/AppIcon_AndroidAdaptive_Fg.png";

        [Test]
        public void BrandingAssets_ImportedWithExactSettings_AndNoPreviewInAssets()
        {
            Assert.IsFalse(
                File.Exists("Assets/_Project/Art/UI/Branding/branding_preview.png"),
                "branding_preview.png must NOT be copied into Assets/.");

            string[] requiredAssets =
            {
                CoverSquarePath,
                CoverSplashPath,
                AppIconDefaultPath,
                AppIconAdaptiveBgPath,
                AppIconAdaptiveFgPath
            };
            for (int i = 0; i < requiredAssets.Length; i++)
            {
                Assert.IsTrue(File.Exists(requiredAssets[i]), $"Missing branding asset: {requiredAssets[i]}");
            }

            AssertSpriteImporter(CoverSquarePath, 1024);
            AssertSpriteImporter(CoverSplashPath, 2048);
            AssertIconImporter(AppIconDefaultPath);
            AssertIconImporter(AppIconAdaptiveBgPath);
            AssertIconImporter(AppIconAdaptiveFgPath);
        }

        [Test]
        public void PlayerSettings_IconsAndSplashScreen_ConfiguredForDefaultStandaloneAndAndroid()
        {
            Texture2D expectedDefault = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconDefaultPath);
            Texture2D expectedBg = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAdaptiveBgPath);
            Texture2D expectedFg = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAdaptiveFgPath);
            Sprite expectedSplash = AssetDatabase.LoadAssetAtPath<Sprite>(CoverSplashPath);

            Assert.IsNotNull(expectedDefault);
            Assert.IsNotNull(expectedBg);
            Assert.IsNotNull(expectedFg);
            Assert.IsNotNull(expectedSplash);

            Texture2D[] unknownIcons = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            Assert.IsNotNull(unknownIcons);
            Assert.IsNotEmpty(unknownIcons, "Default (Unknown) icons must be configured.");
            for (int i = 0; i < unknownIcons.Length; i++)
            {
                Assert.AreEqual(expectedDefault, unknownIcons[i], $"Default icon slot {i} mismatch.");
            }

            Texture2D[] standaloneIcons = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Any);
            Assert.IsNotNull(standaloneIcons);
            Assert.IsNotEmpty(standaloneIcons, "Standalone icons must be configured.");
            for (int i = 0; i < standaloneIcons.Length; i++)
            {
                Assert.AreEqual(expectedDefault, standaloneIcons[i], $"Standalone icon slot {i} mismatch.");
            }

            PlatformIcon[] legacyIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Legacy);
            Assert.IsNotEmpty(legacyIcons, "Android Legacy icons must exist.");
            for (int i = 0; i < legacyIcons.Length; i++)
            {
                Assert.AreEqual(expectedDefault, legacyIcons[i].GetTexture(0), $"Android Legacy icon slot {i} mismatch.");
            }

            PlatformIcon[] roundIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Round);
            Assert.IsNotEmpty(roundIcons, "Android Round icons must exist.");
            for (int i = 0; i < roundIcons.Length; i++)
            {
                Assert.AreEqual(expectedDefault, roundIcons[i].GetTexture(0), $"Android Round icon slot {i} mismatch.");
            }

            PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            Assert.IsNotEmpty(adaptiveIcons, "Android Adaptive icons must exist.");
            for (int i = 0; i < adaptiveIcons.Length; i++)
            {
                Assert.AreEqual(expectedBg, adaptiveIcons[i].GetTexture(0), $"Android Adaptive BG slot {i} mismatch.");
                Assert.AreEqual(expectedFg, adaptiveIcons[i].GetTexture(1), $"Android Adaptive FG slot {i} mismatch.");
            }

            Assert.IsTrue(PlayerSettings.SplashScreen.show, "Splash screen must be enabled.");
            Assert.AreEqual(expectedSplash, PlayerSettings.SplashScreen.background, "Splash screen background must be Cover_Splash_16x9.");
            Assert.LessOrEqual(PlayerSettings.SplashScreen.overlayOpacity, 0.55f);
            Assert.GreaterOrEqual(PlayerSettings.SplashScreen.overlayOpacity, 0.30f);
        }

        [Test]
        public void MainMenu_CoverArtCard_DisplaysCoverWithoutOverlap_AndSandboxHasNoCityRoof2()
        {
            Scene mainMenu = EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity", OpenSceneMode.Single);
            Assert.IsTrue(mainMenu.IsValid());

            Assert.IsNotNull(GameObject.Find("MainMenu_Diorama"));
            Assert.IsNotNull(GameObject.Find("ShowcaseStarterBuggy"));
            Assert.IsNotNull(GameObject.Find("StartGameButton"));
            Assert.IsNotNull(GameObject.Find("QuitButton"));

            RectTransform menuCardRt = GameObject.Find("MainMenu_Card")?.GetComponent<RectTransform>();
            RectTransform muteBtnRt = GameObject.Find("MainMenu_MusicMuteBtn")?.GetComponent<RectTransform>();
            RectTransform coverCardRt = GameObject.Find("MainMenu_CoverArtCard")?.GetComponent<RectTransform>();

            Assert.IsNotNull(menuCardRt);
            Assert.IsNotNull(muteBtnRt);
            Assert.IsNotNull(coverCardRt, "MainMenu_CoverArtCard must exist on MainMenu_Canvas.");

            CleanRoundedSurface coverSurface = coverCardRt.GetComponent<CleanRoundedSurface>();
            Assert.IsNotNull(coverSurface);
            Assert.AreEqual(CleanSurfaceKind.GlassPanel, coverSurface.SurfaceKind);
            Assert.AreEqual(new Vector2(1f, 0.5f), coverCardRt.anchorMin);
            Assert.AreEqual(new Vector2(1f, 0.5f), coverCardRt.anchorMax);
            Assert.AreEqual(new Vector2(1f, 0.5f), coverCardRt.pivot);
            Assert.AreEqual(-120f, coverCardRt.anchoredPosition.x, 0.5f);
            Assert.AreEqual(36f, coverCardRt.anchoredPosition.y, 0.5f);
            Assert.AreEqual(840f, coverCardRt.sizeDelta.x, 0.5f);
            Assert.AreEqual(840f, coverCardRt.sizeDelta.y, 0.5f);

            Image borderImg = coverCardRt.Find("CoverArtAmberBorder")?.GetComponent<Image>();
            Assert.IsNotNull(borderImg, "CoverArtAmberBorder child must exist.");
            Assert.IsFalse(borderImg.raycastTarget);

            Transform artTr = coverCardRt.Find("CoverArtImage");
            Assert.IsNotNull(artTr, "CoverArtImage child must exist.");
            RectTransform artRt = artTr.GetComponent<RectTransform>();
            Assert.AreEqual(14f, artRt.offsetMin.x, 0.5f);
            Assert.AreEqual(14f, artRt.offsetMin.y, 0.5f);
            Assert.AreEqual(-14f, artRt.offsetMax.x, 0.5f);
            Assert.AreEqual(-14f, artRt.offsetMax.y, 0.5f);

            Image artImg = artTr.GetComponent<Image>();
            Sprite expectedCover = AssetDatabase.LoadAssetAtPath<Sprite>(CoverSquarePath);
            Assert.IsNotNull(artImg);
            Assert.AreEqual(expectedCover, artImg.sprite, "CoverArtImage must display Cover_IThinkIGotIt_Square.");
            Assert.IsTrue(artImg.preserveAspect, "CoverArtImage must preserveAspect.");
            Assert.IsFalse(artImg.raycastTarget, "CoverArtImage must not block raycasts.");

            Rect coverRect = GetScreenRect1920x1080(coverCardRt);
            Rect menuRect = GetScreenRect1920x1080(menuCardRt);
            Rect muteRect = GetScreenRect1920x1080(muteBtnRt);

            Assert.GreaterOrEqual(coverRect.xMin, 0f);
            Assert.LessOrEqual(coverRect.xMax, 1920f);
            Assert.GreaterOrEqual(coverRect.yMin, 0f);
            Assert.LessOrEqual(coverRect.yMax, 1080f);
            AssertNoOverlap(coverRect, menuRect, "MainMenu_CoverArtCard vs MainMenu_Card");
            AssertNoOverlap(coverRect, muteRect, "MainMenu_CoverArtCard vs MainMenu_MusicMuteBtn");

            Text[] texts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(texts.Length, 0);
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.IsNotNull(texts[i].font);
                Assert.IsTrue(texts[i].font.name.StartsWith("Prompt"),
                    $"Text '{texts[i].name}' in MainMenu.unity must use Prompt font.");
            }

            Scene sandbox = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Vehicle_Sandbox.unity", OpenSceneMode.Single);
            Assert.IsTrue(sandbox.IsValid());

            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Assert.AreNotEqual("StageV3_CityRoof_2", allTransforms[i].name,
                    "StageV3_CityRoof_2 must remain deleted in Vehicle_Sandbox.unity.");
            }

            MeshRenderer[] mrs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int shadowCasters = 0;
            for (int i = 0; i < mrs.Length; i++)
            {
                if (mrs[i].shadowCastingMode != ShadowCastingMode.Off) shadowCasters++;
            }
            Assert.LessOrEqual(shadowCasters, 120);
        }

        private static void AssertSpriteImporter(string assetPath, int expectedMaxSize)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            Assert.IsNotNull(importer, $"Missing importer at {assetPath}");
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
            Assert.IsTrue(importer.sRGBTexture);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale);
            Assert.AreEqual(expectedMaxSize, importer.maxTextureSize);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Sprite>(assetPath));
        }

        private static void AssertIconImporter(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            Assert.IsNotNull(importer, $"Missing importer at {assetPath}");
            Assert.AreEqual(TextureImporterType.Default, importer.textureType);
            Assert.IsTrue(importer.sRGBTexture);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale);
            Assert.AreEqual(1024, importer.maxTextureSize);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath));
        }

        private static Rect GetScreenRect1920x1080(RectTransform rt)
        {
            Canvas rootCanvas = rt.GetComponentInParent<Canvas>().rootCanvas;
            RectTransform rootRt = rootCanvas.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(1920f, 1080f);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rootRt);

            Vector3[] corners = new Vector3[4];
            rt.GetLocalCorners(corners);
            Vector3 minLocal = rootRt.InverseTransformPoint(rt.TransformPoint(corners[0]));
            Vector3 maxLocal = rootRt.InverseTransformPoint(rt.TransformPoint(corners[2]));
            Vector2 originShift = -rootRt.rect.min;
            return new Rect(
                minLocal.x + originShift.x,
                minLocal.y + originShift.y,
                maxLocal.x - minLocal.x,
                maxLocal.y - minLocal.y);
        }

        private static void AssertNoOverlap(Rect a, Rect b, string label)
        {
            float overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            Assert.IsFalse(overlapX > 1f && overlapY > 1f,
                $"Overlap detected for {label}: A={a}, B={b}, overlap=({overlapX:F1}, {overlapY:F1})");
        }
    }
}
