using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        enum BattlePhase { Menu, Target, Puzzle, Items, Resolving, Dodge, Victory, Defeat }
        enum AttackResult { Correct, Near, Miss, Timeout, Item }

        const int BaseHeroMaxHp = 24;
        const int ErvenBlessingHp = 6;
        int HeroMaxHp => BaseHeroMaxHp + (hasErvenBlessing ? ErvenBlessingHp : 0);
        const int PotionHeal = 8;
        const float AttackSeconds = 10f;
        const float DodgeSeconds = 6f;
        static readonly Vector2 FieldHalf = new Vector2(836, 192);
        static readonly Color BattleInk = new Color(.07f, .13f, .36f);
        static readonly Color Ivory = new Color(1f, .965f, .905f);
        static readonly Color StarColor = new Color(.03f, .43f, .43f);

        RectTransform battleRoot, battleField, dodgeField;
        Image battleEnemy, battleHeroFill, battleEnemyFill;
        Text battleTitle, battleTimer, battleMessage, battleFormula, battleHeroHp, battleEnemyHp;
        Button battleAttack, battleItems, battlePotion, battleBack, battleContinue;
        readonly Button[] battleBubbles = new Button[3];
        readonly List<BattleBolt> battleBolts = new();
        readonly List<CanvasGroup> laneWarnings = new();
        readonly Stack<CanvasGroup> pooledLaneWarnings = new();
        readonly Dictionary<int, Sprite> hurtSprites = new();

        BattlePhase battlePhase;
        AttackResult attackResult;
        Question battleQuestion;
        Sprite idleEnemy, hurtEnemy;
        int heroHp, enemyHp, potions, battleRound, nextWave, safeLane;
        int previousHorizontalGap, previousVerticalGap;
        int displayedBattleSeconds = -1;
        float battleClock, battleAge, hurtUntil, hurtStarted, invulnerable;
        bool verticalWave;
        bool GuardBattle => room == 5;
        int EnemyMaxHp => ChaosBattle ? 80 : GuardBattle ? 50 : room == 4 ? 40 : 30;
        string BattleEnemyName => ChaosBattle ? "혼돈의 형체" : GuardBattle ? "최초의 문지기 에르벤" : room == 4 ? "응집된 균열 슬라임" : "균열 슬라임";
        Coroutine battleRoutine;
        Text battleSpell, guardSigil;
        CanvasGroup battleSpeech;
        RectTransform battleSpeechPointer;
        Text battleSpeechText;
        float battleSpeechUntil;
        int battleSpeechTurn, battleSpeechSource = -1;
        static readonly string[] SlimeLines = {
            "꾸룩…?",
            "(슬라임이 당신을 바라보고 있다.)",
            "꾸르륵, 뽀글!",
            "(슬라임의 몸이 한껏 부풀었다가 오그라든다.)",
            "꾸욱… 꾸룩!"
        };
        static readonly string[] FusedSlimeLines = {
            "꾸우우룩… 꼬륵.",
            "(큰 슬라임 속에서 작은 기포들이 서로 밀치고 있다.)",
            "꾸룩꾸룩! 뿌그르륵!",
            "(슬라임이 당신 쪽으로 몸을 기울인다.)",
            "꾸… 꾸우욱!"
        };
        static readonly string[] GuardLines = {
            "이 문을 닫던 날, 우리 다섯은 각자의 기억을 바쳤다. 벨로안, 그날 넌 무엇을 남겼지?",
            "서재의 등불이 다섯 개였지. 밤마다 누군가 하나씩 밝히곤 했다.",
            "틈 너머의 저 목소리… 낯설지가 않아. 잠깐, 저건 내 목소리잖아.",
            "누군가 밖에서 문을 두드렸지. 그때도 내가 문을 열어서는 안 됐다.",
            "네 스승이 보낸 거냐? 그 사람도 한동안 매일 여기까지 내려왔었지.",
            "이 문을 지킨다는 약속은 기억한다. 누구와 한 약속인지는 이제 모르겠어.",
            "너는 왜 자꾸 나를 에르벤이라고 부르지? 그 이름… 어디선가 들어 봤어.",
            "저 빛은 등불이 아니다. 내가 속은 건 벌써 한 번이면 충분해.",
            "네가 쥔 회중시계… 그 초침 소리를 어디선가 들은 적이 있어. 이상하군. 한참을 잊고 있었는데, 그리웠던 것 같아.",
            "저 문턱의 금은 내가 기억하는 것보다 깊군.",
            "누가 남아서 아침을 맞자고 했더라.",
            "발소리가 하나뿐인데, 왜 둘이 있는 것 같지?",
            "그 수식은 어디에서 배웠느냐?",
            "나는 그 목소리가 돌아오길 얼마나 기다렸던가.",
            "내 손이 떨리는 건 결계 때문이겠지.",
            "아까 네가 부른 이름을 다시 생각하고 있다."
        };
        enum GuardPattern { Sweep, Rain, Cross, Seals, Fan }
        static readonly GuardPattern[] GuardOpening = { GuardPattern.Sweep, GuardPattern.Seals, GuardPattern.Fan, GuardPattern.Rain };
        static readonly GuardPattern[] GuardEnraged = { GuardPattern.Cross, GuardPattern.Fan, GuardPattern.Rain, GuardPattern.Seals, GuardPattern.Sweep };
        GuardPattern guardPattern;
        bool guardEnraged;
        int guardCrossGap;
        Vector2 fusedLaneOffset;
        Vector2 guardAim;
        readonly List<Vector2> guardSealCenters = new();
        float guardCastTime;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int victoryCodeIndex;
        int instantKillDigits;
