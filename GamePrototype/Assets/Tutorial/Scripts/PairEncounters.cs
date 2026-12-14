using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        bool PairBattle => room == 7 || room == 8;
        Image secondRoomMonster;
        PairEnemy[] pairEnemies;
        int pairTarget;

        sealed class PairEnemy
        {
            public RectTransform Card;
            public Button Target;
            public Image Art, Gauge;
            public Text HpLabel, Indicator;
            public string Name;
            public int Hp, MaxHp, SpeechIndex;
            public float StaggerUntil;
        }

        static readonly string[][] DivisionMonsterLines = {
            new[] {
                "석대의 빛을 확인했다. 첫째 고리를 움직인다.",
                "(청회석 수호체가 몸 주위를 도는 돌을 하나씩 살핀다.)",
                "세 돌이 한 바퀴를 돈다. 어느 틈으로 빠져나갈 셈이지?",
                "고리가 흔들린다. 중심을 다시 잡아야 한다."
            },
            new[] {
                "여기서부터는 한 칸씩. 발밑의 문양을 보아라.",
                "(석문 수호체가 주먹으로 바닥의 문양을 두드린다.)",
                "빈칸은 하나로 정해져 있지 않다. 다음 발을 둘 자리를 골라라.",
                "연산을 맞혀도 문턱을 지나는 건 네 발이다."
            }
        };

        static readonly string[][] AbyssMonsterLines = {
            new[] {
                "네 회중시계 소리, 여기까지 들린다.",
                "(심연의 균열수가 앞발을 낮추고 당신의 움직임을 살핀다.)",
                "숨을 고르는 소리도 들려. 이번엔 내가 먼저 간다.",
                "벽 너머로 숨을 셈이냐? 그 틈에선 네 그림자까지 보인다."
            },
            new[] {
                "멀어진다고 끝난 줄 알았어? 지켜봐. 파편은 돌아오니까.",
                "(핏빛 균열령이 돌아온 파편을 제 몸 둘레에 모은다.)",
                "거꾸로 도는 초침처럼, 내가 던진 것도 제 길을 되짚지.",
                "그 자리에 또 서 있네. 돌아오는 쪽도 보고 있었어?"
            }
        };

        void SpeakAsPairEnemy()
        {
            var lines = room == 7 ? DivisionMonsterLines : AbyssMonsterLines;
            int preferred = battleRound % 2;
            int other = 1 - preferred;
            int index = CanSpeak(preferred) ? preferred : other;
            if (!CanSpeak(index)) return;

            var enemy = pairEnemies[index];
            float side = index == 0 ? -1f : 1f;
            ShowBattleSpeech(lines[index][enemy.SpeechIndex++], new Vector2(side * 685f, 295f), index);

            bool CanSpeak(int candidate) => pairEnemies[candidate].Hp > 0 &&
                pairEnemies[candidate].SpeechIndex < lines[candidate].Length;
        }

        void SetUpPairRoom()
        {
            bool divisionRoom = room == 7;
            if (divisionRoom) pedestal = RoomProp("Division pedestal", "DivisionPedestal", 50, 84, 26);
            slime = RoomProp("Left monster", divisionRoom ? "SlateGuardian" : "AbyssBeast",
                divisionRoom ? 57 : 54, 84, divisionRoom ? 27 : 36);
            secondRoomMonster = RoomProp("Right monster", divisionRoom ? "SealGuardian" : "RiftWisp",
                divisionRoom ? 71 : 70, 82, divisionRoom ? 28 : 33);
            slime.gameObject.SetActive(!divisionRoom);
            secondRoomMonster.gameObject.SetActive(!divisionRoom);
        }

        IEnumerator RevealDivisionPair()
        {
            transitioning = true;
            pedestal.color = new Color(.65f, .93f, 1f);
            var beam = Panel("Light between seal and door", scenery, new Vector2(0, -335),
                new Vector2(2, 7), new Color(.39f, .84f, .99f, .8f));
            beam.GetComponent<Image>().raycastTarget = false;
            beam.pivot = new Vector2(0, .5f);
            for (float t = 0; t < .50f; t += Time.deltaTime)
            {
                beam.sizeDelta = new Vector2(Mathf.Lerp(2f, 640f, t / .50f), 7f);
                yield return null;
            }
            Destroy(beam.gameObject);
            slime.gameObject.SetActive(true);
            secondRoomMonster.gameObject.SetActive(true);
            transitioning = false;
            Begin(new[] {
                new Line("제자", "석대의 빛이 문 앞까지 닿았어. …잠깐, 양쪽에서 마물이 나왔잖아!"),
                new Line("시스템 안내", "공격을 누른 다음 마물을 클릭해 대상을 지정하세요. 두 마물을 모두 물리쳐야 문이 열립니다.")
            }, StartBattle);
        }

        void CompletePairEncounter()
        {
            slime.gameObject.SetActive(false);
            secondRoomMonster.gameObject.SetActive(false);
            SetPairVisibility(false);
            if (room == 7)
            {
                OpenRoomDoor();
                return;
            }
            StartCoroutine(ChangeRoomBackdrop("Room8Quiet", OpenRoomDoor, () => Begin(new[] {
                new Line("제자", "마물은 사라졌는데도 회중시계가 멈추지 않아. 중심부의 결계를 닫을 때까지 계속 이러겠지."),
                new Line("제자", "이제 두 방 남았어. 스승님… 저 거의 다 왔어요.")
            }, null)));
        }

        void StartPairBattle()
        {
            battleEnemy.gameObject.SetActive(false);
            battleEnemyHp.gameObject.SetActive(false);
            battleEnemyFill.transform.parent.gameObject.SetActive(false);
            if (guardSigil != null) guardSigil.gameObject.SetActive(false);
            battleItems.gameObject.SetActive(true);
            if (pairEnemies == null) BuildPairTargets();
            bool divisionRoom = room == 7;
            ConfigurePairEnemy(pairEnemies[0], slime.sprite, divisionRoom ? "청회석 수호체" : "심연의 균열수",
                divisionRoom ? 20 : 30);
            ConfigurePairEnemy(pairEnemies[1], secondRoomMonster.sprite, divisionRoom ? "석문 수호체" : "핏빛 균열령",
                20);
            pairTarget = -1;
            battleHeroHp.text = $"HP {heroHp} / {HeroMaxHp}";
            battleHeroFill.fillAmount = (float)heroHp / HeroMaxHp;
            ShowBattleMenu();
        }

        void BuildPairTargets()
        {
            pairEnemies = new PairEnemy[2];
            for (int i = 0; i < pairEnemies.Length; i++)
            {
                int index = i;
                Vector2 center = new Vector2((i == 0 ? -1 : 1) * 305, 250);
                var card = Panel("Monster target " + (i + 1), battleLayout, center, new Vector2(405, 268), Color.clear);
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => SelectPairTarget(index));
                var art = Picture("Monster artwork", card, null, new Vector2(0, -65), new Vector2(258, 177), true);
                var caption = Label("Monster name and HP", card, "", new Vector2(0, -86), new Vector2(397, 36), 25, BattleInk);
                var indicator = Label("Target indicator", card, "", new Vector2(0, 108), new Vector2(363, 33), 23, BattleInk);
                var gauge = BattleGauge(card, new Vector2(0, -114), 232);
                pairEnemies[i] = new PairEnemy { Card = card, Target = button, Art = art, HpLabel = caption,
                    Gauge = gauge, Indicator = indicator };
            }
        }

        static void ConfigurePairEnemy(PairEnemy enemy, Sprite sprite, string name, int hp)
        {
            enemy.Name = name;
            enemy.Hp = enemy.MaxHp = hp;
            enemy.SpeechIndex = 0;
            enemy.StaggerUntil = 0;
            enemy.Art.sprite = sprite;
            enemy.Art.color = Color.white;
            enemy.Art.rectTransform.anchoredPosition = new Vector2(0, -65);
            enemy.Art.rectTransform.localRotation = Quaternion.identity;
        }

        void SetPairVisibility(bool visible)
        {
            foreach (var enemy in pairEnemies) enemy.Card.gameObject.SetActive(visible);
        }

        void RefreshPairTargets()
        {
            for (int i = 0; i < pairEnemies.Length; i++)
            {
                var enemy = pairEnemies[i];
                bool alive = enemy.Hp > 0;
                bool choosing = alive && battlePhase == BattlePhase.Target;
                bool selected = alive && i == pairTarget && (battlePhase == BattlePhase.Puzzle || battlePhase == BattlePhase.Resolving);
                enemy.Card.gameObject.SetActive(alive);
                enemy.Target.interactable = choosing;
                enemy.Target.targetGraphic.color = choosing ? new Color(.94f, .85f, .64f, .50f) :
                    selected ? new Color(.61f, .87f, .79f, .52f) : Color.clear;
                enemy.Indicator.text = choosing ? $"[{i + 1}]  공격 대상 지정" : selected ? "✦  공격 대상" : "";
                enemy.HpLabel.text = $"{enemy.Name}   HP {enemy.Hp} / {enemy.MaxHp}";
                enemy.Gauge.fillAmount = (float)enemy.Hp / enemy.MaxHp;
            }
        }

        void SelectPairTarget(int index)
        {
            if (!PairBattle || battlePhase != BattlePhase.Target || pairEnemies[index].Hp <= 0) return;
            pairTarget = index;
            BeginBattleQuestion();
        }

        void UpdatePairBattle(Keyboard keyboard)
        {
            for (int i = 0; i < pairEnemies.Length; i++)
            {
                var enemy = pairEnemies[i];
                if (enemy.Hp == 0) continue;
                float recoil = Mathf.Max(0f, enemy.StaggerUntil - battleAge);
                enemy.Art.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Sin(battleAge * 67f) * recoil * 32f, -65 + 4 * Mathf.Sin(battleAge * 3f + i));
                enemy.Art.color = recoil > 0 ? new Color(1f, .72f, .79f) : Color.white;
            }
            if (battlePhase != BattlePhase.Target || keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) ShowBattleMenu();
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SelectPairTarget(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SelectPairTarget(1);
        }

        IEnumerator PlayPairAttack(int damage)
        {
            var enemy = pairEnemies[pairTarget];
            if (damage > 0)
            {
                float x = enemy.Card.anchoredPosition.x;
                yield return PlayPlayerSpell(new Vector2(x, 257));
                int actual = Mathf.Min(enemy.Hp, damage);
                enemy.Hp -= actual;
                Sound("Impact", .69f);
                enemy.StaggerUntil = battleAge + .42f;
                enemy.HpLabel.text = $"{enemy.Name}   HP {enemy.Hp} / {enemy.MaxHp}";
                enemy.Gauge.fillAmount = (float)enemy.Hp / enemy.MaxHp;
                StartCoroutine(ShowBattleDamage(actual, true, x));
                if (enemy.Hp == 0)
                {
                    if (battleSpeechSource == pairTarget) HideBattleSpeech();
                    for (float t = 0; t < .36f; t += Time.deltaTime)
                    {
                        enemy.Art.color = new Color(1f, .81f, .89f, 1f - t / .36f);
                        yield return null;
                    }
                    enemy.Card.gameObject.SetActive(false);
                }
            }

            yield return new WaitForSeconds(.48f);
            if (pairEnemies[0].Hp == 0 && pairEnemies[1].Hp == 0)
            {
                ShowBattleResult(true);
                yield return new WaitForSeconds(1.15f);
                EndBattleVictory();
            }
            else BeginBattleDodge();
        }

        enum PairPattern { Orbit, Checker, Pounce, Return }
        readonly List<Vector2[]> pairPaths = new();
        readonly List<Vector2> pairTiles = new();
        static readonly Vector2 PairTileSize = new Vector2(232f, 121f);
        const float PairProjectileRadiusScale = .47f;
        PairPattern pairPattern;
        Color pairWaveTint;

        Vector2 PairProjectileSize => pairPattern switch
        {
            PairPattern.Pounce => new Vector2(146f, 110f),
            PairPattern.Orbit => new Vector2(74f, 74f),
            _ => new Vector2(83f, 57f)
        };

        void WarnPairWave()
        {
            pairPaths.Clear();
            pairTiles.Clear();
            bool right = pairEnemies[1].Hp > 0 && (pairEnemies[0].Hp == 0 || (nextWave + battleRound) % 2 == 1);
            pairPattern = room == 7
                ? (right ? PairPattern.Checker : PairPattern.Orbit)
                : (right ? PairPattern.Return : PairPattern.Pounce);
            Vector2 aim = battleStar.anchoredPosition;
            switch (pairPattern)
            {
                case PairPattern.Orbit:
                {
                    pairWaveTint = new Color(.44f, .67f, .79f);
                    float inward = aim.x < 0 ? 1f : -1f;
                    Vector2 center = new Vector2(Mathf.Clamp(aim.x + inward * 124f, -650f, 650f), Mathf.Clamp(aim.y, -38f, 38f));
                    for (int i = 0; i < 3; i++)
                    {
                        float start = i * (2f * Mathf.PI / 3f);
                        var path = new Vector2[13];
                        for (int j = 0; j < path.Length; j++)
                        {
                            float angle = start + j * (2f * Mathf.PI / 3f) / 12f;
                            path[j] = center + new Vector2(Mathf.Cos(angle) * 142f, Mathf.Sin(angle) * 109f);
                        }
                        pairPaths.Add(path);
                    }
                    battleMessage.text = "공전석 · 원 안쪽이나 바깥으로!";
                    break;
                }
                case PairPattern.Checker:
                {
                    pairWaveTint = new Color(.74f, .59f, .31f);
                    int column = Mathf.Clamp(Mathf.RoundToInt(aim.x / 238f), -3, 3);
                    int row = Mathf.Clamp(Mathf.RoundToInt(aim.y / 125f), -1, 1);
                    for (int x = -3; x <= 3; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        if ((x + y - column - row) % 2 != 0) continue;
                        Vector2 center = new Vector2(x * 238f, y * 125f);
                        pairTiles.Add(center);
                        PaintPairTile(center, true);
                    }
                    battleMessage.text = "쐐기 격자 · 문양이 없는 타일로!";
                    break;
                }
                case PairPattern.Pounce:
                {
                    pairWaveTint = new Color(.62f, .38f, .77f);
                    float side = aim.x > 0 ? 1f : -1f;
                    Vector2 start = new Vector2(side * 870f, aim.y > 0 ? -115f : 115f);
                    Vector2 end = new Vector2(-side * 870f, aim.y * .42f);
                    // The control point pulls the middle of the charge toward the marked player height.
                    Vector2 control = new Vector2(aim.x * .58f, aim.y * 1.6f - start.y * .32f);
                    pairPaths.Add(QuadraticPairPath(start, control, end));
                    battleMessage.text = "굽은 돌진 · 보랏빛 궤도에서 벗어나세요!";
                    break;
                }
                case PairPattern.Return:
                {
                    pairWaveTint = new Color(.96f, .42f, .55f);
                    float side = aim.x > 0 ? -1f : 1f;
                    Vector2 origin = new Vector2(side * 805f, 0f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 turn = new Vector2(-side * 650f, Mathf.Clamp(aim.y + 45f * i, -112f, 112f));
                        var outward = QuadraticPairPath(origin, new Vector2(0, i * 252f), turn);
                        var inward = QuadraticPairPath(turn, new Vector2(0, i * 42f), origin);
                        var path = new Vector2[outward.Length + inward.Length - 1];
                        outward.CopyTo(path, 0);
                        System.Array.Copy(inward, 1, path, outward.Length, inward.Length - 1);
                        pairPaths.Add(path);
                    }
                    battleMessage.text = "회귀편 · 연한 선을 따라 파편이 돌아옵니다!";
                    break;
                }
            }
            foreach (var path in pairPaths) TracePairPath(path);
            battleStar.SetAsLastSibling();
        }

        static Vector2[] QuadraticPairPath(Vector2 from, Vector2 control, Vector2 to)
        {
            var path = new Vector2[13];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / (float)(path.Length - 1);
                path[i] = Vector2.Lerp(Vector2.Lerp(from, control, t), Vector2.Lerp(control, to, t), t);
            }
            return path;
        }

        void TracePairPath(Vector2[] path)
        {
            var trace = Panel("Pair attack preview", dodgeField, Vector2.zero, Vector2.zero, Color.clear);
            trace.GetComponent<Image>().enabled = false;
            laneWarnings.Add(trace.gameObject.AddComponent<CanvasGroup>());
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 segment = path[i] - path[i - 1];
                bool returning = pairPattern == PairPattern.Return && i > path.Length / 2;
                Color ink = pairWaveTint;
                ink.a = returning ? .24f : .44f;
                float width = PairProjectileSize.y * (2f * PairProjectileRadiusScale);
                var line = Panel("Projected trajectory", trace, (path[i] + path[i - 1]) * .5f,
                    new Vector2(segment.magnitude + 3f, width), ink);
                line.GetComponent<Image>().raycastTarget = false;
                line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(segment.y, segment.x) * Mathf.Rad2Deg);
            }
        }

        void PaintPairTile(Vector2 center, bool warning)
        {
            Color wash = pairWaveTint;
            wash.a = warning ? .35f : .78f;
            var tile = Panel("Stone grid seal", dodgeField, center, PairTileSize, wash);
            tile.GetComponent<Image>().raycastTarget = false;
            var mark = Picture("Stone grid glyph", tile, GetGuardProjectileArt(GuardPattern.Cross), Vector2.zero,
                new Vector2(69f, 69f), false);
            mark.color = Color.Lerp(pairWaveTint, Color.white, .58f);
            var group = tile.gameObject.AddComponent<CanvasGroup>();
            if (warning) laneWarnings.Add(group);
            else
            {
                battleBolts.Add(new BattleBolt { Body = tile, HitRadius = PairTileSize * .5f, Rectangular = true,
                    ExpiresAt = battleAge + .52f, FadingEffect = group, ArtKind = AttackArt.Stone });
                var fracture = Picture("Stone fracture", tile, GetAttackArt(AttackArt.Stone), Vector2.zero,
                    new Vector2(134f, 115f), false);
                fracture.color = WithOpacity(AttackTint(AttackArt.Stone), .62f);
                AddAttackEcho(AttackArt.Stone, center + new Vector2(-47f, 1f), new Vector2(-62f, 31f),
                    Vector2.one * 50f, .37f, .74f, -16f, -48f);
                AddAttackEcho(AttackArt.Stone, center + new Vector2(47f, 1f), new Vector2(62f, 31f),
                    Vector2.one * 43f, .42f, .74f, 19f, 52f);
            }
        }

        void FirePairWave()
        {
            if (pairPattern == PairPattern.Checker)
            {
                foreach (var tile in pairTiles) PaintPairTile(tile, false);
                return;
            }
            bool charge = pairPattern == PairPattern.Pounce;
            bool orbit = pairPattern == PairPattern.Orbit;
            float duration = charge ? 1.12f : orbit ? 1.05f : 1.20f;
            Vector2 size = PairProjectileSize;
            foreach (var path in pairPaths)
            {
                AttackArt effect = charge ? AttackArt.Claw : orbit ? AttackArt.Stone : AttackArt.Boomerang;
                var art = charge ? pairEnemies[0].Art.sprite : GetAttackArt(effect);
                var bolt = Picture("Pair attack projectile", dodgeField, art, path[0], size, false);
                bolt.preserveAspect = false;
                if (!charge) bolt.color = AttackTint(effect);
                if (charge)
                {
                    var slash = Picture("Beast claw wash", bolt.transform, GetAttackArt(effect),
                        new Vector2(-40f, 0), new Vector2(138f, 97f), false);
                    slash.color = WithOpacity(AttackTint(effect), .51f);
                }
                battleBolts.Add(new BattleBolt { Body = bolt.rectTransform, HitRadius = size * PairProjectileRadiusScale, Path = path,
                    PathStart = battleAge, PathDuration = duration, ExpiresAt = battleAge + duration, FlipAlongPath = charge,
                    ArtKind = effect });
            }
        }

        Question RollPairQuestion()
        {
            int answer = Random.Range(2, 10);
            int quotient = Random.Range(2, 8);
            int dividend = answer * quotient;
            int term = Random.Range(4, 12);
            string formula = room == 7 || Random.value < .5f
                ? $"{term} + ({dividend} ÷ ☆) = {term + quotient}"
                : $"({term} × 2) − ({dividend} ÷ ☆) = {term * 2 - quotient}";
            int[] options = { answer, answer - 1, answer + Random.Range(1, 4) };
            for (int i = options.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (options[j], options[i]) = (options[i], options[j]);
            }
            return new Question(formula, formula.Replace("☆", answer.ToString()), answer, options);
        }

        void DefeatPairForPreview()
        {
            foreach (var enemy in pairEnemies) enemy.Hp = 0;
            RefreshPairTargets();
        }
    }
}
