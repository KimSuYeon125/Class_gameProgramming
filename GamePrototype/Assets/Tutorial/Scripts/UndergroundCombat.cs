using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        const float RoomPuzzleDuration = 18f;
        static readonly Color border = new Color(.63f, .43f, .70f);
        void BuildRoomsUi()
        {
            Transform root = fade.transform.parent;
            foreach (var label in GetComponentsInChildren<Text>(true))
                if (label.name == "Chapter") label.text = "지하 유적";

            map = new Text[10];
            for (int i = 0; i < map.Length; i++)
            {
                var tile = Panel("Room " + (i + 1), root, new Vector2(-855 + i * 57, 406),
                    new Vector2(49, 46), plum);
                tile.SetSiblingIndex(fade.transform.GetSiblingIndex());
                map[i] = Label("Progress", tile, "", Vector2.zero, new Vector2(48, 43), 22, Color.white);
            }
            seal = Label("Seal errors", root, "", new Vector2(634, 291), new Vector2(330, 50), 26, new Color(1, .52f, .58f));
            seal.transform.SetSiblingIndex(fade.transform.GetSiblingIndex());
            seal.GetComponent<Outline>().effectColor = new Color(.19f, .05f, .15f, 1);

            roomPanel = Panel("Room challenge", root, new Vector2(0, -208), new Vector2(1120, 530), border);
            roomPanel.SetSiblingIndex(fade.transform.GetSiblingIndex());
            var sheet = Panel("Parchment", roomPanel, Vector2.zero, new Vector2(1108, 518), paper);
            heading = Label("Challenge", sheet, "", new Vector2(0, 210), new Vector2(690, 56), 34, plum);
            timer = Label("Time remaining", sheet, "", new Vector2(430, 210), new Vector2(210, 55), 28, plum);
            equation = Label("Equation", sheet, "", new Vector2(0, 44), new Vector2(1000, 100), 60, plum);
            equation.resizeTextForBestFit = true;
            equation.resizeTextMinSize = 35;
            equation.resizeTextMaxSize = 60;
            feedback = Label("Challenge feedback", sheet, "", new Vector2(0, -218), new Vector2(1040, 58), 25, plum);

            answerArea = Panel("Number choices", sheet, new Vector2(0, -85), new Vector2(840, 135), Color.clear);
            answerArea.GetComponent<Image>().raycastTarget = false;
            roomAnswers = new Button[3];
            for (int i = 0; i < roomAnswers.Length; i++)
            {
                int choice = i;
                roomAnswers[i] = Button("Answer " + (i + 1), answerArea, "", new Vector2((i - 1) * 178, 0), new Vector2(116, 116));
                roomAnswers[i].onClick.AddListener(() => SubmitRoomAnswer(CurrentRoomQuestion.Options[choice]));
            }

            BuildRoomPuzzleArt(sheet);
            var hint = Panel("Room puzzle hint", sheet, new Vector2(-414, 210), new Vector2(150, 47), plum);
            roomHint = hint.gameObject.AddComponent<Button>();
            roomHint.targetGraphic = hint.GetComponent<Image>();
            Label("Hint label", hint, "힌트", Vector2.zero, new Vector2(130, 42), 24, Color.white);
            roomHint.onClick.AddListener(() => feedback.text = room == 9
                ? "24 ÷ 6과 3 × □를 먼저 계산한 뒤, 왼쪽부터 더하고 빼세요."
                : room == 10 ? "8 × 3과 42 ÷ □를 먼저 계산해 보세요."
                : "나눗셈을 먼저 하세요. 20에서 얼마를 빼야 14가 될까요?");
            roomPanel.gameObject.SetActive(false);
        }


        bool UpdateRooms(Keyboard keyboard)
        {
            if (doorShake > 0)
            {
                doorShake -= Time.deltaTime;
                roomDoor.rectTransform.anchoredPosition = new Vector2(633.6f + Mathf.Sin(doorShake * 80) * 11, -367.2f);
                roomDoor.color = doorShake > 0 ? new Color(1, .62f, .66f) : Color.white;
                if (doorShake <= 0) roomDoor.rectTransform.anchoredPosition = new Vector2(633.6f, -367.2f);
            }
            if (roomMode == RoomMode.Explore) return false;
            AnimatePlayer(false);
            if (roomMode == RoomMode.Puzzle)
            {
                if (room != 10)
                {
                    timeLeft -= Time.deltaTime;
                    if (timeLeft <= 0) PuzzleMiss("시간 초과");
                    else UpdateQuestionTimer();
                }
            }
            else if (battleRoot != null && battleRoot.gameObject.activeSelf) UpdateBattle(keyboard);
            return true;
        }

        void ShowRoomQuestion()
        {
            roomMode = RoomMode.Puzzle;
            timeLeft = room == 9 ? 24f : RoomPuzzleDuration;
            SetRoomPuzzleArt(true);
            heading.text = room == 10 ? "열 겹의 결계" : room == 9 ? "마지막 봉인석문" :
                room == 7 ? "나눗셈 석대" : room == 1 ? "고대 석대" : "연산 봉인석문";
            roomHint.gameObject.SetActive((room == 7 || room == 9 || room == 10) && studyBookRead);
            timer.gameObject.SetActive(room != 10);
            if (room == 10)
            {
                if (roomTimerArt != null) roomTimerArt.gameObject.SetActive(false);
            }
            else UpdateQuestionTimer();
            Question question = CurrentRoomQuestion;
            equation.text = question.Formula;
            equation.gameObject.SetActive(true);
            feedback.color = plum;
            feedback.text = "빈칸에 들어갈 숫자 버블을 선택하세요.";
            answerArea.gameObject.SetActive(true);
            if (room == 2)
            {
                seal.gameObject.SetActive(true);
                seal.text = "잠금 오류  " + errors;
            }
            for (int i = 0; i < roomAnswers.Length; i++)
                roomAnswers[i].GetComponentInChildren<Text>().text = question.Options[i].ToString();
            roomPanel.gameObject.SetActive(true);
        }
        void PuzzleMiss(string reason)
        {
            Sound("Wrong", .52f);
            if (room == 10)
            {
                feedback.color = puzzleWarning;
                feedback.text = "식이 아직 이어지지 않았어요. 천천히 다시 풀어 보세요.";
                return;
            }
            timeLeft = room == 9 ? 24f : RoomPuzzleDuration;
            UpdateQuestionTimer();
            feedback.color = puzzleWarning;
            if (room == 7 || room == 9)
            {
                feedback.text = reason + " · 석대의 수식을 다시 풀어 보세요.";
                return;
            }
            if (room == 1)
            {
                feedback.text = reason + " · 4에서 9까지 얼마나 더해야 할까요?";
                return;
            }
            errors++;
            seal.text = "잠금 오류  " + errors;
            doorShake = .35f;
            feedback.text = reason + " · 문에 잠금 표시가 쌓였습니다. 왼쪽부터 계산하세요.";
        }


        void SubmitRoomAnswer(int answer)
        {
            if (roomMode != RoomMode.Puzzle) return;
            if (answer != CurrentRoomQuestion.Answer)
            {
                PuzzleMiss("오답");
                if (room == 2 && !roomTwoMissSpoken)
                {
                    roomTwoMissSpoken = true;
                    roomPanel.gameObject.SetActive(false);
                    Begin(new[] { new Line("제자", "문이 더 단단히 잠겼어. 식을 처음부터 다시 보자.") },
                        () => roomPanel.gameObject.SetActive(true));
                }
                return;
            }
            roomMode = RoomMode.Explore;
            Sound("Correct", .69f);
            roomPanel.gameObject.SetActive(false);
            doorShake = 0;
            if (room == 7)
            {
                StartCoroutine(RevealDivisionPair());
                return;
            }
            if (room == 9)
            {
                StartCoroutine(OpenFinalDoor());
                return;
            }
            if (room == 10)
            {
                StartCoroutine(CompleteCoreSeal());
                return;
            }
            OpenRoomDoor();
            if (room == 1) pedestal.color = new Color(.62f, .88f, 1f);
            Begin(new[] { new Line("제자", room == 1 ? "됐다. 스승님, 첫 번째 문은 열어 뒀어요." :
                "문양은 다시 빛나는데, 벽에 난 금은 그대로야. 아래로 내려가면 이유를 알 수 있을까?") }, null);
        }
    }
}