#endif

        sealed class BattleBolt
        {
            public RectTransform Body;
            public Vector2 Velocity, HitRadius;
            public float ExpiresAt = float.PositiveInfinity;
            public CanvasGroup FadingEffect;
            public Vector2[] Path;
            public float PathStart, PathDuration;
            public bool Rectangular;
            public bool FlipAlongPath;
            public AttackArt? ArtKind;
            public float DistanceToNextBurst;
            public int BurstIndex;
        }

        void StartBattle()
        {
            BattleMusic();
            Sound("BattleStart", .67f);
            if (battleRoot == null) BuildBattleUi();
            SetBattleBackdrop(GuardBattle, ChaosBattle);
            ClearBattleHazards();
            WarmAttackEchoPool();
            roomMode = RoomMode.Battle;
            roomPanel.gameObject.SetActive(false);
            interactionText.gameObject.SetActive(false);
            fade.transform.parent.gameObject.SetActive(false);
            battleRoot.SetAsLastSibling();
            battleRoot.gameObject.SetActive(true);
            FitBattleLayout();
            heroHp = HeroMaxHp;
            enemyHp = EnemyMaxHp;
            potions = 1;
            battleRound = 0;
            guardCastTime = -10;
            guardEnraged = false;
            battleSpeechTurn = -1;
            HideBattleSpeech();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            victoryCodeIndex = 0;
            instantKillDigits = 0;
#endif
            previousHorizontalGap = previousVerticalGap = -1;
            battleQuestion = default;
            battleAge = hurtUntil = 0;
            if (PairBattle)
            {
                StartPairBattle();
                return;
            }
            if (pairEnemies != null) SetPairVisibility(false);
            idleEnemy = GuardBattle ? guardBattleIdle : slime.sprite;
            if (GuardBattle || ChaosBattle) hurtEnemy = idleEnemy;
            else if (!hurtSprites.TryGetValue(room, out hurtEnemy))
            {
                Texture2D closedEyes = RoomTexture(room == 4 ? "FusedSlimeHurt" : "SlimeHurt");
                hurtEnemy = closedEyes == null ? idleEnemy : Sprite.Create(closedEyes,
                    new Rect(0, 0, closedEyes.width, closedEyes.height), Vector2.one * .5f);
                hurtSprites.Add(room, hurtEnemy);
            }

            battleEnemy.sprite = idleEnemy;
            battleEnemyHp.gameObject.SetActive(true);
            battleEnemyFill.transform.parent.gameObject.SetActive(true);
            battleItems.gameObject.SetActive(true);
            ResizeBattleEnemy(idleEnemy);
            battleEnemy.gameObject.SetActive(true);
            if (GuardBattle && guardSigil == null)
            {
                guardSigil = Label("Erven sealing sigil", battleLayout, "✧", new Vector2(0, 272), new Vector2(390, 390), 298, Color.clear);
                guardSigil.transform.SetSiblingIndex(battleEnemy.transform.GetSiblingIndex());
            }
            if (guardSigil != null) guardSigil.gameObject.SetActive(GuardBattle);
            RefreshBattleHp();
            if (GuardBattle) battleRoutine = StartCoroutine(EnterGuardBattle());
            else ShowBattleMenu();
        }

        void ResizeBattleEnemy(Sprite sprite)
        {
            float height = ChaosBattle ? 255 : GuardBattle ? 230 : 220;
            battleEnemy.rectTransform.sizeDelta = new Vector2(height * sprite.rect.width / sprite.rect.height, height);
        }

        IEnumerator EnterGuardBattle()
        {
            SetBattlePhase(BattlePhase.Resolving, "최초의 문지기 에르벤", "지팡이의 봉인 문양이 빛난다.");
            guardCastTime = battleAge;
            yield return new WaitForSeconds(.82f);
            ShowBattleMenu();
        }

        void ShowBattleMenu()
        {
            SetBattlePhase(BattlePhase.Menu, "플레이어 턴", "공격이나 아이템을 선택하세요.");
            if (battleSpeechTurn == battleRound) return;
            battleSpeechTurn = battleRound;
            if (PairBattle)
            {
                SpeakAsPairEnemy();
                return;
            }
            string[] lines = GuardBattle ? GuardLines : room == 4 ? FusedSlimeLines : SlimeLines;
            if (ChaosBattle) lines = ChaosLines;
            if (battleRound < lines.Length) ShowBattleSpeech(lines[battleRound], new Vector2(410, 295));
        }

        void SetBattlePhase(BattlePhase next, string title, string message)
        {
            battlePhase = next;
            battleTitle.text = title;
            battleMessage.text = message;
            battleTimer.text = "";
            displayedBattleSeconds = -1;
            battleTimer.transform.parent.gameObject.SetActive(next == BattlePhase.Dodge || (next == BattlePhase.Puzzle && !libraryPractice));
            battleKeys.gameObject.SetActive(next == BattlePhase.Dodge);
            battleMessage.rectTransform.anchoredPosition = new Vector2(next == BattlePhase.Dodge ? -520 : 0, -343);
            battleMessage.rectTransform.sizeDelta = new Vector2(next == BattlePhase.Dodge ? 610 : 1180, 58);
            battleFormula.gameObject.SetActive(false);
            foreach (Button bubble in battleBubbles) bubble.gameObject.SetActive(next == BattlePhase.Puzzle);
            dodgeField.gameObject.SetActive(next == BattlePhase.Dodge);
            SetChaosArenaVisible((ChaosBattle || GuardBattle) && next == BattlePhase.Dodge);
            battlePotion.gameObject.SetActive(next == BattlePhase.Items);
            battleBack.gameObject.SetActive(next == BattlePhase.Items || next == BattlePhase.Target);
            battleContinue.gameObject.SetActive(next == BattlePhase.Defeat);
            battleAttack.interactable = next == BattlePhase.Menu;
            battleItems.interactable = !libraryPractice && next == BattlePhase.Menu;
            if (PairBattle && pairEnemies != null) RefreshPairTargets();
        }

        void StartBattleQuestion()
        {
            if (battlePhase != BattlePhase.Menu) return;
            if (libraryPractice) { StartPracticeQuestion(); return; }
            if (PairBattle)
            {
                pairTarget = -1;
                SetBattlePhase(BattlePhase.Target, "공격 대상 선택", "공격할 몬스터를 클릭하세요.  ·  1 / 2");
                return;
            }
            BeginBattleQuestion();
        }

        void BeginBattleQuestion()
        {
            Question next = RollBattleQuestion();
            // Avoid repeating the complete equation on adjacent turns.
            while (next.Formula == battleQuestion.Formula) next = RollBattleQuestion();
            battleQuestion = next;
            SetBattlePhase(BattlePhase.Puzzle, "수식 공격", "빈칸에 들어갈 버블을 하나 고르세요.");
            battleFormula.gameObject.SetActive(true);
            battleFormula.text = next.Formula;
            battleFormula.color = BattleInk;
            battleClock = AttackSeconds;
            UpdateBattleTimer();
            for (int i = 0; i < battleBubbles.Length; i++)
                battleBubbles[i].GetComponentInChildren<Text>().text = next.Options[i].ToString();
        }

        Question RollBattleQuestion()
        {
            if (ChaosBattle) return RollChaosQuestion();
            if (PairBattle) return RollPairQuestion();
            int answer = Random.Range(2, GuardBattle ? 20 : room == 4 ? 13 : 10);
            int first = Random.Range(1, 10);
            int third = Random.Range(1, 7);
            string expression;
            int target;
            if (room == 3)
            {
                target = first + answer;
                expression = Random.value < .5f ? $"{first} + ☆" : $"☆ + {first}";
            }
            else
            {
                switch (Random.Range(0, 3))
                {
                    case 0:
                        target = first + answer - third;
                        if (target < 1) { first += 1 - target; target = 1; }
                        expression = $"{first} + ☆ − {third}";
                        break;
                    case 1:
                        first += answer;
                        target = first - answer + third;
                        expression = $"{first} − ☆ + {third}";
                        break;
                    default:
                        third = Mathf.Min(third, answer - 1);
                        target = answer - third + first;
                        expression = $"☆ − {third} + {first}";
                        break;
                }
            }

            int[] options = { answer, answer + (Random.value < .5f ? -1 : 1), answer + Random.Range(2, 5) };
            for (int i = options.Length - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (options[i], options[swap]) = (options[swap], options[i]);
            }

            string formula = $"{expression} = {target}";
            return new Question(formula, formula.Replace("☆", answer.ToString()), answer, options);
        }

        void ResolveBattleAnswer(int? choice)
        {
            if (libraryPractice) { ResolvePracticeAnswer(choice); return; }
            if (battlePhase != BattlePhase.Puzzle) return;
            int difference = choice.HasValue ? Mathf.Abs(choice.Value - battleQuestion.Answer) : int.MaxValue;
            attackResult = !choice.HasValue ? AttackResult.Timeout :
                difference == 0 ? AttackResult.Correct : difference == 1 ? AttackResult.Near : AttackResult.Miss;
            int damage = attackResult == AttackResult.Correct ? 10 : attackResult == AttackResult.Near ? 4 : 0;
            Sound(attackResult == AttackResult.Correct ? "Correct" : "Wrong", .53f);
            string message = attackResult switch
            {
                AttackResult.Correct => "정답!  피해 10",
                AttackResult.Near => $"오답 · 정답은 {battleQuestion.Answer}  |  약한 공격",
                AttackResult.Timeout => $"시간 초과 · 정답은 {battleQuestion.Answer}  |  공격 실패",
                _ => $"오답 · 정답은 {battleQuestion.Answer}  |  공격 실패"
            };

            SetBattlePhase(BattlePhase.Resolving, "수식 공격", message);
            battleFormula.gameObject.SetActive(true);
            battleFormula.text = choice.HasValue ? battleQuestion.Formula.Replace("☆", choice.Value.ToString()) : battleQuestion.Formula;
            battleFormula.color = attackResult == AttackResult.Correct ? StarColor : new Color(.57f, .16f, .22f);
            battleRoutine = StartCoroutine(PairBattle ? PlayPairAttack(damage) : PlayBattleAttack(damage));
        }

        IEnumerator PlayPlayerSpell(Vector2 target)
        {
            Sound("Cast", .71f);
            var fx = battleSpell = Label("Player spell", battleLayout, "✦", new Vector2(0, -5), new Vector2(125, 125), 94, StarColor);
            Vector2 from = fx.rectTransform.anchoredPosition;
            for (float t = 0; t < .28f; t += Time.deltaTime)
            {
                fx.rectTransform.anchoredPosition = Vector2.Lerp(from, target, t / .28f);
                fx.rectTransform.localScale = Vector3.one * Mathf.Lerp(.55f, 1.1f, t / .28f);
                yield return null;
            }
            Destroy(fx.gameObject);
            battleSpell = null;
        }

        IEnumerator PlayBattleAttack(int damage)
        {
            if (damage > 0)
            {
                yield return PlayPlayerSpell(new Vector2(0, 232));
                int actual = Mathf.Min(enemyHp, damage);
                enemyHp -= actual;
                Sound("Impact", .69f);
                StartCoroutine(ShowBattleDamage(actual, true));
                hurtStarted = battleAge;
                hurtUntil = battleAge + .43f;
                RefreshBattleHp();
            }

            yield return new WaitForSeconds(.55f);
            if (enemyHp == 0)
            {
                yield return FinishMonsterVictory();
                yield break;
            }
            if (GuardBattle && !guardEnraged && enemyHp <= EnemyMaxHp / 2)
            {
                guardEnraged = true;
                SetBattlePhase(BattlePhase.Resolving, "갈라지는 봉인", "문지기가 지팡이를 고쳐 쥔다. 봉인과 파편의 예고를 살피세요.");
                guardCastTime = battleAge;
                yield return new WaitForSeconds(1.0f);
            }

            BeginBattleDodge();
        }

        IEnumerator FinishMonsterVictory()
        {
            ShowBattleResult(true);
            if (GuardBattle || ChaosBattle)
            {
                ShowBattleSpeech(GuardBattle ? "그 이름을… 한 번만 더 불러 주겠나." :
                    "형체가 무너져도… 마지막 문이 닫히기 전까진 끝나지 않아.", new Vector2(410, 295));
                yield return new WaitForSeconds(3.15f);
            }
            if (!PairBattle)
            {
                Color before = battleEnemy.color;
                for (float t = 0; t < .45f; t += Time.deltaTime)
                {
                    battleEnemy.color = WithOpacity(before, 1f - t / .45f);
                    yield return null;
                }
                battleEnemy.gameObject.SetActive(false);
            }
            else yield return new WaitForSeconds(1.05f);
            EndBattleVictory();
        }

        IEnumerator ShowBattleDamage(int amount, bool enemy, float targetX = 0)
        {
            Vector2 from = enemy ? new Vector2(targetX + 150, 235) : new Vector2(-670, -366);
            var damage = Label("HP lost", battleLayout, $"-{amount} HP", from, new Vector2(210, 56),
                38, new Color(.55f, .10f, .19f));
            damage.GetComponent<Outline>().effectColor = Color.white;
            for (float t = 0; t < .8f; t += Time.unscaledDeltaTime)
            {
                damage.rectTransform.anchoredPosition = from + Vector2.up * (t * 72);
                Color color = damage.color;
                color.a = Mathf.Clamp01((.8f - t) / .25f);
                damage.color = color;
                yield return null;
            }
            Destroy(damage.gameObject);
        }

        void OpenBattleItems()
        {
            if (battlePhase != BattlePhase.Menu) return;
            SetBattlePhase(BattlePhase.Items, "아이템", potions == 0 ? "남은 회복 물약이 없어요." : "회복 물약으로 HP를 최대 8 회복해요.");
            battlePotion.GetComponentInChildren<Text>().text = $"회복 물약  ×{potions}";
            battlePotion.interactable = potions > 0 && heroHp < HeroMaxHp;
            if (heroHp == HeroMaxHp && potions > 0) battleMessage.text = "HP가 가득 차 있어요.";
        }

        void UseBattlePotion()
        {
            if (battlePhase != BattlePhase.Items || potions == 0 || heroHp == HeroMaxHp) return;
            potions--;
            int restored = Mathf.Min(PotionHeal, HeroMaxHp - heroHp);
            heroHp += restored;
            RefreshBattleHp();
            attackResult = AttackResult.Item;
            SetBattlePhase(BattlePhase.Resolving, "아이템", $"HP를 {restored} 회복했어요.");
            battleRoutine = StartCoroutine(DodgeAfterItem());
        }

        IEnumerator DodgeAfterItem()
        {
            yield return new WaitForSeconds(.55f);
            BeginBattleDodge();
        }

        void BeginBattleDodge()
        {
            SetBattlePhase(BattlePhase.Dodge, "공격 피하기", "별을 움직여 비어 있는 길로 피하세요.");
            battleClock = CurrentDodgeSeconds;
            invulnerable = 0;
            nextWave = 0;
            battleStar.anchoredPosition = Vector2.zero;
            battleStar.localScale = Vector3.one;
            battleStarOpacity.alpha = 1f;
            UpdateBattleTimer();
            if (!ChaosBattle && !GuardBattle) ShowLaneWarning();
        }

        void UpdateBattle(Keyboard keyboard)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (CheckBattleVictoryCode(keyboard)) return;
