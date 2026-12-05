using System.Collections.Generic;
using ITGI.Core;
using ITGI.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ITGI.UI
{
    public enum CleanSurfaceKind
    {
        GlassPanel = 0,
        GlassCard = 1,
        GlassPill = 2,
        GlassElevated = 3,
        ButtonPrimary = 4,
        ButtonSecondary = 5,
        ButtonDanger = 6,
        ButtonSubtle = 7,
        AmberPill = 8,
        CrosshairDot = 9,
        StatusDot = 10
    }

    /// <summary>
    /// Centralized Clean Modern Minimal UI Theme (Dark Frosted Glass + Warm Amber Accent)
    /// with anti-aliased SDF 9-slice rounded sprites, smooth Hover/Pressed button ColorBlocks,
    /// Google Font Prompt asset paths, and Thai UI label helpers.
    /// </summary>
    public static class CleanUITheme
    {
        public const string PromptRegularPath = "Assets/_Project/Art/Fonts/Prompt-Regular.ttf";
        public const string PromptMediumPath = "Assets/_Project/Art/Fonts/Prompt-Medium.ttf";
        public const string PromptSemiBoldPath = "Assets/_Project/Art/Fonts/Prompt-SemiBold.ttf";
        public const string PromptBoldPath = "Assets/_Project/Art/Fonts/Prompt-Bold.ttf";

        // Clean Dark Frosted Glass + Warm Amber Accent Palette
        public static readonly Color GlassPanel = new Color32(20, 24, 31, 235);         // #14181FEB
        public static readonly Color GlassCard = new Color32(28, 34, 44, 242);          // #1C222CF2
        public static readonly Color GlassElevated = new Color32(36, 44, 56, 248);      // #242C38F8
        public static readonly Color GlassPill = new Color32(18, 22, 29, 228);          // #12161DE4
        public static readonly Color BackdropDim = new Color32(8, 11, 16, 186);         // #080B10BA
        public static readonly Color BorderSubtle = new Color32(255, 255, 255, 30);     // #FFFFFF1E
        public static readonly Color BorderAmber = new Color32(245, 158, 11, 128);      // #F59E0B80
        public static readonly Color HairlineDivider = new Color32(255, 255, 255, 26);  // #FFFFFF1A

        public static readonly Color AmberPrimary = new Color32(245, 158, 11, 255);     // #F59E0B
        public static readonly Color AmberHover = new Color32(251, 191, 36, 255);       // #FBBF24
        public static readonly Color AmberPressed = new Color32(217, 119, 6, 255);      // #D97706
        public static readonly Color AmberDisabled = new Color32(100, 74, 34, 190);

        public static readonly Color ButtonSecondary = new Color32(40, 48, 61, 255);        // #28303D
        public static readonly Color ButtonSecondaryHover = new Color32(54, 65, 82, 255);   // #364152
        public static readonly Color ButtonSecondaryPressed = new Color32(30, 36, 46, 255); // #1E242E
        public static readonly Color ButtonSecondaryDisabled = new Color32(34, 40, 50, 165);

        public static readonly Color ButtonSubtle = new Color32(28, 34, 44, 210);
        public static readonly Color ButtonSubtleHover = new Color32(42, 51, 66, 235);
        public static readonly Color ButtonSubtlePressed = new Color32(22, 27, 35, 235);

        public static readonly Color DangerRed = new Color32(220, 38, 38, 255);         // #DC2626
        public static readonly Color DangerRedHover = new Color32(239, 68, 68, 255);    // #EF4444
        public static readonly Color DangerRedPressed = new Color32(185, 28, 28, 255);  // #B91C1C
        public static readonly Color DangerRedDisabled = new Color32(115, 34, 34, 175);

        public static readonly Color SuccessEmerald = new Color32(16, 185, 129, 255);   // #10B981
        public static readonly Color TextPrimary = new Color32(248, 250, 252, 255);     // #F8FAFC
        public static readonly Color TextSecondary = new Color32(148, 163, 184, 255);   // #94A3B8
        public static readonly Color TextMuted = new Color32(100, 116, 139, 255);       // #64748B
        public static readonly Color TextOnAmber = new Color32(17, 24, 39, 255);        // #111827
        public static readonly Color TextDanger = new Color32(252, 165, 165, 255);      // #FCA5A5
        public static readonly Color TextAmber = new Color32(251, 191, 36, 255);        // #FBBF24

        private static readonly Dictionary<CleanSurfaceKind, Sprite> SpriteCache = new Dictionary<CleanSurfaceKind, Sprite>();

        public static Sprite GetSprite(CleanSurfaceKind kind)
        {
            if (SpriteCache.TryGetValue(kind, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite created = CreateSpriteForKind(kind);
            SpriteCache[kind] = created;
            return created;
        }

        public static void ApplyToImage(Image img, CleanSurfaceKind kind)
        {
            if (img == null)
            {
                return;
            }

            img.sprite = GetSprite(kind);
            switch (kind)
            {
                case CleanSurfaceKind.CrosshairDot:
                case CleanSurfaceKind.StatusDot:
                    img.type = Image.Type.Simple;
                    img.color = Color.white;
                    break;
                case CleanSurfaceKind.GlassPanel:
                case CleanSurfaceKind.GlassCard:
                case CleanSurfaceKind.GlassPill:
                case CleanSurfaceKind.GlassElevated:
                case CleanSurfaceKind.AmberPill:
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1f;
                    img.color = Color.white;
                    break;
                default:
                    // Buttons use a white anti-aliased rounded sprite tinted cleanly by Button ColorBlock
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 1f;
                    img.color = Color.white;
                    break;
            }
        }

        public static void ApplyButtonColors(Button btn, CleanSurfaceKind kind)
        {
            if (btn == null)
            {
                return;
            }

            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;

            switch (kind)
            {
                case CleanSurfaceKind.ButtonPrimary:
                    cb.normalColor = AmberPrimary;
                    cb.highlightedColor = AmberHover;
                    cb.pressedColor = AmberPressed;
                    cb.selectedColor = AmberPrimary;
                    cb.disabledColor = AmberDisabled;
                    break;

                case CleanSurfaceKind.ButtonDanger:
                    cb.normalColor = DangerRed;
                    cb.highlightedColor = DangerRedHover;
                    cb.pressedColor = DangerRedPressed;
                    cb.selectedColor = DangerRed;
                    cb.disabledColor = DangerRedDisabled;
                    break;

                case CleanSurfaceKind.ButtonSubtle:
                    cb.normalColor = ButtonSubtle;
                    cb.highlightedColor = ButtonSubtleHover;
                    cb.pressedColor = ButtonSubtlePressed;
                    cb.selectedColor = ButtonSubtle;
                    cb.disabledColor = ButtonSecondaryDisabled;
                    break;

                case CleanSurfaceKind.ButtonSecondary:
                default:
                    cb.normalColor = ButtonSecondary;
                    cb.highlightedColor = ButtonSecondaryHover;
                    cb.pressedColor = ButtonSecondaryPressed;
                    cb.selectedColor = ButtonSecondary;
                    cb.disabledColor = ButtonSecondaryDisabled;
                    break;
            }

            btn.colors = cb;
            if (btn.targetGraphic != null)
            {
                btn.targetGraphic.CrossFadeColor(btn.interactable ? cb.normalColor : cb.disabledColor, 0f, true, true);
            }
        }

        public static string LocalizeBindingName(string bindingName)
        {
            switch (bindingName)
            {
                case InputBindings.Throttle: return "คันเร่ง";
                case InputBindings.Steer: return "เลี้ยว";
                case InputBindings.Brake: return "เบรก";
                case InputBindings.Action1: return "แอคชัน 1";
                case InputBindings.Action2: return "แอคชัน 2";
                case InputBindings.Winch: return "รอกกว้าน";
                case InputBindings.Horn: return "แตร";
                case InputBindings.Lights: return "ไฟหน้า";
                case InputBindings.Toggle: return "สวิตช์";
                default: return bindingName ?? string.Empty;
            }
        }

        public static string LocalizeContractArchetype(ContractArchetype archetype)
        {
            switch (archetype)
            {
                case ContractArchetype.GoalBased: return "เป้าหมาย";
                case ContractArchetype.SpecificationBased: return "สเปกเฉพาะ";
                case ContractArchetype.SituationBased: return "สถานการณ์";
                default: return "ทั่วไป";
            }
        }

        private static Sprite CreateSpriteForKind(CleanSurfaceKind kind)
        {
            switch (kind)
            {
                case CleanSurfaceKind.GlassPanel:
                    return BuildRoundedBoxSprite(96, 18f, 1.5f, GlassPanel, BorderSubtle, 24f);
                case CleanSurfaceKind.GlassCard:
                    return BuildRoundedBoxSprite(80, 12f, 1.35f, GlassCard, BorderSubtle, 18f);
                case CleanSurfaceKind.GlassElevated:
                    return BuildRoundedBoxSprite(80, 12f, 1.35f, GlassElevated, BorderSubtle, 18f);
                case CleanSurfaceKind.GlassPill:
                    return BuildRoundedBoxSprite(64, 24f, 1.4f, GlassPill, BorderSubtle, 28f);
                case CleanSurfaceKind.AmberPill:
                    return BuildRoundedBoxSprite(64, 24f, 1.4f, AmberPrimary, BorderAmber, 28f);
                case CleanSurfaceKind.ButtonPrimary:
                case CleanSurfaceKind.ButtonSecondary:
                case CleanSurfaceKind.ButtonDanger:
                case CleanSurfaceKind.ButtonSubtle:
                    return BuildRoundedBoxSprite(72, 11f, 1.25f, Color.white, new Color(1f, 1f, 1f, 0.22f), 18f);
                case CleanSurfaceKind.CrosshairDot:
                    return BuildCrosshairDotSprite(32);
                case CleanSurfaceKind.StatusDot:
                    return BuildCircleSprite(32);
                default:
                    return BuildRoundedBoxSprite(72, 12f, 1.25f, GlassCard, BorderSubtle, 18f);
            }
        }

        private static Sprite BuildRoundedBoxSprite(
            int size,
            float radius,
            float borderWidth,
            Color fillColor,
            Color borderColor,
            float sliceBorder)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float innerHalf = half - 1.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - half;
                    float py = (y + 0.5f) - half;
                    float dist = SignedDistanceRoundedBox(px, py, innerHalf - radius, innerHalf - radius, radius);

                    // Smooth 1px outer anti-aliasing
                    float outerMask = Mathf.Clamp01(0.5f - dist);
                    if (outerMask <= 0.001f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Crisp subtle 1-2px inner glass border
                    float borderT = borderWidth > 0.01f
                        ? Mathf.Clamp01(1f - Mathf.Clamp01(-(dist + borderWidth)))
                        : 0f;

                    Color col = CompositeOver(fillColor, new Color(borderColor.r, borderColor.g, borderColor.b, borderColor.a * borderT));
                    col.a *= outerMask;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect,
                new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder));
        }

        private static Sprite BuildCrosshairDotSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float outerRadius = half - 1.5f;
            float innerRadius = half - 5.0f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerAlpha = Mathf.Clamp01(outerRadius - d + 0.5f);
                    float innerMask = Mathf.Clamp01(innerRadius - d + 0.5f);

                    Color halo = new Color(0.05f, 0.07f, 0.10f, 0.72f);
                    Color core = Color.white;
                    Color c = Color.Lerp(halo, core, innerMask);
                    c.a = Mathf.Lerp(halo.a, 1f, innerMask) * outerAlpha;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float radius = half - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - half;
                    float dy = (y + 0.5f) - half;
                    float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SignedDistanceRoundedBox(float px, float py, float bx, float by, float r)
        {
            float qx = Mathf.Abs(px) - bx;
            float qy = Mathf.Abs(py) - by;
            float outLen = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inDist = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outLen + inDist - r;
        }

        private static Color CompositeOver(Color baseCol, Color overCol)
        {
            float outA = overCol.a + baseCol.a * (1f - overCol.a);
            if (outA <= 0.0001f) return Color.clear;
            float r = (overCol.r * overCol.a + baseCol.r * baseCol.a * (1f - overCol.a)) / outA;
            float g = (overCol.g * overCol.a + baseCol.g * baseCol.a * (1f - overCol.a)) / outA;
            float b = (overCol.b * overCol.a + baseCol.b * baseCol.a * (1f - overCol.a)) / outA;
            return new Color(r, g, b, outA);
        }
    }
}
