using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        RectTransform libraryProps, libraryCandleLayer, clockHand, libraryCrack, librarySeal, lessonEmbers, crackBranches;
        Image lessonBird;
        Sprite practiceBirdSprite, paperScrapSprite;
        readonly Image[] lessonFlames = new Image[3];
        readonly RectTransform[] candleLights = new RectTransform[3];
        readonly Image[] candleGlows = new Image[3];
        float clockAngle, clockSpeed = 6;
        int clockDirection = 1;
        bool clockStepping;
        float libraryShakeUntil;
        Sprite teacherRaiseHand, teacherBraceOnDesk;

        void BuildLibraryProps()
        {
            libraryProps = Panel("Library lesson props", scenery, Vector2.zero, Vector2.zero, Color.clear);
            libraryProps.GetComponent<Image>().enabled = false;
            libraryProps.SetSiblingIndex(nextBackground.transform.GetSiblingIndex() + 1);
            var clock = Picture("Wall clock", libraryProps, PaintClock(), new Vector2(-48, 232), new Vector2(146, 146), false);
            Panel("Hour hand", clock.transform, new Vector2(-10, 9), new Vector2(29, 6),
                new Color(.32f, .23f, .22f)).localRotation = Quaternion.Euler(0, 0, -43);
            clockHand = Panel("Clock second hand", clock.transform, new Vector2(0, 26), new Vector2(5, 55),
                new Color(.55f, .26f, .26f));
            clockHand.pivot = new Vector2(.5f, 0);
            clockHand.anchoredPosition = Vector2.zero;
            foreach (Image graphic in clock.GetComponentsInChildren<Image>()) graphic.raycastTarget = false;

            var flameSprite = PaintBattleSprite(32, 64, uv =>
            {
                float y = uv.y;
                float x = (uv.x - .5f + .12f * y * y) / (.48f - .29f * y);
                float d = x * x + Mathf.Pow((y - .36f) * 1.6f, 2);
                var color = Color.Lerp(new Color(1, .31f, .06f), new Color(1, .98f, .69f), Mathf.Clamp01(1 - d) * .96f);
                float opacity = Mathf.Clamp01((1 - d) * 5f) * Mathf.Clamp01(y * 11);
                color.a = opacity;
                return color;
            });
            BuildLessonCandles(flameSprite);
            LoadTeacherFlameGestures();

            practiceBirdSprite = PaintPaperBird();
            paperScrapSprite = PaintBattleSprite(64, 64, uv =>
            {
                float skew = uv.x + .19f * uv.y;
                if (skew < .23f || skew > .87f || uv.y < .16f || uv.y > .83f) return Color.clear;
                float edge = Mathf.Min(Mathf.Min(skew - .23f, .87f - skew), Mathf.Min(uv.y - .16f, .83f - uv.y));
                return edge < .035f ? new Color(.45f, .32f, .60f) :
                    Color.Lerp(new Color(.96f, .89f, .79f), new Color(1, .98f, .91f), uv.y);
            });
            lessonBird = Picture("Floating origami bird", libraryProps, practiceBirdSprite, Vector2.zero, new Vector2(158, 114), false);
            lessonBird.gameObject.SetActive(false);
            lessonEmbers = Panel("Six embers", libraryProps, BookPosition + Vector2.up * 85, Vector2.zero, Color.clear);
            lessonEmbers.GetComponent<Image>().enabled = false;
            for (int i = 0; i < 6; i++)
                Picture("Ember", lessonEmbers, flameSprite, new Vector2((i % 3 - 1) * 35, i / 3 * 34),
                    new Vector2(20, 39), false);
            lessonEmbers.gameObject.SetActive(false);

            libraryCrack = Panel("Crack in floorboards", libraryProps, new Vector2(-15, -407), Vector2.zero, Color.clear);
            libraryCrack.GetComponent<Image>().enabled = false;
            for (int i = 0; i < 5; i++)
            {
                var line = Panel("Crack light", libraryCrack, new Vector2((i - 2) * 39, i % 2 * 9), new Vector2(48, 5),
                    new Color(.78f, .39f, 1f));
                line.GetComponent<Image>().raycastTarget = false;
                line.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 13 : -17);
            }
            libraryCrack.gameObject.SetActive(false);
            crackBranches = Panel("Branches in floorboards", libraryCrack, Vector2.zero, Vector2.zero, Color.clear);
            crackBranches.GetComponent<Image>().enabled = false;
            for (int side = -1; side <= 1; side += 2)
            {
                var strand = Panel("Branching crack light", crackBranches, new Vector2(side * 114, 16),
                    new Vector2(108, 4), new Color(.67f, .30f, .98f));
                strand.localRotation = Quaternion.Euler(0, 0, side * 18);
                strand.GetComponent<Image>().raycastTarget = false;
            }
            crackBranches.gameObject.SetActive(false);
            var sealSprite = PaintBattleSprite(96, 96, uv =>
            {
                Vector2 p = uv - Vector2.one * .5f;
                float ring = Mathf.Abs(p.magnitude - .39f);
                float diamond = Mathf.Abs(Mathf.Abs(p.x) + Mathf.Abs(p.y) - .34f);
                return new Color(.37f, .89f, 1f, Mathf.Clamp01((.018f - Mathf.Min(ring, diamond)) * 59f));
            });
            librarySeal = Picture("Blue seal", libraryProps, sealSprite, new Vector2(-15, -405), new Vector2(275, 275), false).rectTransform;
            librarySeal.localScale = new Vector3(1, .35f, 1);
            librarySeal.gameObject.SetActive(false);
        }

        void SetLessonCandles(int lit, float scale = 1f)
        {
            libraryCandleLayer.gameObject.SetActive(true);
            for (int i = 0; i < lessonFlames.Length; i++)
            {
                candleLights[i].gameObject.SetActive(i < lit);
                candleLights[i].localScale = Vector3.one * scale;
            }
        }

        void BuildLessonCandles(Sprite flame)
        {
            libraryCandleLayer = Panel("Three independent lesson candles", scenery, Vector2.zero, Vector2.zero, Color.clear);
            libraryCandleLayer.GetComponent<Image>().enabled = false;
            libraryCandleLayer.SetSiblingIndex(nextBackground.transform.GetSiblingIndex());
            Vector2[] wicks = { new Vector2(.412f, .163f), new Vector2(.4435f, .245f), new Vector2(.5445f, .114f) };
            Vector2[] patches = { new Vector2(.412f, .136f), new Vector2(.4435f, .218f), new Vector2(.5445f, .092f) };
            Vector2[] sizes = { new Vector2(228, 356), new Vector2(188, 301), new Vector2(231, 355) };
            for (int i = 0; i < patches.Length; i++)
            {
                var cover = new GameObject("Feathered candle wall", typeof(RectTransform), typeof(LibraryWallPatch)).GetComponent<LibraryWallPatch>();
                cover.transform.SetParent(libraryCandleLayer, false);
                cover.rectTransform.anchoredPosition = LibraryPoint(patches[i]);
                cover.rectTransform.sizeDelta = sizes[i];
                cover.texture = backgrounds[0];
                cover.uvRect = new Rect(.466f, .76f, .049f, .23f);
                cover.raycastTarget = false;
            }

            var wick = PaintBattleSprite(36, 105, uv =>
            {
                if (uv.y > .88f)
                    return Mathf.Abs(uv.x - .5f) < .055f && uv.y < .99f ? new Color(.33f, .23f, .21f) : Color.clear;
                float width = .33f + .06f * Mathf.Sin(uv.y * 9);
                float side = Mathf.Abs(uv.x - .5f);
                if (side >= width || uv.y < .045f) return Color.clear;
                if (side > width - .062f || uv.y < .08f || uv.y > .85f) return new Color(.62f, .43f, .37f);
                return Color.Lerp(new Color(.89f, .69f, .48f), new Color(1, .89f, .68f), Mathf.Sin(uv.x * Mathf.PI));
            });
            var glow = PaintBattleSprite(80, 80, uv =>
            {
                float falloff = Mathf.Clamp01(1 - (uv - Vector2.one * .5f).magnitude * 2);
                return new Color(1, 1, 1, falloff * falloff * .67f);
            });
            for (int i = 0; i < wicks.Length; i++)
            {
                Vector2 position = LibraryPoint(wicks[i]);
                float height = i == 1 ? 81 : 127;
                Picture("Unlit candle and wick", libraryCandleLayer, wick, position - Vector2.up * height * .5f,
                    new Vector2(i == 1 ? 33 : 44, height), false);
                var light = Panel("Flame and reflected light", libraryCandleLayer, position, Vector2.zero, Color.clear);
                light.GetComponent<Image>().enabled = false;
                candleGlows[i] = Picture("Candle glow", light, glow, new Vector2(0, 27), new Vector2(145, 177), false);
                candleGlows[i].color = new Color(1f, .78f, .37f);
                var tip = Picture("Lesson flame", light, flame, Vector2.zero, new Vector2(32, 62), true);
                candleLights[i] = light;
                lessonFlames[i] = tip;
            }
            libraryCandleLayer.gameObject.SetActive(false);
        }

        static Vector2 LibraryPoint(Vector2 normalized) =>
            new Vector2((normalized.x - .5f) * 3840, (.5f - normalized.y) * 1080);

        void UpdateLibraryProps()
        {
            if (clockHand == null || !libraryProps.gameObject.activeInHierarchy || clockStepping) return;
            clockAngle += clockDirection * clockSpeed * Time.deltaTime;
            TurnLibraryClock();
            for (int i = 0; i < lessonFlames.Length; i++)
            {
                if (!candleLights[i].gameObject.activeInHierarchy) continue;
                float sway = Mathf.Sin(Time.time * (6.7f + i) + i);
                lessonFlames[i].rectTransform.localScale = new Vector3(1 - sway * .09f, 1 + sway * .12f, 1);
            }
        }

        void LoadTeacherFlameGestures()
        {
            var sheet = Resources.Load<Texture2D>("TeacherFlameGestures");
            if (sheet == null) return;
            float sx = sheet.width / 1774f;
            teacherRaiseHand = Sprite.Create(sheet, new Rect(151f * sx, 0, 630f * sx, sheet.height), new Vector2(.5f, 0));
            teacherBraceOnDesk = Sprite.Create(sheet, new Rect(951f * sx, 0, 630f * sx, sheet.height), new Vector2(.5f, 0));
        }

        IEnumerator CalmLibraryFlames()
        {
            if (teacher == null || teacherRaiseHand == null || teacherBraceOnDesk == null)
            {
                SetLessonCandles(1, .42f);
                yield break;
            }

            var rect = teacher.rectTransform;
            Sprite standing = teacher.sprite;
            Vector2 origin = rect.anchoredPosition;
            Vector2 stance = origin + Vector2.right * 110f;
            Vector2 originalSize = rect.sizeDelta;
            Vector3 originalScale = rect.localScale;
            for (float t = 0; t < .32f; t += Time.deltaTime)
            {
                rect.anchoredPosition = Vector2.Lerp(origin, stance, Mathf.SmoothStep(0, 1, t / .32f));
                yield return null;
            }
            rect.anchoredPosition = stance;
            rect.localScale = new Vector3(-originalScale.x, originalScale.y, originalScale.z);
            rect.sizeDelta = new Vector2(TeacherHeight * teacherRaiseHand.rect.width / teacherRaiseHand.rect.height, TeacherHeight);
            teacher.sprite = teacherRaiseHand;
            yield return new WaitForSeconds(.62f);
            teacher.sprite = teacherBraceOnDesk;
            yield return new WaitForSeconds(.30f);
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, t / .8f);
                for (int i = 0; i < candleLights.Length; i++)
                    candleLights[i].localScale = Vector3.one * Mathf.Lerp(2.10f, i == 0 ? .42f : 0, progress);
                yield return null;
            }
            SetLessonCandles(1, .42f);
            yield return new WaitForSeconds(.25f);
            teacher.sprite = standing;
            rect.sizeDelta = originalSize;
            rect.localScale = originalScale;
            for (float t = 0; t < .32f; t += Time.deltaTime)
            {
                rect.anchoredPosition = Vector2.Lerp(stance, origin, Mathf.SmoothStep(0, 1, t / .32f));
                yield return null;
            }
            rect.anchoredPosition = origin;
        }

        IEnumerator StepClockBack(int steps)
        {
            Sound("Rewind", .50f);
            clockStepping = true;
            for (int i = 0; i < steps; i++)
            {
                clockAngle -= 12;
                TurnLibraryClock();
                Sound("Clock", .45f);
                yield return new WaitForSeconds(.28f);
            }
            clockStepping = false;
        }

        void TurnLibraryClock() => clockHand.localRotation = Quaternion.Euler(0, 0, -clockAngle);

        IEnumerator TeacherFlinch()
        {
            if (teacher == null) yield break;
            var rect = teacher.rectTransform;
            Vector2 original = rect.anchoredPosition;
            Quaternion rotation = rect.localRotation;
            for (float t = 0; t < .56f; t += Time.deltaTime)
            {
                float dip = Mathf.Sin(t / .56f * Mathf.PI);
                rect.anchoredPosition = original + Vector2.down * (dip * 8f);
                rect.localRotation = rotation * Quaternion.Euler(0, 0, -dip * 5f);
                yield return null;
            }
            rect.anchoredPosition = original;
            rect.localRotation = rotation;
        }

        void HideLibraryProps()
        {
            if (libraryProps == null) return;
            libraryCandleLayer.gameObject.SetActive(false);
            libraryProps.gameObject.SetActive(false);
        }

        static Sprite PaintClock() => PaintBattleSprite(96, 96, uv =>
        {
            Vector2 p = uv - Vector2.one * .5f;
            float radius = p.magnitude;
            if (radius > .48f) return Color.clear;
            if (radius > .39f) return Color.Lerp(new Color(.31f, .18f, .15f), new Color(.71f, .49f, .26f), uv.y);
            float marker = Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.y, p.x) * 6));
            return radius > .31f && marker < .12f ? new Color(.31f, .22f, .23f) :
                Color.Lerp(new Color(.87f, .69f, .48f), new Color(.98f, .88f, .70f), uv.y);
        });

        static Sprite PaintPaperBird() => PaintBattleSprite(128, 96, p =>
        {
            var outline = new Color(.45f, .34f, .47f);
            Color triangle(Vector2 a, Vector2 b, Vector2 c, Color paper)
            {
                float Turn(Vector2 start, Vector2 end) =>
                    (end.x - start.x) * (p.y - start.y) - (end.y - start.y) * (p.x - start.x);
                float ab = Turn(a, b), bc = Turn(b, c), ca = Turn(c, a);
                if (!((ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0))) return Color.clear;
                return Mathf.Min(SegmentDistance(p, a, b), Mathf.Min(SegmentDistance(p, b, c), SegmentDistance(p, c, a))) < .012f
                    ? outline : paper;
            }
            var ivory = new Color(1, .96f, .87f);
            var fold = new Color(.80f, .74f, .83f);
            var wing = triangle(new Vector2(.47f, .44f), new Vector2(.29f, .91f), new Vector2(.73f, .51f), ivory);
            if (wing.a > 0) return wing;
            var neck = triangle(new Vector2(.63f, .36f), new Vector2(.77f, .73f), new Vector2(.91f, .68f), ivory);
            if (neck.a > 0) return neck;
            var body = triangle(new Vector2(.11f, .65f), new Vector2(.37f, .30f), new Vector2(.74f, .51f), fold);
            if (body.a > 0) return body;
            return triangle(new Vector2(.33f, .34f), new Vector2(.61f, .16f), new Vector2(.75f, .51f), ivory);
        });

    }

    sealed class LibraryWallPatch : RawImage
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            const int steps = 32;
            Rect rect = GetPixelAdjustedRect();
            mesh.Clear();
            mesh.AddVert(rect.center, Color.white, uvRect.center);
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < steps; i++)
            {
                float angle = i * 2 * Mathf.PI / steps;
                var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring == 0 ? .38f : .5f);
                mesh.AddVert(rect.center + Vector2.Scale(offset, rect.size), ring == 0 ? Color.white : new Color(1, 1, 1, 0),
                    uvRect.center + Vector2.Scale(offset, uvRect.size));
            }
            for (int i = 0; i < steps; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % steps;
                mesh.AddTriangle(0, a, b);
                mesh.AddTriangle(a, a + steps, b + steps);
                mesh.AddTriangle(a, b + steps, b);
            }
        }
    }
}