#endif
            FitBattleLayout();
            battleAge += Time.deltaTime;
            if (PairBattle) UpdatePairBattle(keyboard);
            else AnimateBattleEnemy();
            if (battleSpeech != null && battleSpeech.gameObject.activeSelf)
            {
                float remaining = battleSpeechUntil - battleAge;
                battleSpeech.alpha = Mathf.Clamp01(remaining / .25f);
                if (remaining <= 0) HideBattleSpeech();
            }
            if (battlePhase == BattlePhase.Items && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                ShowBattleMenu();
            if (battlePhase != BattlePhase.Puzzle && battlePhase != BattlePhase.Dodge) return;
            battleClock = Mathf.Max(0, battleClock - Time.deltaTime);
            UpdateBattleTimer();
            if (battlePhase == BattlePhase.Dodge) UpdateBattleDodge(keyboard);
            else if (battleClock <= 0) ResolveBattleAnswer(null);
        }

        void ShowBattleSpeech(string line, Vector2 position, int source = -1)
        {
            if (battleSpeech == null)
            {
                var card = BattleFrame("Monster speech bubble", battleLayout, position, new Vector2(660, 150),
                    new Color(.54f, .43f, .66f), new Color(.98f, .95f, .89f, .98f));
                battleSpeechPointer = Panel("Speech pointer", card, new Vector2(-322, -48), new Vector2(20, 20),
                    new Color(.98f, .95f, .89f));
                battleSpeechPointer.localRotation = Quaternion.Euler(0, 0, 45);
                foreach (var graphic in card.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
                battleSpeechText = Label("Spoken line", card, "", Vector2.zero, new Vector2(600, 112), 24, BattleInk);
                battleSpeechText.alignment = TextAnchor.MiddleCenter;
                battleSpeechText.horizontalOverflow = HorizontalWrapMode.Wrap;
                battleSpeechText.verticalOverflow = VerticalWrapMode.Overflow;
                battleSpeech = card.gameObject.AddComponent<CanvasGroup>();
                battleSpeech.blocksRaycasts = false;
            }
            battleSpeechText.text = line;
            int explicitLines = line.Split('\n').Length;
            int wrappedLines = Mathf.Max(1, Mathf.CeilToInt(line.Length / 26f));
            float estimatedHeight = Mathf.Max(explicitLines, wrappedLines) * 31f + 8f;
            float textHeight = Mathf.Clamp(estimatedHeight, 48f, 240f);
            float bubbleWidth = Mathf.Clamp(300f + Mathf.Min(line.Length, 34) * 10f, 360f, 660f);
            float textWidth = bubbleWidth - 60f;
            float cardHeight = textHeight + 38f;
            var cardRect = (RectTransform)battleSpeech.transform;
            cardRect.sizeDelta = new Vector2(bubbleWidth, cardHeight);
            var borderRect = cardRect.Find("Iridescent outline") as RectTransform;
            if (borderRect != null) borderRect.sizeDelta = cardRect.sizeDelta;
            var surfaceRect = cardRect.Find("Paper surface") as RectTransform;
            if (surfaceRect != null) surfaceRect.sizeDelta = cardRect.sizeDelta - Vector2.one * 8f;
            battleSpeechText.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);
            battleSpeechText.color = line.StartsWith("(") ? new Color(.35f, .30f, .45f) : BattleInk;
            battleSpeechPointer.anchoredPosition = new Vector2(position.x < 0 ? bubbleWidth * .5f - 8f : -bubbleWidth * .5f + 8f,
                -cardHeight * .5f + 12f);
            ((RectTransform)battleSpeech.transform).anchoredPosition = position;
            battleSpeech.transform.SetAsLastSibling();
            battleSpeechSource = source;
            battleSpeechUntil = battleAge + 3.6f;
            battleSpeech.alpha = 1f;
            battleSpeech.gameObject.SetActive(true);
        }

        void HideBattleSpeech()
        {
            battleSpeechSource = -1;
            if (battleSpeech != null) battleSpeech.gameObject.SetActive(false);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool CheckBattleVictoryCode(Keyboard keyboard)
        {
            if (keyboard == null || battlePhase == BattlePhase.Victory) return false;
            bool one = keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame;
            char digit = keyboard.digit7Key.wasPressedThisFrame || keyboard.numpad7Key.wasPressedThisFrame ? '7' :
                keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame ? '8' : '\0';
            if (!keyboard.anyKey.wasPressedThisFrame && !one && digit == '\0') return false;
            instantKillDigits = one ? instantKillDigits + 1 : 0;
            const string code = "7788";
            if (digit == code[victoryCodeIndex]) victoryCodeIndex++;
            else victoryCodeIndex = digit == '7' ? (victoryCodeIndex == 2 ? 2 : 1) : 0;
            if (victoryCodeIndex != code.Length && instantKillDigits < 4) return false;

            victoryCodeIndex = 0;
            instantKillDigits = 0;
            if (battleRoutine != null) StopCoroutine(battleRoutine);
            if (battleSpell != null) Destroy(battleSpell.gameObject);
            battleSpell = null;
            enemyHp = 0;
            if (PairBattle) DefeatPairForPreview();
            else RefreshBattleHp();
            battleRoutine = StartCoroutine(FinishMonsterVictory());
            return true;
        }
#endif

        void ShowLaneWarning()
        {
            Sound("Warning", .30f);
            if (ChaosBattle) { WarnChaosWave(); return; }
            if (PairBattle)
            {
                WarnPairWave();
                return;
            }
            if (GuardBattle)
            {
                var rotation = guardEnraged ? GuardEnraged : GuardOpening;
                guardPattern = rotation[(nextWave + battleRound) % rotation.Length];
                if (guardPattern == GuardPattern.Seals || guardPattern == GuardPattern.Fan)
                {
                    WarnGuardSpecial();
                    return;
                }
            }
            bool cross = GuardBattle && guardPattern == GuardPattern.Cross;
            if (room == 4)
                fusedLaneOffset = new Vector2(Random.Range(-54f, 55f), Random.Range(-21f, 22f));
            verticalWave = GuardBattle ? guardPattern == GuardPattern.Rain : room == 4 && (nextWave + battleRound) % 2 == 0;
            int count = verticalWave ? 9 : 5;
            if (verticalWave)
            {
                safeLane = ChooseVerticalGap(SafeLaneWidth, previousVerticalGap);
                previousVerticalGap = safeLane;
            }
            else
            {
                safeLane = ChooseBattleGap(0, count - SafeLaneWidth + 1, previousHorizontalGap);
                previousHorizontalGap = safeLane;
            }
            DrawBattleLaneWarnings(verticalWave, safeLane);
            if (cross)
            {
                guardCrossGap = ChooseVerticalGap(SafeLaneWidth, previousVerticalGap);
                previousVerticalGap = guardCrossGap;
                DrawBattleLaneWarnings(true, guardCrossGap);
            }
            battleStar.transform.SetAsLastSibling();
            battleMessage.text = cross ? "교차 봉인 · 가로와 세로가 모두 비어 있는 칸으로!" :
                verticalWave ? "낙하 예고 · 세로로 비어 있는 틈을 찾으세요." :
                GuardBattle ? "지팡이 휩쓸기 · 색이 없는 줄로 이동하세요." : "물결 예고 · 색이 없는 줄로 이동하세요.";
        }

        void DrawBattleLaneWarnings(bool vertical, int gap)
        {
            int count = vertical ? 9 : 5;
            for (int i = 0; i < count; i++)
            {
                if (IsSafeLane(i, gap)) continue;
                float width = vertical ? (GuardBattle ? 192f : 180f) : (GuardBattle ? 82f : 66f);
                var size = vertical ? new Vector2(width, FieldHalf.y * 2) : new Vector2(FieldHalf.x * 2, width);
                if (GuardBattle) size = Vector2.Scale(size, ChaosArenaScale);
                var position = vertical ? new Vector2(LaneCoordinate(i, true), 0) : new Vector2(0, LaneCoordinate(i, false));
                var warning = BattleLaneWarning(position, size, vertical, LaneColor(vertical));
                laneWarnings.Add(warning);
                if (GuardBattle) DecorateGuardLane(warning.transform, vertical);
            }
        }

        static int ChooseBattleGap(int first, int count, int previous)
        {
            bool excludePrevious = previous >= first && previous < first + count;
            int lane = first + Random.Range(0, count - (excludePrevious ? 1 : 0));
            return excludePrevious && lane >= previous ? lane + 1 : lane;
        }

        int ChooseVerticalGap(int width, int previous)
        {
            int last = 9 - width;
            // Room 4 should make the player cross the arena instead of letting
            // the safe gap follow the star's current position.
            if (room == 4)
            {
                int edge = previous <= 0 ? last : 0;
                return edge;
            }
            float center = 4f - (width - 1) * .5f;
            float x = battleStar.anchoredPosition.x / (GuardBattle ? ChaosArenaScale.x : 1f);
            int nearest = Mathf.Clamp(Mathf.RoundToInt(x / 196f + center), 0, last);
            int first = Mathf.Clamp(nearest - 1, 0, last - 2);
            return ChooseBattleGap(first, 3, previous);
        }

        float LaneCoordinate(int index, bool vertical)
        {
            float value = vertical ? (index - 4) * 196f : (index - 2) * 75f;
            if (room == 4) value += vertical ? fusedLaneOffset.x : fusedLaneOffset.y;
            if (GuardBattle) value *= vertical ? ChaosArenaScale.x : ChaosArenaScale.y;
            return value;
        }

        int SafeLaneWidth => GuardBattle && guardEnraged && guardPattern != GuardPattern.Cross ? 1 : 2;

        bool IsSafeLane(int index, int gap) => index >= gap && index < gap + SafeLaneWidth;

        static readonly Color SweepColor = new Color(.09f, .60f, .52f);
        static readonly Color RainColor = new Color(.18f, .56f, .91f);
        static readonly Color SealColor = new Color(.90f, .29f, .35f);
        static readonly Color ShardColor = new Color(.89f, .54f, .11f);
        static readonly Color CrossColor = new Color(.66f, .31f, .83f);

        Color LaneColor(bool vertical) =>
            GuardBattle && guardPattern == GuardPattern.Cross ? CrossColor : vertical ? RainColor : SweepColor;

        void FireBattleWave()
        {
            Sound("EnemyAttack", .59f);
            ClearLaneWarnings();
            if (ChaosBattle)
            {
                FireChaosWave();
                battleStar.SetAsLastSibling();
                return;
            }
            if (PairBattle)
            {
                FirePairWave();
                battleStar.SetAsLastSibling();
                return;
            }
            float direction = (nextWave + battleRound) % 2 == 0 ? 1 : -1;
            if (room == 3) direction = 1;
            if (GuardBattle) guardCastTime = battleAge;
            if (GuardBattle && (guardPattern == GuardPattern.Seals || guardPattern == GuardPattern.Fan))
                FireGuardSpecial();
            else
            {
                FireBattleLanes(verticalWave, safeLane, direction);
                if (GuardBattle && guardPattern == GuardPattern.Cross) FireBattleLanes(true, guardCrossGap, -direction);
            }
            battleStar.transform.SetAsLastSibling();
            battleMessage.text = "방향키로 별 이동";
        }

        const float GuardSealRadius = 250f;
        static readonly float[] GuardFanHeights = { -130f, 0f, 130f };

        Vector2 GuardFanOrigin(float height)
        {
            // Fire from the far wall so the warning has room to show the incoming paths.
            float side = guardAim.x < 0 ? 1 : -1;
            return new Vector2(side * (FieldHalf.x + 20), height);
        }

        void WarnGuardSpecial()
        {
            guardAim = battleStar.anchoredPosition;
            if (guardPattern == GuardPattern.Seals)
            {
                guardSealCenters.Clear();
                guardSealCenters.Add(guardAim);
                foreach (var center in guardSealCenters)
                {
                    var marker = Picture("Seal burst warning", dodgeField, GetGuardSealArt(), center,
                        Vector2.one * (GuardSealRadius * 2f), false);
                    marker.color = SealColor;
                    var mark = Label("Seal warning center", marker.transform, "✧", Vector2.zero,
                        new Vector2(110, 110), 68, new Color(.98f, .83f, 1f));
                    mark.GetComponent<Outline>().effectColor = new Color(.27f, .08f, .40f);
                    laneWarnings.Add(marker.gameObject.AddComponent<CanvasGroup>());
                }
                battleMessage.text = "봉인 폭발 · 바닥에 새겨진 원 밖으로!";
            }
            else
            {
                foreach (float height in GuardFanHeights)
                {
                    Vector2 origin = GuardFanOrigin(height);
                    Vector2 ray = (guardAim - origin).normalized;
                    float length = FieldHalf.x * 4f;
                    var line = Panel("Shard warning ray", dodgeField, origin + ray * (length * .5f),
                        new Vector2(length, 41f), new Color(ShardColor.r, ShardColor.g, ShardColor.b, .48f));
                    line.GetComponent<Image>().raycastTarget = false;
                    line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg);
                    var warning = line.gameObject.AddComponent<CanvasGroup>();
                    laneWarnings.Add(warning);
                    for (int i = 1; i <= 4; i++)
                    {
                        var arrow = Picture("Shard trajectory arrow", line, GetGuardProjectileArt(GuardPattern.Fan),
                            new Vector2(-length * .5f + 255 * i, 0), new Vector2(60, 34), false);
                        arrow.color = ShardColor;
                    }
                }
                battleMessage.text = "파편 일제사격 · 빛나는 궤도 사이로!";
            }
            battleStar.SetAsLastSibling();
        }

        void FireGuardSpecial()
        {
            if (guardPattern == GuardPattern.Seals)
            {
                foreach (var center in guardSealCenters)
                {
                    var burst = Picture("Seal burst", dodgeField, GetAttackArt(AttackArt.Seal), center,
                        Vector2.one * (GuardSealRadius * 2f), false);
                    burst.color = AttackTint(AttackArt.Seal);
                    var glow = Picture("Seal eruption glow", burst.transform, battleRoundSprite, Vector2.zero,
                        Vector2.one * (GuardSealRadius * 1.88f), false);
                    glow.color = WithOpacity(AttackTint(AttackArt.Seal), .16f);
                    Label("Burst flare", burst.transform, "✦", Vector2.zero,
                        new Vector2(150, 150), 95, new Color(1f, .89f, .98f));
                    battleBolts.Add(new BattleBolt { Body = burst.rectTransform, HitRadius = Vector2.one * GuardSealRadius,
                        ExpiresAt = battleAge + .48f, FadingEffect = burst.gameObject.AddComponent<CanvasGroup>(),
                        ArtKind = AttackArt.Seal });
                    AddAttackEcho(AttackArt.Seal, center, Vector2.zero, Vector2.one * (GuardSealRadius * 2f), .31f, .51f, 12f, 24f);
                }
                return;
            }

            foreach (float height in GuardFanHeights)
            {
                Vector2 origin = GuardFanOrigin(height);
                Vector2 direction = (guardAim - origin).normalized;
                Vector2 size = new Vector2(61f, 42f);
                var shardBolt = PaintedAttackBody(AttackArt.Dart, origin, size, direction, ShardColor);
                battleBolts.Add(new BattleBolt { Body = shardBolt, Velocity = direction * 1370f, HitRadius = size * .5f,
                    ArtKind = AttackArt.Dart });
            }
        }

        void FireBattleLanes(bool vertical, int gap, float direction)
        {
            int count = vertical ? 9 : 5;
            float speed = vertical ? (GuardBattle ? 630f : 510f) : GuardBattle ? 1350f : room == 4 ? 1140f : 1110f;
            for (int i = 0; i < count; i++)
            {
                if (IsSafeLane(i, gap)) continue;
                Vector2 half = GuardBattle ? chaosArenaHalf : FieldHalf;
                Vector2 from = vertical
                    ? new Vector2(LaneCoordinate(i, true), direction * (half.y + 22))
                    : new Vector2(-direction * (half.x + 22), LaneCoordinate(i, false));
                Vector2 velocity = vertical ? Vector2.down * direction * speed : Vector2.right * direction * speed;
                Vector2 size = vertical ? new Vector2(180, 35) : new Vector2(52, 66);
                AttackArt art = GuardBattle ? GuardAttackArt(guardPattern, vertical) :
                    vertical ? AttackArt.Crystal : room == 4 ? AttackArt.Slime : AttackArt.Foam;
                Vector2 visualSize = vertical ? new Vector2(176f, 62f) : new Vector2(89f, 73f);
                if (GuardBattle) visualSize = Vector2.Scale(visualSize, ChaosArenaScale);
                var bolt = PaintedAttackBody(art, from, visualSize, velocity.normalized, LaneColor(vertical));
                Vector2 radius = GuardBattle
                    ? Vector2.Scale(vertical ? new Vector2(100f, 33f) : new Vector2(45f, 45f), ChaosArenaScale)
                    : size * .49f + Vector2.one * 11;
                battleBolts.Add(new BattleBolt { Body = bolt, Velocity = velocity, HitRadius = radius, ArtKind = art });
            }
        }

        void UpdateBattleDodge(Keyboard keyboard)
        {
            UpdateAttackEchoes();
            float dt = Time.deltaTime;
            float elapsed = CurrentDodgeSeconds - battleClock;
            if (battleClock <= 0)
            {
                ClearBattleHazards();
                battleRound++;
                ShowBattleMenu();
                return;
            }

            Vector2 priorMarker = MoveBattleStar(keyboard);
            invulnerable = Mathf.Max(0, invulnerable - dt);
            battleStarOpacity.alpha = invulnerable > 0 && Mathf.FloorToInt(invulnerable * 20) % 2 == 0 ? .38f : 1f;

            for (int i = battleBolts.Count - 1; i >= 0; i--)
            {
                BattleBolt bolt = battleBolts[i];
                if (battleAge >= bolt.ExpiresAt)
                {
                    Destroy(bolt.Body.gameObject);
                    battleBolts.RemoveAt(i);
                    continue;
                }
                if (bolt.FadingEffect != null)
                    bolt.FadingEffect.alpha = Mathf.Clamp01((bolt.ExpiresAt - battleAge) / .15f);
                bool contact = AdvanceBattleBolt(bolt, priorMarker, dt, out bool outside);
                if (contact && invulnerable <= 0)
                {
                    int baseDamage = ChaosBattle ? (ChaosPhase == 3 ? 4 : 3) :
                        GuardBattle ? 3 : Mathf.RoundToInt(BaseHeroMaxHp * .10f);
                    int damage = attackResult == AttackResult.Timeout ? Mathf.CeilToInt(baseDamage * 1.5f) :
                        attackResult == AttackResult.Near || attackResult == AttackResult.Miss ? baseDamage + 1 : baseDamage;
                    if (room == 8 && (attackResult == AttackResult.Near || attackResult == AttackResult.Miss || attackResult == AttackResult.Timeout))
                        damage++;
                    int actual = Mathf.Min(heroHp, damage);
                    heroHp -= actual;
                    Sound("Damage", .78f);
                    if (bolt.ArtKind is AttackArt art)
                        AddAttackEcho(art, battleStar.anchoredPosition, Vector2.up * 33f,
                            Vector2.one * 94f, .30f, .85f, 18f, 42f);
                    StartCoroutine(ShowBattleDamage(actual, false));
                    invulnerable = .8f;
                    RefreshBattleHp();
                    if (heroHp == 0) { ShowBattleResult(false); return; }
                }
                if (contact || outside)
                {
                    Destroy(bolt.Body.gameObject);
                    battleBolts.RemoveAt(i);
                }
            }

            bool finalFrenzy = ChaosBattle && ChaosPhase == 3;
            if (nextWave >= 3) return;
            float waveStart = nextWave * (finalFrenzy ? 1.75f : 2f);
            if (elapsed < waveStart) return;
            if ((ChaosBattle || GuardBattle) && ResizeChaosArenaForWave(elapsed - waveStart)) return;
            if (laneWarnings.Count == 0)
            {
                ShowLaneWarning();
                if (ChaosBattle || GuardBattle) chaosWarningStarted = battleAge;
            }
            float warningOpacity = .60f + .40f * Mathf.PingPong((elapsed - waveStart) * 3.2f, 1f);
            foreach (var warning in laneWarnings) warning.alpha = warningOpacity;
            float warningSeconds = ChaosBattle ? (finalFrenzy ? .53f : .65f) :
                room == 8 ? .66f : room == 7 ? .71f : GuardBattle ? 1f : .77f;
            if ((ChaosBattle || GuardBattle ? battleAge - chaosWarningStarted : elapsed - waveStart) >= warningSeconds)
            {
                FireBattleWave();
                nextWave++;
            }
        }

        Vector2 MoveBattleStar(Keyboard keyboard)
        {
            Vector2 input = Vector2.zero;
            if (keyboard != null)
            {
                input.x = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y = (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0);
            }
            Vector2 prior = battleStar.anchoredPosition;
            Vector2 position = prior + Vector2.ClampMagnitude(input, 1) * 690 * Time.deltaTime;
            Vector2 bounds = ChaosBattle || GuardBattle ? chaosArenaHalf : FieldHalf;
            battleStar.anchoredPosition = ClampBattleStar(position, bounds);
            battleStar.localScale = Vector3.one * (1 + .045f * Mathf.Sin(battleAge * (input == Vector2.zero ? 5f : 12f)));
            return prior;
        }

        static Vector2 ClampBattleStar(Vector2 position, Vector2 bounds) =>
            new Vector2(Mathf.Clamp(position.x, -bounds.x + 20f, bounds.x - 20f),
                Mathf.Clamp(position.y, -bounds.y + 20f, bounds.y - 20f));

        bool AdvanceBattleBolt(BattleBolt bolt, Vector2 priorMarker, float dt, out bool outside)
        {
            Vector2 previous = bolt.Body.anchoredPosition;
            Vector2 next = previous + bolt.Velocity * dt;
            if (bolt.Path != null)
            {
                float sample = Mathf.Clamp01((battleAge - bolt.PathStart) / bolt.PathDuration) * (bolt.Path.Length - 1);
                int index = Mathf.Min((int)sample, bolt.Path.Length - 2);
                next = Vector2.Lerp(bolt.Path[index], bolt.Path[index + 1], sample - index);
                Vector2 direction = next - previous;
                if (direction.sqrMagnitude > .001f)
                {
                    if (bolt.FlipAlongPath)
                        bolt.Body.localScale = new Vector3(direction.x > 0 ? -1f : 1f, 1f, 1f);
                    else
                        bolt.Body.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                }
            }
            bolt.Body.anchoredPosition = next;
            AnimatePaintedBolt(bolt, previous, next);
            outside = bolt.Path == null && (Mathf.Abs(next.x) > FieldHalf.x + 45 || Mathf.Abs(next.y) > FieldHalf.y + 45);
            if (bolt.Rectangular)
            {
                Vector2 offsetFromTile = battleStar.anchoredPosition - next;
                return Mathf.Abs(offsetFromTile.x) <= bolt.HitRadius.x && Mathf.Abs(offsetFromTile.y) <= bolt.HitRadius.y;
            }
            // Sweep the relative motion in normalized ellipse coordinates.
            Vector2 inverseRadius = new Vector2(1 / bolt.HitRadius.x, 1 / bolt.HitRadius.y);
            Vector2 offset = Vector2.Scale(previous - priorMarker, inverseRadius);
            Vector2 segment = Vector2.Scale(next - battleStar.anchoredPosition, inverseRadius) - offset;
            float nearest = segment.sqrMagnitude > 0 ? Mathf.Clamp01(-Vector2.Dot(offset, segment) / segment.sqrMagnitude) : 0;
            return (offset + segment * nearest).sqrMagnitude <= 1;
        }

        void ClearLaneWarnings()
        {
            foreach (var warning in laneWarnings)
            {
                if (warning == null) continue;
                warning.gameObject.SetActive(false);
                if (!GuardBattle && warning.transform.childCount == 2)
                    pooledLaneWarnings.Push(warning);
                else
                    Destroy(warning.gameObject);
            }
            laneWarnings.Clear();
        }

        void ClearBattleHazards()
        {
            ClearLaneWarnings();
            ClearAttackEchoes();
            foreach (BattleBolt bolt in battleBolts) Destroy(bolt.Body.gameObject);
            battleBolts.Clear();
        }

        void ShowBattleResult(bool victory)
        {
            if (!victory || !GuardBattle)
                Sound(victory ? "Victory" : "Defeat", .77f);
            HideBattleSpeech();
            ClearBattleHazards();
            SetBattlePhase(victory ? BattlePhase.Victory : BattlePhase.Defeat,
                victory ? "전투 승리" : "게임 오버",
                victory ? "봉인이 풀렸어요.  " + battleQuestion.Review : "제자의 HP가 모두 떨어졌어요.");
            battleContinue.GetComponentInChildren<Text>().text = "재도전";
        }

        void ContinueBattleResult()
        {
            if (battlePhase == BattlePhase.Defeat) StartBattle();
        }

        void EndBattleVictory()
        {
            ExplorationMusic(room);
            HideBattleSpeech();
            battleRoot.gameObject.SetActive(false);
            fade.transform.parent.gameObject.SetActive(true);
            roomMode = RoomMode.Explore;
            if (ChaosBattle) BeginCoreClimax();
            else if (GuardBattle) BeginErvenPurification();
            else if (PairBattle) CompletePairEncounter();
            else
            {
                slime.gameObject.SetActive(false);
                OpenRoomDoor();
            }
        }

        void RefreshBattleHp()
        {
            battleHeroHp.text = $"HP {heroHp} / {HeroMaxHp}";
            battleEnemyHp.text = $"{BattleEnemyName}   HP {enemyHp} / {EnemyMaxHp}";
            battleHeroFill.fillAmount = (float)heroHp / HeroMaxHp;
            battleEnemyFill.fillAmount = (float)enemyHp / EnemyMaxHp;
        }

        void UpdateBattleTimer()
        {
            int seconds = Mathf.CeilToInt(battleClock);
            if (displayedBattleSeconds == seconds) return;
            displayedBattleSeconds = seconds;
            battleTimer.text = seconds + "초";
        }

        void AnimateBattleEnemy()
        {
            if (!battleEnemy.gameObject.activeSelf) return;
            if (battlePhase == BattlePhase.Victory) return;
            if (GuardBattle) { AnimateErvenGuard(); return; }
            if (ChaosBattle && enemyHp > 0) { AnimateChaos(); return; }
            float breath = Mathf.Sin(battleAge * 3.4f);
            bool hurt = battleAge < hurtUntil;
            float recoil = hurt ? Mathf.Sin((battleAge - hurtStarted) * 64) * (hurtUntil - battleAge) / .43f : 0;
            bool windingUp = battlePhase == BattlePhase.Dodge && laneWarnings.Count > 0;
            var rect = battleEnemy.rectTransform;
            rect.anchoredPosition = new Vector2(recoil * 24, 167 + breath * 4 - (windingUp ? 9 : 0));
            rect.localScale = new Vector3(1 + breath * .027f + (windingUp ? .045f : 0), 1 - breath * .034f - (windingUp ? .08f : 0), 1);
            rect.localRotation = Quaternion.Euler(0, 0, recoil * 5);
            battleEnemy.sprite = hurt ? hurtEnemy : idleEnemy;
            if (!(battlePhase == BattlePhase.Resolving && enemyHp == 0 && !hurt))
                battleEnemy.color = hurt ? new Color(1, .84f, .92f) : windingUp ? new Color(.87f, .78f, 1) : Color.white;
        }

        void AnimateErvenGuard()
        {
            if (enemyHp == 0)
            {
                guardSigil.color = Color.clear;
                return;
            }
            bool hurt = battleAge < hurtUntil;
            bool warning = battlePhase == BattlePhase.Dodge && laneWarnings.Count > 0;
            float cast = Mathf.Clamp01((battleAge - guardCastTime) / .48f);
            float lunge = Mathf.Sin(cast * Mathf.PI);
            float glow = warning ? .17f + .09f * Mathf.Sin(battleAge * 8) : lunge * .38f;
            guardSigil.color = new Color(.59f, .37f, .80f, glow);
            guardSigil.rectTransform.localScale = Vector3.one * (1f + lunge * .28f);
            guardSigil.rectTransform.localRotation = Quaternion.Euler(0, 0, battleAge * 20f);
            bool attack = !hurt && (warning || cast < 1);
            Sprite pose = attack ? guardBattleAttack : guardBattleIdle;
            if (battleEnemy.sprite != pose)
            {
                battleEnemy.sprite = pose;
                ResizeBattleEnemy(pose);
            }
            float recoil = hurt ? Mathf.Sin((battleAge - hurtStarted) * 54) * (hurtUntil - battleAge) * 42f : 0;
            float drift = Mathf.Sin(battleAge * 2.4f);
            var rect = battleEnemy.rectTransform;
            rect.anchoredPosition = new Vector2(recoil + lunge * 24, 167 + drift * 6 - lunge * 42 + (warning ? 10 : 0));
            rect.localRotation = Quaternion.Euler(0, 0, recoil * .2f - lunge * 9);
            rect.localScale = Vector3.one * (1 + lunge * .12f);
            battleEnemy.color = hurt ? new Color(1f, .73f, .86f) :
                attack ? Color.Lerp(new Color(.90f, .80f, 1f), Color.white, lunge) :
                guardEnraged ? new Color(.91f, .77f, 1f) : Color.white;
        }
    }
}



