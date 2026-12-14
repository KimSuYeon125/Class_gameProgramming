using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        static readonly Question[] lessonQuestions = {
            new("2 + □ = 5", "둘에서 다섯까지 세어 보세요.", 3, 2, 3, 4),
            new("5 − □ = 2", "다섯에서 둘이 남도록 덜어 보세요.", 3, 2, 3, 4),
            new("(3 × 2) = □", "두 개씩 세 묶음을 세어 보세요.", 6, 5, 6, 8),
            new("(6 ÷ 3) = □", "여섯 개를 세 묶음에 하나씩 나누어 보세요.", 2, 2, 3, 6)
        };
        Button[] lessonAnswers;
        Text lessonEquation;
        int lessonQuestion;
        RectTransform movementLesson;
        Text movementInstruction;
        float movementDistance;
        bool practicedWalking;
        bool frameFlameLesson;

        IEnumerator BeginLibraryLesson()
        {
            ExplorationMusic(0);
            transitioning = true;
            BuildLibraryProps();
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, 1 - t / .45f);
                yield return null;
            }
            fade.color = Color.clear;
            transitioning = false;
            Begin(new[] {
                new Line("스승", "모자가 또 내려왔구나. 안쪽에 푸른 실로 꿰맨 데를 한 번 더 손봐야겠어."),
                new Line("제자", "괜찮아요. 챙을 이렇게 접으면 잘 보여요. 그런데 스승님, 뭐 하나만 물어봐도 돼요?"),
                new Line("스승", "그래, 물어보렴."),
                new Line("제자", "스승님은 제 이름을 아시는데, 저는 아직 스승님 이름을 몰라요. 이름이 뭐예요?"),
                new Line("스승", "네가 좀 더 크면 알려 주마. 자, 책상 위에 오늘 공부할 식을 적어 뒀다. 가서 펼쳐 보렴.")
            }, () =>
            {
                phase = Phase.Book;
                StartMovementLesson();
            });
        }

        void StartMovementLesson()
        {
            hasSideFacing = false;
            facingLeft = running = false;
            depthFacing = 0;
            AnimatePlayer(false);
            movementLesson = Panel("Movement lesson", fade.transform.parent, new Vector2(0, 292), new Vector2(800, 124),
                new Color(.16f, .12f, .22f, .95f));
            movementLesson.SetAsLastSibling();
            movementInstruction = Label("Movement instruction", movementLesson, "← / → 방향키로 걸어 보세요.",
                new Vector2(0, 18), new Vector2(750, 56), 32, Color.white);
            Label("Skip movement lesson", movementLesson, "SPACE · 건너뛰기",
                new Vector2(0, -36), new Vector2(660, 35), 21, new Color(.92f, .79f, .57f));
            Objective("이동 연습");
        }

        bool UpdateMovementLesson(float distance, Keyboard keyboard)
        {
            if (movementLesson == null) return false;
            bool skip = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            if (running == practicedWalking) movementDistance += distance;
            if (!skip && movementDistance < 86) return true;
            if (!skip && !practicedWalking)
            {
                practicedWalking = true;
                movementDistance = 0;
                movementInstruction.text = "Shift를 누른 채 ← / → 방향키로 달려 보세요.";
                return true;
            }
            movementLesson.gameObject.SetActive(false);
            Destroy(movementLesson.gameObject);
            movementLesson = null;
            Objective("왼쪽 책상으로 이동하여 책을 조사하세요.");
            return true;
        }

        void OpenBook()
        {
            book.sprite = bookOpen;
            SetLessonCandles(0);
            Begin(new[] { new Line("스승", "불씨가 둘 있지? 몇 개를 더해야 모두 다섯이 될까?") },
                () => ShowLessonQuestion(0));
        }

        void ShowLessonQuestion(int index)
        {
            lessonQuestion = index;
            phase = Phase.Puzzle;
            Question question = lessonQuestions[index];
            lessonEquation.text = question.Formula;
            for (int i = 0; i < lessonAnswers.Length; i++)
                lessonAnswers[i].GetComponentInChildren<Text>(true).text = question.Options[i].ToString();
            puzzleFeedback.color = ink;
            puzzleFeedback.text = "빈칸에 들어갈 숫자 버블을 고르세요.";
            puzzlePanel.SetActive(true);
            Objective("마법 수업 · " + question.Formula);
        }

        public void ChooseAnswer(int answer)
        {
            if (phase != Phase.Puzzle || transitioning || !puzzlePanel.activeSelf) return;
            Question question = lessonQuestions[lessonQuestion];
            if (answer != question.Answer)
            {
                Sound("Wrong", .45f);
                puzzleFeedback.color = puzzleWarning;
                puzzleFeedback.text = question.Review;
                return;
            }
            puzzlePanel.SetActive(false);
            StartCoroutine(AfterLessonAnswer(lessonQuestion));
        }

        IEnumerator AfterLessonAnswer(int index)
        {
            Sound("Correct", .52f);
            transitioning = true;
            if (index == 0)
            {
                Sound("Fire", .31f);
                SetLessonCandles(1, 1.75f);
                yield return new WaitForSeconds(.85f);
                Begin(new[] {
                    new Line("제자", "와, 켜졌어요! …조금 눈부신데요."),
                    new Line("스승", "그럼 불씨를 덜어 내 보렴. 다섯에서 몇 개를 빼야 둘만 남을까?")
                }, () => ShowLessonQuestion(1));
            }
            else if (index == 1)
            {
                SetLessonCandles(1, .65f);
                Begin(new[] { new Line("스승", "정답이다.") }, () => StartCoroutine(SurgingFlame()), spaceOnly: true);
            }
            else if (index == 2)
            {
                lessonEmbers.gameObject.SetActive(true);
                yield return new WaitForSeconds(.45f);
                Begin(new[] { new Line("스승", "이제 그 불씨를 세 등불에 똑같이 나누어 보렴. 하나에 몇 개씩 들어가지?") },
                    () => ShowLessonQuestion(3));
            }
            else
            {
                lessonEmbers.gameObject.SetActive(false);
                SetLessonCandles(3);
                yield return new WaitForSeconds(.55f);
                for (int i = 0; i < lessonFlames.Length; i++)
                {
                    candleLights[i].gameObject.SetActive(false);
                    yield return new WaitForSeconds(.19f);
                }
                yield return StepClockBack(1);
                Begin(new[] {
                    new Line("제자", "불이 왜 또 꺼져요? 스승님, 방금 시계도 뒤로 갔어요."),
                    new Line("스승", "나도 봤다."),
                    new Line("제자", "시계도 수식으로 고칠 수 있어요?"),
                    new Line("스승", "그 시계는 내가 살펴보마. 그 전에 네가 익혀 둘 게 하나 남았다.")
                }, () => StartCoroutine(LaunchPracticeBird()));
            }
            transitioning = false;
        }

        IEnumerator SurgingFlame()
        {
            transitioning = true;
            frameFlameLesson = true;
            yield return new WaitForSeconds(.5f);
            Sound("Fire", .58f);
            SetLessonCandles(3, 2.10f);
            yield return new WaitForSeconds(.65f);
            transitioning = false;
            Begin(new[] {
                new Line("제자", "어라? 정답 아닌가요? 왜 불꽃이 다시 솟죠?"),
                new Line("스승", "그래, 네 계산은 맞았다. 손을 떼고 잠깐 기다려 보렴.")
            }, () => StartCoroutine(SettleLessonFlame()));
        }

        IEnumerator SettleLessonFlame()
        {
            transitioning = true;
            yield return CalmLibraryFlames();
            frameFlameLesson = false;
            transitioning = false;
            Begin(new[] {
                new Line("제자", "스승님, 괜찮으세요?"),
                new Line("스승", "잠깐 어지러웠을 뿐이다. 이제 괜찮으니 다음 장을 펴 보렴."),
                new Line("스승", "저쪽엔 등불이 셋 있다. 하나에 불씨가 두 개씩 필요하다면, 모두 몇 개가 필요할까?")
            }, () => ShowLessonQuestion(2));
        }

        IEnumerator LaunchPracticeBird()
        {
            phase = Phase.Practice;
            transitioning = true;
            lessonBird.gameObject.SetActive(true);
            lessonBird.rectTransform.anchoredPosition = BookPosition + new Vector2(30, 55);
            Vector2 from = lessonBird.rectTransform.anchoredPosition;
            var destination = new Vector2(-120, -105);
            for (float t = 0; t < .85f; t += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, t / .85f);
                lessonBird.rectTransform.anchoredPosition = Vector2.Lerp(from, destination, progress) +
                    Vector2.up * (Mathf.Sin(progress * Mathf.PI) * 125);
                lessonBird.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 23) * 12);
                yield return null;
            }
            lessonBird.rectTransform.anchoredPosition = destination;
            lessonBird.rectTransform.localRotation = Quaternion.identity;
            transitioning = false;
            Begin(new[] { new Line("스승", "등불을 켰으니, 이번엔 움직이는 것에 마법을 맞혀 볼까?") }, StartLibraryPractice);
        }

        IEnumerator ReturnPracticeBird()
        {
            transitioning = true;
            Vector2 from = lessonBird.rectTransform.anchoredPosition;
            Vector2 hat = playerRect.anchoredPosition + Vector2.up * (PlayerHeight - 39);
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                float progress = Mathf.Clamp01(t / .8f);
                lessonBird.rectTransform.anchoredPosition = Vector2.Lerp(from, hat, progress) +
                    Vector2.up * (Mathf.Sin(progress * Mathf.PI) * 165);
                lessonBird.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, .43f, progress);
                yield return null;
            }
            lessonBird.rectTransform.anchoredPosition = hat;
            transitioning = false;
            Begin(new[] { new Line("제자", "한 번 더 해도 돼요? 마법을 직접 써 보니까 너무 재밌어요!") },
                () => StartCoroutine(ShowLibraryOmen()));
        }

        IEnumerator ShowLibraryOmen()
        {
            phase = Phase.Crisis;
            transitioning = true;
            yield return StepClockBack(2);
            Sound("Omen", .62f);
            lessonBird.gameObject.SetActive(false);
            transitioning = false;
            Begin(new[] { new Line("스승", $"수업은 여기까지 하자. {apprenticeName}, 내 옆으로 오렴.") },
                () => StartCoroutine(SealLibraryCrack()));
        }

        IEnumerator SealLibraryCrack()
        {
            transitioning = true;
            libraryCrack.gameObject.SetActive(true);
            yield return new WaitForSeconds(.45f);
            yield return TeacherFlinch();
            librarySeal.gameObject.SetActive(true);
            libraryCrack.gameObject.SetActive(false);
            SetLessonCandles(3);
            yield return new WaitForSeconds(.45f);
            transitioning = false;
            Begin(new[] {
                new Line("제자", "스승님, 방금 무슨 일이 벌어진 거예요?"),
                new Line("스승", "벽에 난 틈을 마력으로 막았다. 하지만 오래 버틸 수 있을지 모르겠구나.")
            }, () => StartCoroutine(BreakLibrarySeal()));
        }

        IEnumerator BreakLibrarySeal()
        {
            Music("LibraryDark", .32f);
            transitioning = true;
            librarySeal.gameObject.SetActive(false);
            libraryCrack.gameObject.SetActive(true);
            crackBranches.gameObject.SetActive(true);
            libraryShakeUntil = Time.time + .29f;
            clockDirection = -1;
            clockSpeed = 156;
            for (int i = 0; i < lessonFlames.Length; i++)
            {
                lessonFlames[i].color = new Color(.79f, .45f, 1f);
                candleGlows[i].color = new Color(.66f, .43f, 1f);
                candleLights[i].localScale = Vector3.one * 1.35f;
            }
            Sound("Omen", .80f);
            yield return new WaitForSeconds(.25f);
            yield return Crossfade(1, .8f, () =>
            {
                libraryCandleLayer.gameObject.SetActive(false);
                UseSeriousTeacherExpression();
                Begin(new[] {
                    new Line("스승", "전에는 한 번 막으면 한동안 버텼는데…."),
                    new Line("제자", "전에도 이랬어요?"),
                    new Line("스승", "네가 잠든 밤이면 가끔 그랬지. 오늘은 틈이 너무 넓구나."),
                    new Line("제자", "바닥 아래에 뭐가 있는 거예요?"),
                    new Line("스승", "오십 년 전에 가둔 혼돈이다. 이 도서관 아래에 그 결계가 있어.")
                }, RevealEntrance);
            });
        }
    }
}
