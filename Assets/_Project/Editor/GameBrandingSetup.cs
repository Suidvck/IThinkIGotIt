using System;
using System.IO;
using ITGI.UI;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ITGI.Editor
{
    /// <summary>
    /// Strictly ADDITIVE v0.2.3 setup for Game Cover Art, App Icons (Default/Standalone/Android Legacy+Round+Adaptive),
    /// Splash Screen, and MainMenu_CoverArtCard without rebuilding any 3D scene geometry.
    /// </summary>
    public static class GameBrandingSetup
    {
        public const string BrandingFolder = "Assets/_Project/Art/UI/Branding";
        public const string CoverSquarePath = BrandingFolder + "/Cover_IThinkIGotIt_Square.png";
        public const string CoverSplashPath = BrandingFolder + "/Cover_Splash_16x9.png";
        public const string AppIconDefaultPath = BrandingFolder + "/AppIcon_Default.png";
        public const string AppIconAdaptiveBgPath = BrandingFolder + "/AppIcon_AndroidAdaptive_Bg.png";
        public const string AppIconAdaptiveFgPath = BrandingFolder + "/AppIcon_AndroidAdaptive_Fg.png";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";

        [MenuItem("ITGI/Branding/Apply Cover Art, App Icons & Splash Screen (Additive v0.2.3)")]
        public static void ApplyAllAdditive()
        {
            MobileControlsSetup.ConfigureMobileProjectSettings();
            ConfigureBrandingImporters();
            ConfigurePlayerIconsAndSplash();
            ApplyCoverArtToMainMenuScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[ITGI Branding v0.2.3] Completed additive Cover Art, App Icons, Splash Screen, and MainMenu setup.");
        }

        public static void ConfigureBrandingImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            string previewInAssets = Path.Combine(BrandingFolder, "branding_preview.png");
            if (File.Exists(previewInAssets))
            {
                throw new InvalidOperationException($"Unexpected preview image inside Assets: {previewInAssets}");
            }

            ConfigureSpriteImporter(CoverSquarePath, 1024);
            ConfigureSpriteImporter(CoverSplashPath, 2048);
            ConfigureIconImporter(AppIconDefaultPath);
            ConfigureIconImporter(AppIconAdaptiveBgPath);
            ConfigureIconImporter(AppIconAdaptiveFgPath);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void ConfigurePlayerIconsAndSplash()
        {
            Texture2D defaultIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconDefaultPath);
            Texture2D adaptiveBg = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAdaptiveBgPath);
            Texture2D adaptiveFg = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAdaptiveFgPath);
            Sprite splashSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoverSplashPath);

            if (defaultIcon == null || adaptiveBg == null || adaptiveFg == null || splashSprite == null)
            {
                throw new InvalidOperationException(
                    $"Failed to load branding assets (default={defaultIcon != null}, bg={adaptiveBg != null}, fg={adaptiveFg != null}, splash={splashSprite != null}).");
            }

            int unknownSlots = SetIconsForTarget(NamedBuildTarget.Unknown, defaultIcon);
            int standaloneSlots = SetIconsForTarget(NamedBuildTarget.Standalone, defaultIcon);
            int legacySlots = SetAndroidIconsSingleLayer(AndroidPlatformIconKind.Legacy, defaultIcon);
            int roundSlots = SetAndroidIconsSingleLayer(AndroidPlatformIconKind.Round, defaultIcon);
            int adaptiveSlots = SetAndroidAdaptiveIcons(adaptiveBg, adaptiveFg);

            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.background = splashSprite;
            PlayerSettings.SplashScreen.overlayOpacity = 0.35f;
            PlayerSettings.SplashScreen.blurBackgroundImage = false;

            AssetDatabase.SaveAssets();

            Debug.Log(
                $"[ITGI Branding v0.2.3] Configured Icons (Unknown={unknownSlots}, Standalone={standaloneSlots}, " +
                $"AndroidLegacy={legacySlots}, AndroidRound={roundSlots}, AndroidAdaptive={adaptiveSlots}) " +
                $"& SplashScreen (background={splashSprite.name}, overlayOpacity={PlayerSettings.SplashScreen.overlayOpacity:F2}, blur={PlayerSettings.SplashScreen.blurBackgroundImage}).");
        }

        public static void ApplyCoverArtToMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                throw new InvalidOperationException($"Failed to open {MainMenuScenePath}");
            }

            Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (canvas == null)
            {
                throw new InvalidOperationException("MainMenu_Canvas not found in MainMenu.unity.");
            }

            Sprite coverSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CoverSquarePath);
            if (coverSprite == null)
            {
                throw new InvalidOperationException($"Cover sprite not found at {CoverSquarePath}");
            }

            Transform existingCard = canvas.transform.Find("MainMenu_CoverArtCard");
            if (existingCard != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCard.gameObject);
            }

            GameObject coverCard = new GameObject("MainMenu_CoverArtCard");
            coverCard.transform.SetParent(canvas.transform, false);
            RectTransform cardRt = coverCard.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(1f, 0.5f);
            cardRt.anchorMax = new Vector2(1f, 0.5f);
            cardRt.pivot = new Vector2(1f, 0.5f);
            cardRt.anchoredPosition = new Vector2(-120f, 36f);
            cardRt.sizeDelta = new Vector2(840f, 840f);

            Image cardBg = coverCard.AddComponent<Image>();
            cardBg.raycastTarget = false;
            CleanRoundedSurface cardSurface = coverCard.AddComponent<CleanRoundedSurface>();
            cardSurface.SetStyle(CleanSurfaceKind.GlassPanel);

            // Subtle amber inner frame around the cover art (11px -> 14px yields a 3px amber rim)
            GameObject borderObj = new GameObject("CoverArtAmberBorder");
            borderObj.transform.SetParent(coverCard.transform, false);
            RectTransform borderRt = borderObj.AddComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = new Vector2(11f, 11f);
            borderRt.offsetMax = new Vector2(-11f, -11f);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = new Color32(245, 158, 11, 165);
            borderImg.raycastTarget = false;

            // Full uncropped square cover art inside 14px padding
            GameObject artObj = new GameObject("CoverArtImage");
            artObj.transform.SetParent(coverCard.transform, false);
            RectTransform artRt = artObj.AddComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = new Vector2(14f, 14f);
            artRt.offsetMax = new Vector2(-14f, -14f);
            Image artImg = artObj.AddComponent<Image>();
            artImg.sprite = coverSprite;
            artImg.color = Color.white;
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;

            Transform menuCardTr = canvas.transform.Find("MainMenu_Card");
            Transform muteBtnTr = canvas.transform.Find("MainMenu_MusicMuteBtn");
            if (menuCardTr != null)
            {
                coverCard.transform.SetSiblingIndex(menuCardTr.GetSiblingIndex() + 1);
            }
            if (muteBtnTr != null)
            {
                muteBtnTr.SetAsLastSibling();
            }

            VerifyMainMenuEssentialsExist();

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            Debug.Log($"[ITGI Branding v0.2.3] Updated MainMenu.unity additively with MainMenu_CoverArtCard (saved={saved}).");
        }

        private static void ConfigureSpriteImporter(string assetPath, int maxSize)
        {
            TextureImporter importer = LoadRequiredImporter(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = maxSize;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static void ConfigureIconImporter(string assetPath)
        {
            TextureImporter importer = LoadRequiredImporter(assetPath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.ClearPlatformTextureSettings("Android");
            importer.SaveAndReimport();
        }

        private static TextureImporter LoadRequiredImporter(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"TextureImporter not found at {assetPath}");
            }
            return importer;
        }

        private static int SetIconsForTarget(NamedBuildTarget target, Texture2D icon)
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Any);
            int count = sizes != null && sizes.Length > 0 ? sizes.Length : 1;
            Texture2D[] icons = new Texture2D[count];
            for (int i = 0; i < count; i++)
            {
                icons[i] = icon;
            }
            PlayerSettings.SetIcons(target, icons, IconKind.Any);
            return count;
        }

        private static int SetAndroidIconsSingleLayer(PlatformIconKind kind, Texture2D icon)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].SetTexture(icon, 0);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            return icons.Length;
        }

        private static int SetAndroidAdaptiveIcons(Texture2D bg, Texture2D fg)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            for (int i = 0; i < icons.Length; i++)
            {
                icons[i].SetTexture(bg, 0);
                icons[i].SetTexture(fg, 1);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, icons);
            return icons.Length;
        }

        private static void VerifyMainMenuEssentialsExist()
        {
            string[] required =
            {
                "MainMenu_Diorama",
                "ShowcaseStarterBuggy",
                "MainMenu_Card",
                "StartGameButton",
                "QuitButton",
                "MainMenu_MusicMuteBtn"
            };
            for (int i = 0; i < required.Length; i++)
            {
                if (GameObject.Find(required[i]) == null)
                {
                    throw new InvalidOperationException($"MainMenu essential object missing: {required[i]}");
                }
            }
        }
    }
}
