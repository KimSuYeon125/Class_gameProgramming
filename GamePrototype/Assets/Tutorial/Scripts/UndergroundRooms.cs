using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        enum RoomMode { Explore, Puzzle, Battle }
        const int LastImplementedRoom = 10;
        int room, errors;
        bool cleared, echoGone, roomTwoMissSpoken;
        float timeLeft, doorShake;
        RoomMode roomMode;
        Image roomDoor, pedestal, altar, watch, echo, slime;
        Text[] map;
        Text seal, heading, equation, timer, feedback;
        RectTransform roomPanel, answerArea;
        Button[] roomAnswers;
        Button roomHint;
        readonly Color paper = new Color(.97f, .91f, .83f);
        readonly Color plum = new Color(.35f, .22f, .42f);
        readonly Color mint = new Color(.27f, .75f, .65f);

        readonly struct Question
        {
            public readonly string Formula, Review;
            public readonly int Answer;
            public readonly int[] Options;
            public Question(string formula, string review, int answer, params int[] options)
            { Formula = formula; Review = review; Answer = answer; Options = options; }
        }
        static readonly Question[] questions = {
            new("4 + □ = 9", "4 + 5 = 9", 5, 4, 5, 6),
            new("6 + □ − 2 = 8", "6 + 4 = 10,  10 − 2 = 8", 4, 5, 3, 4)
        };
        static readonly Question DivisionSeal = new("20 − (18 ÷ □) = 14", "18 ÷ 3 = 6, 20 − 6 = 14", 3, 2, 3, 6);
        static readonly Question FinalDoorSeal = new("(24 ÷ 6) + (3 × □) − 2 = 17", "4 + 15 − 2 = 17", 5, 6, 3, 5);
        Question CurrentRoomQuestion => room switch
        {
            7 => DivisionSeal,
            9 => FinalDoorSeal,
            10 => CoreSealQuestion,
            _ => questions[room - 1]
        };

        static Texture2D RoomTexture(string key) => Resources.Load<Texture2D>("Underground/" + key);

        static Sprite CreateRoomSprite(string key)
        {
            var texture = RoomTexture(key);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, 0));
        }

        Image RoomProp(string name, string key, float x, float bottom, float height) =>
            RoomProp(name, CreateRoomSprite(key), x, bottom, height);

        Image RoomProp(string name, Sprite sprite, float x, float bottom, float height)
        {
            float pixels = height * 10.8f;
            var prop = Picture(name, scenery, sprite,
                new Vector2((x - 50) * 19.2f, (50 - bottom) * 10.8f),
                new Vector2(pixels * sprite.rect.width / sprite.rect.height, pixels), true);
            prop.transform.SetSiblingIndex(player.transform.GetSiblingIndex());
            return prop;
        }

        IEnumerator EnterRoom(int number, Action onReady = null)
        {
            transitioning = true;
            interactionText.gameObject.SetActive(false);
            velocity = depthVelocity = 0;
            for (float t = 0; onReady == null && t < .7f; t += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, t / .7f);
                yield return null;
            }
            fade.color = Color.black;
            room = number;
            ExplorationMusic(room);
            roomMode = RoomMode.Explore;
            cleared = echoGone = false;
            roomTwoMissSpoken = false;
            errors = 0;
            doorShake = 0;
            if (map == null) BuildRoomsUi();
            foreach (var prop in new[] { roomDoor, pedestal, altar, watch, echo, slime, secondRoomMonster, shard, grimoire })
                if (prop != null) Destroy(prop.gameObject);
            pedestal = altar = watch = echo = slime = secondRoomMonster = shard = grimoire = null;
            book.gameObject.SetActive(false);
            if (teacher != null) teacher.gameObject.SetActive(false);
            door.gameObject.SetActive(false);
            stone.gameObject.SetActive(false);
            scenery.anchoredPosition = Vector2.zero;
            var roomBackdrop = RoomTexture("Room" + room);
            if (room == 9 && roomBackdrop == null) roomBackdrop = RoomTexture("Room7");
            if (room == 10)
            {
                background.texture = roomBackdrop;
                background.rectTransform.sizeDelta = new Vector2(3840, 1080);
            }
            else SetRoomBackdrop(background, roomBackdrop);
            playerRect.anchoredPosition = new Vector2(-720, (50 - 84) * 10.8f);
            roomDoor = room == 10 ? null : MakeRoomDoor(false);
            seal.gameObject.SetActive(false);
            if (room == 1) pedestal = RoomProp("Puzzle pedestal", "Pedestal", 50, 84, 26);
            if (room == 3)
            {
                altar = RoomProp("Memory altar", "Altar", 52, 84, 19);
                watch = RoomProp("Pocket watch", "Watch", 52, 68, 6);
                echo = RoomProp("Erven echo", "Echo", 36, 84, 47);
                echo.color = EchoTint;
                slime = RoomProp("Rift slime", "Slime", 68, 84, 22);
                slime.gameObject.SetActive(false);
            }
            else if (room == 4)
            {
                slime = RoomProp("Fused rift slime", "FusedSlime", 69, 84, 25);
            }
            else if (room == 5) SetUpErvenChamber(false);
            else if (room == 6) SetUpStudy();
            else if (PairBattle) SetUpPairRoom();
            else if (room == 9) SetUpFinalDoorPedestal();
            else if (room == 10) SetUpCoreRoom();
            UpdateMap();
            string[] objectives = { "중앙 석대를 조사하세요.", "오른쪽 봉인석문을 조사하세요.", "제단 옆의 잔영과 대화하세요.", "차가운 회랑에 들어섰습니다.", "에르벤의 잔영과 대화하세요.", "독서대의 마도서를 조사하세요.", "나눗셈 석대를 조사하세요.", "두 마물이 길을 막고 있습니다.", "마지막 문 앞의 석대를 조사하세요." };
            string[] arrival = {
                "도서관 밑에 이런 곳이 있는 줄은 몰랐어.",
                "문틈으로 보라색 빛이 새어 나오고 있어. 도서관 창밖에서 본 그 빛이야.",
                "저기 누가 서 있어. …사람인가?",
                "바로 앞 방에선 벽 한 군데만 갈라졌는데, 여긴 돌 사이마다 보랏빛이 스며들었어.",
                "제단에서 만난 잔영이 다시 나타났어.",
                "여긴 도서관 같아. 이 책에도 스승님이 쓰시던 것과 똑같은 책갈피가 꽂혀 있어.",
                "이 석대에서 뻗은 푸른 선이 문 아래로 이어져 있어. 저 아래가 결계의 중심인가 봐.",
                "초침이 아까보다 훨씬 빨리 돌아. 혼돈이 바로 문 너머에 있는 건가?",
                "여긴 다섯 사람의 손자국이 남아 있어. 마지막 문을 열 때 다섯 분이 모두 여기 계셨겠지."
            };
            Objective(room == 10 ? "오른쪽으로 걸어 결계의 중심을 찾으세요." : objectives[room - 1]);
            for (float t = 0; onReady == null && t < .45f; t += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, 1 - t / .45f);
                yield return null;
            }
            fade.color = Color.clear;
            transitioning = false;
            if (onReady != null)
            {
                onReady();
                yield break;
            }
            if (room == 10)
            {
                transitioning = true;
                yield return ShowChapterCard("최종장", "봉인의 중심", background.texture, new Rect(0f, 0f, .5f, 1f));
                transitioning = false;
                yield break;
            }
            if (room == 8)
                Begin(new[] {
                    new Line("제자", arrival[7]),
                    new Line("제자", "두 마물 뒤로 결계 문양이 보여. 저길 지나야 중심부로 갈 수 있어."),
                    new Line("시스템 안내", "두 마물은 번갈아 공격합니다. 오답이나 시간 초과 뒤에는 반격이 더 강해집니다.")
                }, StartBattle);
            else if (room == 4)
                Begin(new[] {
                    new Line("제자", arrival[room - 1]),
                    new Line("제자", "벽 아래를 봐. 금이 번진 자리에 슬라임들이 뭉쳐서 길을 막고 있어.")
                }, StartColdHallEncounter);
            else if (room == 1)
                Begin(new[] {
                    new Line("제자", arrival[0]),
                    new Line("제자", "꼭 뒤따라오신다고 했지. 그때까지 내가 먼저 길을 열어야 해.")
                }, null);
            else
                Begin(new[] { new Line("제자", arrival[room - 1]) }, null);
        }

        static void SetRoomBackdrop(RawImage image, Texture2D texture)
        {
            image.texture = texture;
            float scale = Mathf.Max(1920f / texture.width, 1080f / texture.height);
            image.rectTransform.sizeDelta = new Vector2(texture.width * scale, texture.height * scale);
        }

        void ExploreRoom()
        {
            if (room == 10) { ExploreCoreRoom(); return; }
            if (room == 5 && !cleared) { ExploreErvenChamber(); return; }
            bool atExit = Mathf.Abs(playerRect.anchoredPosition.x - roomDoor.rectTransform.anchoredPosition.x) <= 76;
            if (room == 6 && (!cleared || !atExit))
            {
                if (echo != null && Mathf.Abs(playerRect.anchoredPosition.x - echo.rectTransform.anchoredPosition.x) <= 138)
                {
                    RoomPrompt(echo, "[F] 에르벤의 잔영과 대화", SpeakToStudyEcho);
                    return;
                }
                RoomPrompt(grimoire, cleared ? "[F] 마도서의 힌트 읽기" : "[F] 마도서 조사", ReadStudyBook);
                return;
            }
            if (cleared)
            {
                if (!atExit) return;
                if (room < LastImplementedRoom) StartCoroutine(EnterRoom(room + 1));
                else
                {
                    Objective("9번 방 완료 · 봉인의 중심 입구");
                }
                return;
            }

            if (room == 1) RoomPrompt(pedestal, "[F] 석대 조사", OpenRoomPuzzle);
            else if (room == 2) RoomPrompt(roomDoor, "[F] 봉인석문 조사", OpenRoomPuzzle);
            else if (room == 9) RoomPrompt(pedestal, "[F] 마지막 석대 조사", ReadFinalDoorPedestal);
            else if (room == 7) RoomPrompt(pedestal, "[F] 나눗셈 석대 조사", () => Begin(new[] {
                new Line("제자", "곱셈과 나눗셈 먼저. 우선순위가 같으면 왼쪽부터. 스승님이 문제마다 짚어 주셨지.")
            }, ShowRoomQuestion));
            else if (room == 3)
            {
                if (!echoGone) RoomPrompt(echo, "[F] 잔영과 대화", SpeakToEcho);
                else RoomPrompt(watch, "[F] 회중시계 조사", TakeWatch);
            }
        }

        void RoomPrompt(Image prop, string caption, Action interact)
        {
            float x = prop.rectTransform.anchoredPosition.x;
            if (Mathf.Abs(playerRect.anchoredPosition.x - x) > 138) return;
            promptShown = true;
            interactionText.rectTransform.anchoredPosition = new Vector2(x,
                Mathf.Min(348, prop.rectTransform.anchoredPosition.y + prop.rectTransform.rect.height + 35));
            interactionText.text = caption;
            interactionText.gameObject.SetActive(true);
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            {
                interactionText.gameObject.SetActive(false);
                velocity = depthVelocity = 0;
                Sound("Inspect", .42f);
                interact();
            }
        }

        void OpenRoomPuzzle()
        {
            Begin(room == 1 ? new[] {
                new Line("석대에 새겨진 글", "우리가 세운 결계는 열 겹이다. 각 문에 새긴 수식을 풀면 봉인의 중심으로 이어진다."),
                new Line("제자", "스승님이 아까 도서관에서 가르쳐 주신 것과 같은 덧셈이야. 이건 풀 수 있어.")
            } : new[] {
                new Line("석문에 새겨진 글", "이 문 아래에 혼돈을 가두었다. 푸른 문양은 결계가 흐르는 길이다."),
                new Line("제자", "보랏빛이 푸른 문양을 밀어내고 있어. 우선 문부터 열자.")
            }, ShowRoomQuestion);
        }

        void SpeakToEcho()
        {
            Begin(new[] {
                new Line("의문의 잔영", "그 모자… 안쪽에 푸른 실로 꿰맨 자국이 있지? 그 사람이 네 스승이구나."),
                new Line("제자", "스승님이 물려주신 모자예요. 그런데 스승님을 아세요?"),
                new Line("의문의 잔영", "오래전에 이곳에 남겨진 기억이란다. 네 스승이 쓰던 회중시계를 가져가거라. 그 사람은 봉인을 살필 때마다 그 시계부터 확인했지."),
                new Line("제자", "잠깐만요. 어디로 가시는 거예요?"),
                new Line("의문의 잔영", "조금 더 내려오너라. 보여 줄 것이 있다.")
            }, () => StartCoroutine(FadeEcho()));
        }

        IEnumerator FadeEcho()
        {
            transitioning = true;
            Color tint = echo.color;
            for (float t = 0; t < .55f; t += Time.deltaTime)
            {
                echo.color = new Color(tint.r, tint.g, tint.b, tint.a * (1 - t / .55f));
                yield return null;
            }
            echo.gameObject.SetActive(false);
            echoGone = true;
            transitioning = false;
            Objective("제단 위의 회중시계를 조사하세요.");
        }

        void TakeWatch()
        {
            watch.gameObject.SetActive(false);
            Begin(new[] {
                new Line("제자", "초침이 거꾸로 가고 있어. 오십 년 전, 같은 하루를 반복했다는 마을 이야기처럼…"),
                new Line("의문의 소리", "꿈틀… 끼익."),
                new Line("제자", "방금 벽 안쪽에서 소리가 났어. 저 틈이 점점 벌어지고 있어!")
            }, () => StartCoroutine(RevealRiftSlime()));
        }

        IEnumerator RevealRiftSlime()
        {
            transitioning = true;
            slime.gameObject.SetActive(true);
            RectTransform body = slime.rectTransform;
            Vector2 end = body.anchoredPosition;
            Vector2 start = end + new Vector2(28f, 54f);
            for (float t = 0; t < .65f; t += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, t / .65f);
                body.anchoredPosition = Vector2.Lerp(start, end, progress);
                body.localScale = Vector3.one * Mathf.Lerp(.35f, 1f, progress);
                slime.color = new Color(1, 1, 1, progress);
                yield return null;
            }
            body.anchoredPosition = end;
            body.localScale = Vector3.one;
            slime.color = Color.white;
            transitioning = false;
            Begin(new[] {
                new Line("제자", "틈에서 마물이 기어 나왔어. 스승님한테 배운 대로 식을 완성해서 마법을 쓰자."),
                new Line("시스템 안내", "정답을 맞히면 마법으로 공격합니다. 오답과 시간 초과에 주의하세요.")
            }, StartBattle);
        }

        void StartColdHallEncounter()
        {
            slime.gameObject.SetActive(true);
            Begin(new[] {
                new Line("제자", "이번 마물은 훨씬 커. 덧셈과 뺄셈이 섞여 있으면 왼쪽부터 차근차근 풀자.")
            }, StartBattle);
        }

        void OpenRoomDoor()
        {
            ReplaceWithOpenDoor();
            cleared = true;
            UpdateMap();
            Objective("열린 문으로 이동하세요.");
        }

        void ReplaceWithOpenDoor()
        {
            Sound("Door", .72f);
            Destroy(roomDoor.gameObject);
            roomDoor = MakeRoomDoor(true);
            seal.gameObject.SetActive(false);
        }

        Image MakeRoomDoor(bool open)
        {
            // In the study the wall meets the floor at 74.5% of the backdrop.
            return RoomProp(open ? "Open door" : "Sealed door", open ? "Open" : "Closed",
                room == 6 ? 80f : 83f, room == 6 ? 74.5f : 84f, 55f);
        }

        void UpdateMap()
        {
            for (int i = 0; i < map.Length; i++)
            {
                bool done = i + 1 < room || (i + 1 == room && cleared);
                map[i].color = done ? mint : i + 1 == room ? new Color(1, .84f, .58f) : new Color(.57f, .55f, .66f);
                map[i].text = done ? "✓" : (i + 1).ToString();
                map[i].transform.parent.GetComponent<Image>().color = i + 1 == room
                    ? new Color(.45f, .30f, .51f) : new Color(.12f, .10f, .19f, .94f);
            }
        }
    }
}


