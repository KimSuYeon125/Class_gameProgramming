using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        static readonly Question practiceFirstQuestion = new("2 + (3 × □) = 8", "곱셈부터 풀어 보세요.", 2, 1, 2, 3);
        static readonly Question practiceFinalQuestion = new("3 + (2 × □) = 9", "곱셈부터 풀어 보세요.", 3, 2, 4, 3);
        const int PracticeMaxHp = 20;
        int practiceHp;
        const float PracticeWarningTime = 1f;
        const float PracticeScrapSpeed = 480f;
        bool libraryPractice, practiceWaveFired, practiceInputLocked;
        float practiceDodgeAge, practiceRetry, practiceReveal;
        string practiceLine;
        Action afterPracticeSpeech;
        RectTransform practiceSpeech;
        Text practiceSpeaker, practiceCaption;
        Image practiceStamp;
        Outline practiceAttackOutline;

        void StartLibraryPractice()
        {
            BattleMusic();
            Sound("BattleStart", .50f);
            libraryPractice = true;
            if (battleRoot == null) BuildBattleUi();
            SetBattleBackdrop(false, false);
            ClearBattleHazards();
            fade.transform.parent.gameObject.SetActive(false);
            battleRoot.SetAsLastSibling();
            battleRoot.gameObject.SetActive(true);
            FitBattleLayout();
            battleAge = 0;
            practiceHp = PracticeMaxHp;
            battleEnemy.gameObject.SetActive(true);
            battleEnemy.sprite = practiceBirdSprite;
            battleEnemy.color = Color.white;
            battleEnemy.rectTransform.sizeDelta = new Vector2(252, 189);
            battleEnemyHp.gameObject.SetActive(true);
            battleEnemyFill.transform.parent.gameObject.SetActive(true);
            RefreshPracticeHp();
            battleItems.gameObject.SetActive(false);
            battleHeroHp.text = $"HP {HeroMaxHp} / {HeroMaxHp}";
            battleHeroFill.fillAmount = 1f;
            BuildPracticeSpeech();
            practiceStamp.gameObject.SetActive(false);
            SetBattlePhase(BattlePhase.Menu, "종이새 모의전", "");
            SpeakInPractice("스승", "먼저 ‘공격’을 눌러 보렴.", () =>
            {
                battleAttack.interactable = true;
                practiceAttackOutline.enabled = true;
            });
        }

        void BuildPracticeSpeech()
        {
            if (practiceSpeech != null) return;
            practiceStamp = Picture("Wing star stamp", battleEnemy.transform, battleStarSprite,
                new Vector2(-22, 40), new Vector2(43, 43), false);
            practiceAttackOutline = battleAttack.gameObject.AddComponent<Outline>();
            practiceAttackOutline.effectDistance = new Vector2(4, -4);
            practiceAttackOutline.effectColor = new Color(.92f, .79f, .42f);
            practiceAttackOutline.enabled = false;
            practiceSpeech = Panel("Practice speech input shield", battleRoot, Vector2.zero, Vector2.zero, Color.clear);
            SetIntroBounds(practiceSpeech, Vector2.zero, Vector2.one);
            // Keep the speech card in the same 16:9 coordinate space as the battle controls.
            var fit = Panel("Speech design area", practiceSpeech, Vector2.zero, new Vector2(1920, 1080), Color.clear);
            fit.GetComponent<Image>().raycastTarget = false;
            practiceSpeechLayout = fit;
            var card = BattleFrame("Teacher speech card", fit, new Vector2(-604, 276), new Vector2(552, 194),
                new Color(.78f, .72f, .93f), new Color(.99f, .96f, .91f));
            practiceSpeaker = Label("Speaker", card, "", new Vector2(0, 64), new Vector2(492, 36), 24, BattleInk);
            practiceSpeaker.alignment = TextAnchor.MiddleLeft;
            practiceCaption = Label("Speech", card, "", new Vector2(0, 0), new Vector2(492, 102), 27, BattleInk);
            practiceCaption.alignment = TextAnchor.MiddleLeft;
            practiceCaption.supportRichText = false;
            Label("Speech controls", card, "SPACE / 클릭", new Vector2(120, -68), new Vector2(250, 35), 19, BattleInk);
            practiceSpeech.gameObject.SetActive(false);
        }

        RectTransform practiceSpeechLayout;

        void SpeakInPractice(string speaker, string line, Action continuation)
        {
            practiceLine = line;
            afterPracticeSpeech = continuation;
            practiceReveal = 0;
            practiceSpeaker.text = speaker == "제자" ? apprenticeName : speaker;
            practiceCaption.text = "";
            practiceInputLocked = true;
            battleAttack.interactable = false;
            practiceSpeech.SetAsLastSibling();
            practiceSpeech.gameObject.SetActive(true);
        }

        void StartPracticeQuestion()
        {
            if (practiceInputLocked) return;
            practiceAttackOutline.enabled = false;
            battleQuestion = practiceHp == PracticeMaxHp ? practiceFirstQuestion : practiceFinalQuestion;
            SetBattlePhase(BattlePhase.Puzzle, "수식 공격", "빈칸에 들어갈 숫자를 고르세요.");
            battleFormula.text = battleQuestion.Formula;
            battleFormula.gameObject.SetActive(true);
            for (int i = 0; i < battleBubbles.Length; i++)
                battleBubbles[i].GetComponentInChildren<Text>().text = battleQuestion.Options[i].ToString();
            if (practiceHp == PracticeMaxHp)
                SpeakInPractice("스승", "곱셈부터 계산해 보렴. 빈칸에 들어갈 숫자를 골라 보자.", null);
        }

        void ResolvePracticeAnswer(int? answer)
        {
            if (practiceInputLocked || battlePhase != BattlePhase.Puzzle) return;
            if (answer != battleQuestion.Answer)
            {
                Sound("Wrong", .45f);
                battleMessage.text = "다시 골라 보세요. " + battleQuestion.Review;
                return;
            }
            SetBattlePhase(BattlePhase.Resolving, "종이새 모의전", "정답!");
            Sound("Cast", .52f);
            battleFormula.text = battleQuestion.Formula.Replace("□", answer.Value.ToString());
            battleFormula.gameObject.SetActive(true);
            StartCoroutine(PlayPracticeAttack());
        }

        void RefreshPracticeHp()
        {
            battleEnemyHp.text = $"종이새   HP {practiceHp} / {PracticeMaxHp}";
            battleEnemyFill.fillAmount = (float)practiceHp / PracticeMaxHp;
        }

        IEnumerator PlayPracticeAttack()
        {
            practiceHp -= PracticeMaxHp / 2;
            RefreshPracticeHp();
            StartCoroutine(ShowBattleDamage(PracticeMaxHp / 2, true));
            practiceStamp.gameObject.SetActive(true);
            yield return new WaitForSeconds(.75f);
            if (practiceHp == 0)
            {
                SpeakInPractice("스승", "잘했다. 이제 그만 내려오렴.", EndLibraryPractice);
                yield break;
            }
            SpeakInPractice("제자", "진짜 별이 생겼어요!", () =>
                SpeakInPractice("스승", "이제 종이새 차례다. 방향키로 네 별을 움직여 종잇조각 사이의 빈 곳으로 가렴.",
                    BeginPracticeDodge));
        }

        void BeginPracticeDodge()
        {
            SetBattlePhase(BattlePhase.Dodge, "공격 피하기", "종잇조각이 지나갈 줄을 확인하세요.");
            battleStar.anchoredPosition = Vector2.zero;
            battleStarOpacity.alpha = 1;
            practiceDodgeAge = practiceRetry = 0;
            practiceWaveFired = false;
            foreach (int lane in new[] { -1, 0, 1 })
                laneWarnings.Add(BattleLaneWarning(new Vector2(0, lane * 127), new Vector2(FieldHalf.x * 2, 60), false));
            battleStar.SetAsLastSibling();
            battleTimer.text = "예고";
        }

        void UpdateLibraryPractice(Keyboard keyboard)
        {
            FitBattleLayout();
            if (practiceSpeechLayout.localScale != battleLayout.localScale)
                practiceSpeechLayout.localScale = battleLayout.localScale;
            battleAge += Time.deltaTime;
            var bird = battleEnemy.rectTransform;
            bird.anchoredPosition = new Vector2(0, 171 + Mathf.Sin(battleAge * 4) * 9);
            bird.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(battleAge * 4) * 5);
            bird.localScale = new Vector3(1, 1 + Mathf.Sin(battleAge * 13) * .10f, 1);
            if (practiceSpeech.gameObject.activeSelf)
            {
                int previous = (int)practiceReveal;
                practiceReveal = Mathf.Min(practiceLine.Length, practiceReveal + Time.unscaledDeltaTime * 42);
                if (previous != (int)practiceReveal) practiceCaption.text = practiceLine.Substring(0, (int)practiceReveal);
                if ((keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                    (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
                {
                    if (practiceReveal < practiceLine.Length)
                    {
                        practiceReveal = practiceLine.Length;
                        practiceCaption.text = practiceLine;
                    }
                    else StartCoroutine(ClosePracticeSpeech());
                }
                return;
            }
            if (practiceInputLocked || battlePhase != BattlePhase.Dodge) return;
            UpdatePracticeDodge(keyboard);
        }

        IEnumerator ClosePracticeSpeech()
        {
            var continuation = afterPracticeSpeech;
            afterPracticeSpeech = null;
            // Keep the transparent shield above the buttons until this click has been processed.
            yield return null;
            practiceSpeech.gameObject.SetActive(false);
            practiceInputLocked = false;
            continuation?.Invoke();
        }

        void UpdatePracticeDodge(Keyboard keyboard)
        {
            float dt = Time.deltaTime;
            if (practiceRetry > 0)
            {
                practiceRetry -= dt;
                battleStarOpacity.alpha = .55f + .45f * Mathf.Abs(Mathf.Sin(practiceRetry * 37));
                if (practiceRetry <= 0) BeginPracticeDodge();
                return;
            }
            Vector2 previous = MoveBattleStar(keyboard);
            practiceDodgeAge += dt;
            if (!practiceWaveFired)
            {
                foreach (var warning in laneWarnings)
                    warning.alpha = .62f + .38f * Mathf.PingPong(practiceDodgeAge * 3f, 1);
                if (practiceDodgeAge >= PracticeWarningTime) FirePracticeScraps();
                return;
            }
            float duration = (FieldHalf.x * 2 + 73) / PracticeScrapSpeed;
            battleTimer.text = Mathf.Max(0, Mathf.CeilToInt(duration + PracticeWarningTime - practiceDodgeAge)) + "초";
            for (int i = battleBolts.Count - 1; i >= 0; i--)
            {
                var scrap = battleBolts[i];
                if (AdvanceBattleBolt(scrap, previous, dt, out bool outside))
                {
                    ClearBattleHazards();
                    battleMessage.text = "괜찮아요. 피하는 연습만 다시 해요.";
                    battleTimer.text = "다시";
                    practiceRetry = .62f;
                    return;
                }
                if (!outside) continue;
                Destroy(scrap.Body.gameObject);
                battleBolts.RemoveAt(i);
            }
            if (battleBolts.Count != 0) return;
            SetBattlePhase(BattlePhase.Menu, "종이새 모의전", "한 번 더 공격해 마무리하세요.");
            SpeakInPractice("스승", "잘 피했다. 이제 한 번 더 맞혀 보렴.", () =>
            {
                battleAttack.interactable = true;
                practiceAttackOutline.enabled = true;
            });
        }

        void FirePracticeScraps()
        {
            Sound("EnemyAttack", .30f);
            practiceWaveFired = true;
            ClearLaneWarnings();
            foreach (int lane in new[] { -1, 0, 1 })
            {
                var position = new Vector2(-FieldHalf.x - 28, lane * 127);
                var scrap = Picture("Flying paper scrap", dodgeField, paperScrapSprite, position, new Vector2(74, 63), false);
                scrap.rectTransform.localRotation = Quaternion.Euler(0, 0, lane * 13);
                battleBolts.Add(new BattleBolt { Body = scrap.rectTransform, Velocity = Vector2.right * PracticeScrapSpeed,
                    HitRadius = new Vector2(36, 35) });
            }
            battleStar.SetAsLastSibling();
            battleMessage.text = "방향키로 빈 줄로 이동";
        }

        void EndLibraryPractice()
        {
            ExplorationMusic(0);
            Sound("Victory", .54f);
            ClearBattleHazards();
            libraryPractice = false;
            practiceAttackOutline.enabled = false;
            practiceStamp.gameObject.SetActive(false);
            battleRoot.gameObject.SetActive(false);
            fade.transform.parent.gameObject.SetActive(true);
            StartCoroutine(ReturnPracticeBird());
        }
    }
}
