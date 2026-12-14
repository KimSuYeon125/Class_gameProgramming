using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        enum AttackArt { Foam, Slime, Crystal, Cleave, Dart, Seal, Stone, Claw, Boomerang }

        struct AttackEcho
        {
            public Image Image;
            public Vector2 Origin, Drift, Size;
            public Color Tint;
            public float Start, Lifetime, Angle, Spin;
        }

        readonly Sprite[] attackArt = new Sprite[9];
        readonly List<AttackEcho> attackEchoes = new();
        readonly Stack<Image> inactiveAttackEchoes = new();
        const int MaxAttackEchoes = 128;

        Sprite GetAttackArt(AttackArt kind)
        {
            int index = (int)kind;
            return attackArt[index] ??= PaintBattleSprite(80, 56, uv =>
            {
                Vector2 p = (uv - Vector2.one * .5f) * 2f;
                float alpha;
                switch (kind)
                {
                    case AttackArt.Foam:
                        float curve = .23f * Mathf.Sin((p.x + .2f) * 3.3f) + p.x * .14f;
                        alpha = SoftStroke(p.y - curve, .065f) +
                            SoftStroke(p.y - curve + .34f, .04f) * .55f;
                        alpha += SoftStroke((p - new Vector2(.61f, .57f)).magnitude, .09f) * .53f;
                        alpha += SoftStroke((p - new Vector2(.86f, .28f)).magnitude, .083f) * .62f;
                        alpha *= Mathf.Clamp01((1f - Mathf.Abs(p.x)) * 6f);
                        break;
                    case AttackArt.Slime:
                        // Low overlapping lobes read as heavier blobs beside the airy foam.
                        float blob = 1f - ((p + new Vector2(.19f, .23f)) * new Vector2(1.25f, 1.94f)).magnitude;
                        float bead = .25f - (p - new Vector2(.51f, .18f)).magnitude;
                        alpha = Mathf.Clamp01(Mathf.Max(blob, bead) * 12f) * .58f;
                        alpha += SoftStroke(p.y - .08f - .20f * Mathf.Sin(p.x * 3.1f), .032f) *
                            Mathf.Clamp01((.61f - Mathf.Abs(p.x)) * 4f) * .45f;
                        break;
                    case AttackArt.Crystal:
                        float shard = Mathf.Abs(Mathf.Repeat((p.x + 1f) * 1.5f, 1f) - .5f);
                        float taper = Mathf.Min((p.y + .92f) * .36f, (1f - p.y) * .52f);
                        alpha = Mathf.Clamp01((taper - shard) * 22f) * .73f;
                        break;
                    case AttackArt.Cleave:
                    case AttackArt.Claw:
                        float arc = .47f - p.x * p.x * .51f;
                        alpha = SoftStroke(p.y - arc, .067f);
                        alpha += SoftStroke(p.y - arc + .35f, .048f) * .66f;
                        if (kind == AttackArt.Claw) alpha += SoftStroke(p.y - arc + .69f, .037f) * .51f;
                        alpha *= Mathf.Clamp01((1f - Mathf.Abs(p.x)) * 6f);
                        break;
                    case AttackArt.Seal:
                        alpha = SoftStroke(p.magnitude - .82f, .045f);
                        alpha += SoftStroke(p.magnitude - .60f, .022f) * .52f;
                        break;
                    case AttackArt.Stone:
                        float facet = Mathf.Max(Mathf.Abs(p.x + p.y * .28f) * 1.1f, Mathf.Abs(p.y) * .86f + Mathf.Abs(p.x) * .4f);
                        alpha = Mathf.Clamp01((.64f - facet) * 16f) * .72f;
                        alpha += SoftStroke((p - new Vector2(.54f, .57f)).magnitude, .15f) * .65f;
                        alpha += SoftStroke((p + new Vector2(.66f, .30f)).magnitude, .11f) * .54f;
                        break;
                    default:
                        float point = Mathf.Min((p.x + .92f) * .46f, (.96f - p.x) * .65f);
                        float hook = kind == AttackArt.Boomerang ? Mathf.Abs(p.x + .3f) * .34f - .13f : 0f;
                        alpha = Mathf.Clamp01((point - Mathf.Abs(p.y - hook)) * 19f) * .8f;
                        break;
                }
                return new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            });
        }

        static float SoftStroke(float distance, float width) =>
            Mathf.Clamp01((width - Mathf.Abs(distance)) * 25f);

        static Color AttackTint(AttackArt art) => art switch
        {
            AttackArt.Foam => new Color(.28f, .66f, .65f),
            AttackArt.Slime => new Color(.30f, .57f, .53f),
            AttackArt.Crystal => new Color(.34f, .60f, .78f),
            AttackArt.Cleave => new Color(.31f, .64f, .58f),
            AttackArt.Dart => new Color(.73f, .56f, .29f),
            AttackArt.Seal => new Color(.68f, .36f, .43f),
            AttackArt.Stone => new Color(.43f, .56f, .67f),
            AttackArt.Claw => new Color(.59f, .41f, .68f),
            _ => new Color(.72f, .43f, .52f)
        };

        RectTransform PaintedAttackBody(AttackArt kind, Vector2 origin, Vector2 size, Vector2 direction, Color tint)
        {
            var body = new GameObject("Painted attack", typeof(RectTransform)).GetComponent<RectTransform>();
            body.SetParent(dodgeField, false);
            body.anchoredPosition = origin;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float length = kind == AttackArt.Crystal ? 102f : kind == AttackArt.Foam || kind == AttackArt.Slime ? 132f : 95f;
            var trail = Picture("Painted wake", body, battleTrailSprite, -direction * (length * .43f),
                new Vector2(length, Mathf.Min(55f, size.y * .72f)), false);
            trail.preserveAspect = false;
            trail.color = WithOpacity(Color.Lerp(tint, Color.white, .42f), .43f);
            trail.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);

            // The body stays aligned with the hitbox; only the visible painting faces the attack direction.
            var painting = Picture("Attack painting", body, GetAttackArt(kind), Vector2.zero, size, false);
            painting.preserveAspect = false;
            painting.color = Color.Lerp(AttackTint(kind), tint, .38f);
            if (kind == AttackArt.Crystal && direction.y > 0)
                painting.rectTransform.localRotation = Quaternion.Euler(0, 0, 180f);
            else if (kind == AttackArt.Dart && Mathf.Abs(direction.y) > .01f)
                painting.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            else if (direction.x < 0)
                painting.rectTransform.localScale = new Vector3(-1, 1, 1);
            return body;
        }

        Image CreateAttackEcho()
        {
            var mark = Picture("Attack burst", dodgeField, null, Vector2.zero, Vector2.zero, false);
            mark.preserveAspect = false;
            mark.rectTransform.SetSiblingIndex(0);
            return mark;
        }

        void WarmAttackEchoPool()
        {
            while (inactiveAttackEchoes.Count < 48)
                RecycleAttackEcho(CreateAttackEcho());
        }

        void RecycleAttackEcho(Image mark)
        {
            mark.gameObject.SetActive(false);
            inactiveAttackEchoes.Push(mark);
        }

        void AddAttackEcho(AttackArt kind, Vector2 at, Vector2 drift, Vector2 size,
            float lifetime, float strength, float angle = 0f, float spin = 0f, bool flipX = false)
        {
            if (attackEchoes.Count >= MaxAttackEchoes) return;
            var mark = inactiveAttackEchoes.Count > 0 ? inactiveAttackEchoes.Pop() : CreateAttackEcho();
            mark.sprite = GetAttackArt(kind);
            var rect = mark.rectTransform;
            rect.anchoredPosition = at;
            rect.sizeDelta = size * .58f;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            rect.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
            var tint = WithOpacity(AttackTint(kind), strength);
            mark.color = tint;
            mark.gameObject.SetActive(true);
            attackEchoes.Add(new AttackEcho { Image = mark, Origin = at, Drift = drift, Size = size, Tint = tint,
                Start = battleAge, Lifetime = lifetime, Angle = angle, Spin = spin });
        }

        void UpdateAttackEchoes()
        {
            for (int i = attackEchoes.Count - 1; i >= 0; i--)
            {
                AttackEcho echo = attackEchoes[i];
                float progress = (battleAge - echo.Start) / echo.Lifetime;
                if (progress >= 1f)
                {
                    RecycleAttackEcho(echo.Image);
                    attackEchoes.RemoveAt(i);
                    continue;
                }

                RectTransform rect = echo.Image.rectTransform;
                rect.anchoredPosition = echo.Origin + echo.Drift * Mathf.SmoothStep(0f, 1f, progress);
                float bloom = Mathf.Clamp01(progress / .3f);
                rect.sizeDelta = echo.Size * Mathf.Lerp(.58f, 1.16f, Mathf.SmoothStep(0f, 1f, bloom));
                rect.localRotation = Quaternion.Euler(0, 0, echo.Angle + echo.Spin * progress);
                echo.Image.color = WithOpacity(echo.Tint, echo.Tint.a * (1f - progress));
            }
        }

        void ClearAttackEchoes()
        {
            foreach (AttackEcho echo in attackEchoes) RecycleAttackEcho(echo.Image);
            attackEchoes.Clear();
        }

        void AnimatePaintedBolt(BattleBolt bolt, Vector2 from, Vector2 to)
        {
            if (!bolt.ArtKind.HasValue) return;
            Vector2 motion = to - from;
            float length = motion.magnitude;
            if (length < .001f) return;
            AttackArt art = bolt.ArtKind.Value;
            Vector2 forward = motion / length;
            float interval = art switch
            {
                AttackArt.Foam => 57f,
                AttackArt.Slime => 78f,
                AttackArt.Crystal => 43f,
                AttackArt.Cleave => 53f,
                AttackArt.Dart => 41f,
                AttackArt.Stone => 73f,
                AttackArt.Claw => 92f,
                _ => 59f
            };
            float step = bolt.DistanceToNextBurst;
            // Sample the movement in world distance so the spacing survives frame drops.
            for (; step <= length; step += interval)
            {
                Vector2 center = from + forward * step;
                if (Mathf.Abs(center.x) > FieldHalf.x || Mathf.Abs(center.y) > FieldHalf.y) continue;
                EmitLaneBurst(bolt, art, center, forward);
            }
            bolt.DistanceToNextBurst = step - length;
        }

        void EmitLaneBurst(BattleBolt bolt, AttackArt art, Vector2 center, Vector2 forward)
        {
            int phase = bolt.BurstIndex++;
            float side = (phase & 1) == 0 ? 1f : -1f;
            Vector2 cross = new Vector2(-forward.y, forward.x);
            float across = Mathf.Abs(forward.x) > .5f ? bolt.HitRadius.y : bolt.HitRadius.x;
            float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
            bool flip = forward.x < 0f;
            switch (art)
            {
                case AttackArt.Foam:
                    AddAttackEcho(art, center, Vector2.up * 23f - forward * 29f,
                        new Vector2(96f, 60f), .40f, .56f, side * 6f, side * 10f, flip);
                    AddAttackEcho(art, center + Vector2.up * 13f, Vector2.up * 32f + forward * 14f,
                        new Vector2(44f, 34f), .28f, .43f, -side * 17f, side * 12f, flip);
                    break;
                case AttackArt.Slime:
                    AddAttackEcho(art, center + cross * (side * across * .28f), Vector2.down * 17f - forward * 21f,
                        new Vector2(95f, 47f), .51f, .49f, side * 7f, 0f, flip);
                    AddAttackEcho(art, center - forward * 27f, Vector2.down * 11f,
                        new Vector2(55f, 20f), .47f, .30f, flipX: flip);
                    break;
                case AttackArt.Crystal:
                    float downAngle = forward.y > 0f ? 180f : 0f;
                    AddAttackEcho(art, center + cross * (side * across * .49f), forward * 23f,
                        new Vector2(48f, 79f), .26f, .56f, downAngle);
                    AddAttackEcho(art, center - cross * (side * across * .56f), cross * (-side * 26f) + forward * 9f,
                        new Vector2(34f, 45f), .34f, .43f, downAngle - side * 16f, -side * 25f);
                    break;
                case AttackArt.Cleave:
                    AddAttackEcho(art, center, -forward * 34f + cross * (side * 6f),
                        new Vector2(122f, 43f), .24f, .63f, side * 9f, -side * 17f, flip);
                    break;
                case AttackArt.Dart:
                    AddAttackEcho(art, center, -forward * 47f,
                        new Vector2(104f, 19f), .23f, .52f, angle);
                    break;
                case AttackArt.Stone:
                    AddAttackEcho(art, center, cross * (side * 28f) - forward * 10f,
                        new Vector2(48f, 38f), .38f, .51f, angle, side * 66f);
                    break;
                case AttackArt.Claw:
                    AddAttackEcho(art, center, -forward * 45f,
                        new Vector2(153f, 79f), .43f, .59f, side * 7f, side * 10f, flip);
                    break;
                case AttackArt.Boomerang:
                    AddAttackEcho(art, center, -forward * 18f + cross * (side * 16f),
                        new Vector2(89f, 43f), .32f, .55f, angle, side * 52f);
                    break;
            }
        }

        static Color WithOpacity(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
