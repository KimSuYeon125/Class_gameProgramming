using UnityEngine;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        Sprite battleRoundedSprite, battleRimSprite, battleRoundSprite;
        Sprite battleStarSprite, battleTrailSprite, battleGaugeSprite, battleAttackIcon, battleItemIcon;
        RectTransform battleStar;
        CanvasGroup battleStarOpacity;
        RectTransform battleLayout;
        RectTransform battleKeys;
        RawImage battlePaperArtwork;
        RectTransform battleScreenBorder;
        Material bossPaperMaterial;

        void BuildBattleUi()
        {
            Transform canvas = fade.GetComponentInParent<Canvas>().transform;
            battleRoot = Panel("Full-screen battle", canvas, Vector2.zero, Vector2.zero, new Color(.94f, .96f, .99f));
            battleRoot.anchorMin = Vector2.zero;
            battleRoot.anchorMax = Vector2.one;
            battleRoot.offsetMin = battleRoot.offsetMax = Vector2.zero;
            var paperTexture = Resources.Load<Texture2D>("BattleWatercolor");
            if (paperTexture != null) battlePaperArtwork = Raw("Iridescent watercolor paper", battleRoot, paperTexture);
            else
            {
                var backdrop = new GameObject("Watercolor wash", typeof(RectTransform), typeof(BattlePaper)).GetComponent<BattlePaper>();
                backdrop.transform.SetParent(battleRoot, false);
                SetIntroBounds(backdrop.rectTransform, Vector2.zero, Vector2.one);
                backdrop.raycastTarget = false;
            }

            battleLayout = new GameObject("Battle 1920 x 1080", typeof(RectTransform)).GetComponent<RectTransform>();
            battleLayout.SetParent(battleRoot, false);
            battleLayout.sizeDelta = new Vector2(1920, 1080);
            battleRoundedSprite = MakeBattleShape(72, 22, true);
            battleRimSprite = MakeBattleShape(72, 22, true, true);
            battleRoundSprite = MakeBattleShape(48, 24, false);
            battleStarSprite = MakeDodgeStar();
            battleTrailSprite = MakeRiftTrail();
            battleGaugeSprite = MakeGaugeFill();
            battleAttackIcon = MakeCommandIcon(false);
            battleItemIcon = MakeCommandIcon(true);
            battleScreenBorder = BattleFrame("Screen border", battleLayout, Vector2.zero,
                new Vector2(1890, 1050), new Color(.80f, .80f, 1f), Color.clear);
            foreach (float side in new[] { -1f, 1f })
            foreach (float height in new[] { -1f, 1f })
                Label("Border glint", battleScreenBorder, "✦", new Vector2(side * 914, height * 494), new Vector2(44, 46), 29,
                    new Color(.52f, .43f, .69f));
            var titlePlate = BattleFrame("Turn plaque", battleLayout, new Vector2(0, 468), new Vector2(530, 100),
                new Color(.83f, .79f, 1f), new Color(.98f, .96f, 1f, .89f));
            BattleJewel(titlePlate, new Vector2(-254, 0), 31);
            BattleJewel(titlePlate, new Vector2(254, 0), 31);
            battleTitle = Label("Turn", titlePlate, "", Vector2.zero, new Vector2(476, 80), 53, BattleInk);
            var timerPlate = BattleFrame("Time plaque", battleLayout, new Vector2(498, 468), new Vector2(202, 70),
                new Color(.57f, .65f, .81f), new Color(.96f, .94f, .99f));
            battleTimer = Label("Countdown", timerPlate, "", Vector2.zero, new Vector2(145, 58), 31, BattleInk);

            battleEnemy = Picture("Encounter monster", battleLayout, null, new Vector2(0, 167), new Vector2(320, 220), true);
            battleEnemyHp = Label("Monster HP", battleLayout, "", new Vector2(0, 145), new Vector2(445, 40), 24, BattleInk);
            battleEnemyFill = BattleGauge(battleLayout, new Vector2(0, 110), 274);

            Vector2 fieldSize = FieldHalf * 2 + Vector2.one * 12;
            var fieldArtwork = Resources.Load<Texture2D>("BattleActionPanel");
            if (fieldArtwork != null)
            {
                battleField = Panel("Action field", battleLayout, new Vector2(0, -109), fieldSize, Color.clear);
                battleField.GetComponent<Image>().raycastTarget = false;
                Raw("Painted ivory frame", battleField, fieldArtwork);
            }
            else
            {
                battleField = BattleFrame("Action field", battleLayout, new Vector2(0, -109), fieldSize,
                    new Color(.70f, .72f, 1f), Ivory);
                BattleJewel(battleField, new Vector2(0, fieldSize.y * .5f), 39);
                BattleJewel(battleField, new Vector2(0, -fieldSize.y * .5f), 39);
            }
            battleFormula = Label("Equation", battleField, "", new Vector2(0, 88), new Vector2(1390, 136), 86, BattleInk);
            battleFormula.resizeTextForBestFit = true;
            battleFormula.resizeTextMinSize = 46;
            battleFormula.resizeTextMaxSize = 86;
            battleFormula.horizontalOverflow = HorizontalWrapMode.Overflow;
            for (int i = 0; i < battleBubbles.Length; i++)
            {
                int index = i;
                Button bubble = Button("Number bubble " + (i + 1), battleField, "", new Vector2((i - 1) * 428, -72), new Vector2(185, 185));
                var label = bubble.GetComponentInChildren<Text>();
                label.color = BattleInk;
                label.fontSize = 57;
                bubble.onClick.AddListener(() => ResolveBattleAnswer(battleQuestion.Options[index]));
                battleBubbles[i] = bubble;
            }

            dodgeField = Panel("Dodge area", battleField, Vector2.zero, FieldHalf * 2, Color.clear);
            dodgeField.GetComponent<Image>().raycastTarget = false;
            dodgeField.gameObject.AddComponent<RectMask2D>();
            battleStar = Picture("Player star", dodgeField, battleStarSprite, Vector2.zero, new Vector2(56, 56), false).rectTransform;
            battleStarOpacity = battleStar.gameObject.AddComponent<CanvasGroup>();
            battleStarOpacity.blocksRaycasts = false;

            battleMessage = Label("Turn feedback", battleLayout, "", new Vector2(0, -343), new Vector2(1180, 58), 27, BattleInk);
            var arrowKeys = Panel("Dodge direction keys", battleLayout, new Vector2(0, -344), new Vector2(360, 65), Color.clear);
            arrowKeys.GetComponent<Image>().raycastTarget = false;
            string[] arrows = { "←", "↑", "↓", "→" };
            for (int i = 0; i < arrows.Length; i++)
            {
                var key = BattleFrame("Direction key", arrowKeys, new Vector2((i - 1.5f) * 86, 0),
                    new Vector2(72, 60), new Color(.62f, .57f, .83f), new Color(.95f, .95f, 1f));
                Label("Arrow", key, arrows[i], Vector2.zero, new Vector2(60, 56), 35, BattleInk);
            }
            battleKeys = arrowKeys;
            battlePotion = BattleButton("Potion", battleField, "회복 물약", new Vector2(0, 35), new Vector2(430, 94), false, UseBattlePotion);
            battleBack = BattleButton("Back", battleField, "돌아가기", new Vector2(0, -82), new Vector2(230, 69), false, ShowBattleMenu);
            battleContinue = BattleButton("Result action", battleField, "계속", Vector2.zero, new Vector2(290, 88), true, ContinueBattleResult);

            var hud = BattleFrame("Player HUD", battleLayout, new Vector2(0, -436), new Vector2(1710, 132),
                new Color(.83f, .79f, 1f), new Color(.95f, .95f, 1f, .90f));
            BattleJewel(hud, new Vector2(45, 0), 40);
            battleHeroHp = Label("Player HP", hud, "", new Vector2(-674, 0), new Vector2(230, 65), 31, BattleInk);
            battleHeroFill = BattleGauge(hud, new Vector2(-340, 0), 438);
            battleAttack = BattleButton("Attack", hud, "공격", new Vector2(272, 0), new Vector2(273, 76), true,
                StartBattleQuestion, battleAttackIcon);
            battleItems = BattleButton("Items", hud, "아이템", new Vector2(588, 0), new Vector2(273, 76), false,
                OpenBattleItems, battleItemIcon);
            battleRoot.SetAsLastSibling();
            FitBattleLayout();
        }

        void SetBattleBackdrop(bool erven, bool chaos)
        {
            battleScreenBorder.gameObject.SetActive(!erven && !chaos);
            if (battlePaperArtwork != null)
            {
                if (erven || chaos)
                {
                    bossPaperMaterial ??= new Material(Resources.Load<Shader>("BossBattlePaper"));
                    bossPaperMaterial.SetFloat("_Chaos", chaos ? 1f : 0f);
                    battlePaperArtwork.material = bossPaperMaterial;
                }
                else battlePaperArtwork.material = null;
            }

            Color caption = chaos ? new Color(1f, .90f, .91f) :
                erven ? new Color(1f, .94f, 1f) : BattleInk;
            battleEnemyHp.color = caption;
            battleMessage.color = caption;
        }

        void BattleJewel(Transform parent, Vector2 position, int size)
        {
            var jewel = Label("Pearlescent ornament", parent, "✦", position,
                new Vector2(size * 1.35f, size * 1.45f), size, new Color(.43f, .34f, .72f));
            var outline = jewel.GetComponent<Outline>();
            outline.effectColor = new Color(.84f, .96f, 1f);
            outline.effectDistance = new Vector2(2, -2);
        }

        CanvasGroup BattleLaneWarning(Vector2 position, Vector2 size, bool vertical, Color? hue = null)
        {
            Color edge = hue ?? new Color(.58f, .27f, .81f);
            Color wash = Color.Lerp(edge, Color.white, .22f);
            wash.a = .24f;
            if (!GuardBattle && pooledLaneWarnings.Count > 0)
            {
                var cached = pooledLaneWarnings.Pop();
                var cachedRect = cached.GetComponent<RectTransform>();
                cachedRect.anchoredPosition = position;
                cachedRect.sizeDelta = size;
                cachedRect.gameObject.SetActive(true);
                cached.alpha = 1f;
                cached.GetComponent<Image>().color = wash;
                Vector2 cachedOffset = vertical ? new Vector2(size.x * .5f - 2, 0) : new Vector2(0, size.y * .5f - 2);
                Vector2 cachedLine = vertical ? new Vector2(3, size.y) : new Vector2(size.x, 3);
                var first = cachedRect.GetChild(0).GetComponent<RectTransform>();
                var second = cachedRect.GetChild(1).GetComponent<RectTransform>();
                first.anchoredPosition = cachedOffset;
                first.sizeDelta = cachedLine;
                second.anchoredPosition = -cachedOffset;
                second.sizeDelta = cachedLine;
                first.GetComponent<Image>().color = edge;
                second.GetComponent<Image>().color = edge;
                return cached;
            }
            var lane = Panel("Telegraphed lane", dodgeField, position, size, wash);
            lane.GetComponent<Image>().raycastTarget = false;
            var opacity = lane.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = false;
            Vector2 offset = vertical ? new Vector2(size.x * .5f - 2, 0) : new Vector2(0, size.y * .5f - 2);
            Vector2 line = vertical ? new Vector2(3, size.y) : new Vector2(size.x, 3);
            edge.a = .67f;
            Panel("Warning boundary", lane, offset, line, edge).GetComponent<Image>().raycastTarget = false;
            Panel("Warning boundary", lane, -offset, line, edge).GetComponent<Image>().raycastTarget = false;
            return opacity;
        }

        readonly Sprite[] guardProjectileArt = new Sprite[5];
        Sprite guardSealArt;

        Sprite GetGuardSealArt() => guardSealArt ??= PaintBattleSprite(128, 128, uv =>
        {
            Vector2 p = (uv - Vector2.one * .5f) * 2f;
            float radius = p.magnitude;
            float angle = Mathf.Atan2(p.y, p.x);
            float rings = Mathf.Min(Mathf.Abs(radius - .92f), Mathf.Abs(radius - .73f), Mathf.Abs(radius - .57f));
            float spokes = Mathf.Abs(Mathf.Sin(angle * 8f));
            float diamond = Mathf.Abs(Mathf.Abs(p.x) + Mathf.Abs(p.y) - .36f);
            float ink = Mathf.Clamp01((.027f - Mathf.Min(rings, diamond)) * 66f);
            float marks = radius > .76f && radius < .89f ? Mathf.Clamp01((.3f - spokes) * 5f) : 0f;
            float wash = radius < .91f ? .22f + .05f * Mathf.Sin(p.x * 29f + p.y * 41f) : 0f;
            return new Color(1f, 1f, 1f, Mathf.Max(ink, marks, wash));
        });

        Sprite GetGuardProjectileArt(GuardPattern pattern)
        {
            int index = (int)pattern;
            if (guardProjectileArt[index] != null) return guardProjectileArt[index];
            return guardProjectileArt[index] = PaintBattleSprite(96, 64, uv =>
            {
                Vector2 p = (uv - Vector2.one * .5f) * 2f;
                float edge;
                switch (pattern)
                {
                    case GuardPattern.Sweep:
                        float outside = .98f - (p * new Vector2(.83f, 1f)).magnitude;
                        float inside = (new Vector2(p.x + .43f, p.y) * new Vector2(.92f, 1.18f)).magnitude - .76f;
                        edge = Mathf.Min(outside, inside);
                        break;
                    case GuardPattern.Rain:
                        float crystalX = Mathf.Abs(Mathf.Repeat((p.x + 1f) * 1.5f, 1f) - .5f);
                        edge = Mathf.Min(.96f - Mathf.Abs(p.y), .45f - crystalX - Mathf.Abs(p.y + .13f) * .37f);
                        break;
                    case GuardPattern.Cross:
                        Vector2 q = new Vector2(p.x + p.y, p.x - p.y);
                        edge = Mathf.Min(.98f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)),
                            .24f - Mathf.Min(Mathf.Abs(q.x), Mathf.Abs(q.y)));
                        break;
                    default:
                        float width = Mathf.Min(.88f * (1f - p.x), .68f * (p.x + 1f));
                        edge = width - Mathf.Abs(p.y);
                        break;
                }
                float grain = .91f + .05f * Mathf.Sin(p.x * 29f + p.y * 34f) +
                    .04f * Mathf.Sin(p.x * 53f - p.y * 3f);
                float light = Mathf.Lerp(.61f, 1f, Mathf.Clamp01(edge * 4.6f)) * grain;
                return new Color(light, light, light, Mathf.Clamp01(edge * 27f));
            });
        }

        void DecorateGuardLane(Transform lane, bool vertical)
        {
            Sprite symbol = GetGuardProjectileArt(guardPattern);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 position = vertical ? new Vector2(0, i * 118) : new Vector2(i * 500, 0);
                var glyph = Picture("Pattern glyph", lane, symbol, position,
                    vertical ? new Vector2(82, 58) : new Vector2(69, 58), false);
                glyph.color = LaneColor(vertical);
            }
        }

        static AttackArt GuardAttackArt(GuardPattern pattern, bool vertical) =>
            pattern == GuardPattern.Fan ? AttackArt.Dart : vertical ? AttackArt.Crystal : AttackArt.Cleave;

        void FitBattleLayout()
        {
            Rect available = battleRoot.rect;
            float scale = Mathf.Min(available.width / 1920, available.height / 1080);
            if (!Mathf.Approximately(battleLayout.localScale.x, scale))
                battleLayout.localScale = Vector3.one * scale;
        }

        RectTransform BattleFrame(string name, Transform parent, Vector2 position, Vector2 size, Color edge, Color inner)
        {
            var outer = Panel(name, parent, position, size, Color.clear);
            outer.GetComponent<Image>().enabled = false;
            var borderRect = Panel("Iridescent outline", outer, Vector2.zero, size, edge);
            var borderImage = borderRect.GetComponent<Image>();
            borderImage.sprite = battleRimSprite;
            borderImage.type = Image.Type.Sliced;
            borderImage.fillCenter = false;
            borderImage.raycastTarget = false;
            if (inner.a > 0)
            {
                var innerRect = Panel("Paper surface", outer, Vector2.zero, size - Vector2.one * 8, inner);
                var image = innerRect.GetComponent<Image>();
                image.sprite = battleRoundedSprite;
                image.type = Image.Type.Sliced;
                image.raycastTarget = false;
                // The solid inset hides the wide inner part of the sliced rim.
                image.transform.SetAsLastSibling();
            }
            return outer;
        }

        Image BattleGauge(Transform parent, Vector2 position, float width)
        {
            var track = BattleFrame("HP track", parent, position, new Vector2(width, 32),
                new Color(.71f, .73f, 1f), new Color(.27f, .24f, .48f));
            var bar = Panel("HP fill", track, Vector2.zero, new Vector2(width - 14, 20), Color.white);
            var image = bar.GetComponent<Image>();
            image.sprite = battleGaugeSprite;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.raycastTarget = false;
            BattleJewel(track, new Vector2(-width * .5f + 1, 0), 27);
            BattleJewel(track, new Vector2(width * .5f - 1, 0), 27);
            return image;
        }

        Button BattleButton(string name, Transform parent, string label, Vector2 position, Vector2 size, bool primary,
            UnityEngine.Events.UnityAction action, Sprite icon = null)
        {
            var rect = Panel(name, parent, position, size, new Color(.59f, .53f, .83f));
            var outline = rect.GetComponent<Image>();
            outline.sprite = battleRoundedSprite;
            outline.type = Image.Type.Sliced;
            var face = Panel("Button face", rect, Vector2.zero, size - Vector2.one * 7,
                primary ? new Color(.39f, .35f, .70f) : new Color(.91f, .93f, 1f));
            var image = face.GetComponent<Image>();
            image.sprite = battleRoundedSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            var rim = Panel("Pearlescent button edge", rect, Vector2.zero, size, new Color(.82f, .79f, 1f));
            var rimImage = rim.GetComponent<Image>();
            rimImage.sprite = battleRimSprite;
            rimImage.type = Image.Type.Sliced;
            rimImage.fillCenter = false;
            rimImage.raycastTarget = false;
            Color contentColor = primary ? new Color(.99f, .96f, 1f) : BattleInk;
            if (icon != null)
            {
                var commandIcon = Picture("Command icon", rect, icon, new Vector2(-76, 0), new Vector2(45, 45), false);
                commandIcon.color = contentColor;
            }
            Label("Label", rect, label, icon == null ? Vector2.zero : new Vector2(23, 0),
                size - new Vector2(icon == null ? 12 : 100, 12), 32, contentColor);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(.88f, .94f, 1f);
            colors.pressedColor = new Color(.75f, .78f, .94f);
            colors.disabledColor = new Color(.68f, .67f, .77f, .65f);
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        static Sprite MakeBattleShape(int size, float radius, bool sliced, bool outline = false)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float center = (size - 1) * .5f;
            float flat = size * .5f - radius;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var corner = new Vector2(Mathf.Max(0, Mathf.Abs(x - center) - flat), Mathf.Max(0, Mathf.Abs(y - center) - flat));
                float distance = corner.magnitude - radius;
                float alpha = Mathf.Clamp01(.25f - distance);
                Color shade = Color.white;
                if (outline)
                {
                    float inset = Mathf.Min(center - Mathf.Abs(x - center), center - Mathf.Abs(y - center));
                    if (corner.x > 0 && corner.y > 0) inset = -distance;
                    alpha *= Mathf.Clamp01(6.2f - inset);
                    Color aqua = new Color(.77f, 1, 1);
                    Color blush = new Color(1, .80f, .94f);
                    shade = Color.Lerp(aqua, blush, .5f + .5f * Mathf.Sin((x + y) * .10f));
                }
                shade.a = alpha;
                pixels[y * size + x] = shade;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Vector4 slice = sliced ? Vector4.one * 23 : Vector4.zero;
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, slice);
        }

        static Sprite MakeDodgeStar()
        {
            var vertices = new Vector2[10];
            for (int i = 0; i < vertices.Length; i++)
            {
                float angle = Mathf.PI * (.5f + i * .2f);
                vertices[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? .40f : .21f);
            }
            return PaintBattleSprite(96, 96, uv =>
            {
                Vector2 p = uv - Vector2.one * .5f;
                bool inside = false;
                float distance = 1f;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector2 a = vertices[i], b = vertices[(i + 1) % vertices.Length];
                    distance = Mathf.Min(distance, SegmentDistance(p, a, b));
                    if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
                float inset = inside ? distance : -distance;
                Color mint = Color.Lerp(new Color(.37f, .83f, .81f), new Color(.91f, 1f, .94f), uv.y);
                Color fill = Color.Lerp(new Color(.05f, .33f, .42f), mint, Mathf.Clamp01((inset - .015f) * 91f));
                if (inset >= -.006f)
                {
                    fill.a = Mathf.Clamp01((inset + .006f) * 160);
                    return fill;
                }
                return new Color(.33f, .90f, .91f, .55f * Mathf.Clamp01(1f - distance * 12f));
            });
        }

        static Sprite MakeRiftTrail() => PaintBattleSprite(128, 48, uv =>
        {
            float center = Mathf.Abs(uv.y - .5f) * 2;
            float wake = Mathf.Clamp01(1 - center / (.11f + uv.x * .8f));
            float alpha = wake * uv.x * uv.x * .84f;
            float brightness = .65f + .25f * wake;
            return new Color(brightness, brightness, brightness, alpha);
        });

        static Sprite MakeGaugeFill() => PaintBattleSprite(96, 32, uv =>
        {
            Color teal = Color.Lerp(new Color(.07f, .61f, .64f), new Color(.50f, .98f, .89f), uv.y);
            float gloss = Mathf.Clamp01(1 - Mathf.Abs(uv.y - .77f) * 6f);
            Color fill = Color.Lerp(teal, Color.white, gloss * .55f);
            fill.a = Mathf.Clamp01(Mathf.Min(uv.y, 1 - uv.y) * 19f);
            return fill;
        });

        static Sprite MakeCommandIcon(bool potion) => PaintBattleSprite(64, 64, uv =>
        {
            float distance;
            if (potion)
            {
                float bowl = Mathf.Abs(Vector2.Distance(uv, new Vector2(.5f, .36f)) - .245f);
                if (uv.y > .51f && Mathf.Abs(uv.x - .5f) < .16f) bowl = 1;
                float neck = Mathf.Min(SegmentDistance(uv, new Vector2(.39f, .51f), new Vector2(.39f, .77f)),
                    SegmentDistance(uv, new Vector2(.61f, .51f), new Vector2(.61f, .77f)));
                float stopper = SegmentDistance(uv, new Vector2(.35f, .77f), new Vector2(.65f, .77f));
                float surface = SegmentDistance(uv, new Vector2(.34f, .36f), new Vector2(.65f, .36f));
                distance = Mathf.Min(Mathf.Min(bowl, neck), Mathf.Min(stopper, surface));
            }
            else
            {
                Vector2 a = new Vector2(.22f, .20f), b = new Vector2(.79f, .80f);
                float blades = Mathf.Min(SegmentDistance(uv, a, b),
                    SegmentDistance(new Vector2(1 - uv.x, uv.y), a, b));
                Vector2 c = new Vector2(.19f, .43f), d = new Vector2(.45f, .18f);
                float guards = Mathf.Min(SegmentDistance(uv, c, d),
                    SegmentDistance(new Vector2(1 - uv.x, uv.y), c, d));
                distance = Mathf.Min(blades, guards);
            }
            return new Color(1, 1, 1, Mathf.Clamp01((.043f - distance) * 75f));
        });

        static float SegmentDistance(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 edge = b - a;
            return Vector2.Distance(point, a + edge * Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude));
        }

        static Sprite PaintBattleSprite(int width, int height, System.Func<Vector2, Color> paint)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = paint(new Vector2((x + .5f) / width, (y + .5f) / height));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        }

    }

    // A continuous paper wash expressed in normalized canvas coordinates, including ultrawide margins.
    public sealed class BattlePaper : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            Rect rect = GetPixelAdjustedRect();
            const int steps = 28;
            Color basePaper = new Color(.94f, .97f, 1f);
            Color aqua = new Color(.70f, .91f, .96f);
            Color lilac = new Color(.83f, .79f, .98f);
            Color blush = new Color(1f, .83f, .93f);
            for (int y = 0; y <= steps; y++)
            for (int x = 0; x <= steps; x++)
            {
                var uv = new Vector2(x / (float)steps, y / (float)steps);
                float texture = Mathf.PerlinNoise(uv.x * 36, uv.y * 24) * .038f;
                Color shade = Color.Lerp(basePaper, aqua, .6f * Wash(uv, new Vector2(.84f, .81f)));
                shade = Color.Lerp(shade, lilac, .53f * Wash(uv, new Vector2(.24f, .26f)));
                shade = Color.Lerp(shade, blush, .62f * Mathf.Max(Wash(uv, new Vector2(.02f, .96f)), Wash(uv, new Vector2(.99f, .04f))));
                shade = Color.Lerp(shade, Color.white, texture);
                vertices.AddVert(new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, uv.x), Mathf.Lerp(rect.yMin, rect.yMax, uv.y)), shade, Vector2.zero);
                if (x == 0 || y == 0) continue;
                int i = y * (steps + 1) + x;
                vertices.AddTriangle(i - steps - 2, i - 1, i);
                vertices.AddTriangle(i - steps - 2, i, i - steps - 1);
            }
        }

        static float Wash(Vector2 point, Vector2 center) => Mathf.Exp(-Vector2.SqrMagnitude(point - center) * 9.5f);
    }
}




