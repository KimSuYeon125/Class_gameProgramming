using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        static readonly Color EchoTint = new Color(.91f, .80f, 1f, .88f);
        enum ErvenStage { Request, TrialDoor, Trial, Shard, Return, Farewell }
        ErvenStage ervenStage;
        Image shard, grimoire;
        Sprite guardStoryPortrait, guardStoryBody, guardBattleIdle, guardBattleAttack;
        Sprite purifiedErvenBody, purifiedErvenPortrait;
        bool hasPurifiedShard, hasErvenBlessing, studyBookRead, studyEchoExplained;

        static Sprite GuardSprite(string resource, Rect bounds)
        {
            var sheet = RoomTexture(resource);
            float x = sheet.width / 1774f, y = sheet.height / 887f;
            return Sprite.Create(sheet, new Rect(bounds.x * x, bounds.y * y, bounds.width * x, bounds.height * y),
                new Vector2(.5f, 0));
        }

        Sprite GetGuardStoryPortrait() => guardStoryPortrait ??= CreateRoomSprite("GuardPortraitWatercolor");

        Sprite GetPurifiedErvenPortrait() => purifiedErvenPortrait ??= GuardSprite("ErvenUnifiedArt", new Rect(1170, 0, 604, 887));

        void SetUpErvenChamber(bool returning)
        {
            ervenStage = returning ? ErvenStage.Farewell : ErvenStage.Request;
            echo = RoomProp("Erven memory", "Echo", 48, 84, 48);
            echo.color = EchoTint;
        }

        void ExploreErvenChamber()
        {
            float x = playerRect.anchoredPosition.x;
            switch (ervenStage)
            {
                case ErvenStage.Request:
                    RoomPrompt(echo, "[F] 에르벤의 잔영과 대화", HearErvenRequest);
                    break;
                case ErvenStage.TrialDoor when Mathf.Abs(x - 633.6f) <= 76:
                    StartCoroutine(ChangeRoomBackdrop("Room5Trial", SetUpErvenTrial, BeginErvenTrial));
                    break;
                case ErvenStage.TrialDoor:
                    RoomPrompt(echo, "[F] 에르벤의 잔영과 대화", () => Begin(new[] {
                        new Line("에르벤의 잔영", "문은 열어 뒀다. 안에 있는 내가 네 이름을 묻거든, 겁먹지 말고 네 목소리로 대답하거라."),
                        new Line("제자", "알겠어요. 에르벤 님도 여기서 기다려 주세요.")
                    }, null));
                    break;
                case ErvenStage.Shard:
                    RoomPrompt(shard, "[F] 정화의 파편 사용", UsePurifiedShard);
                    break;
                case ErvenStage.Return when x < -800:
                    StartCoroutine(ChangeRoomBackdrop("Room5", ReturnToErvenChamber));
                    break;
                case ErvenStage.Farewell:
                    RoomPrompt(echo, "[F] 에르벤의 잔영과 대화", SayFarewellToErven);
                    break;
            }
        }

        void HearErvenRequest()
        {
            Begin(new[] {
                new Line("제자", "제단에서 만난 분이군요. 회중시계가 왜 거꾸로 가는 거죠?"),
                new Line("의문의 잔영", "안에 갇힌 혼돈이 오십 년 동안 결계를 갉아먹었다. 금이 간 곳에선 시간도 뒤틀리지. 초침이 거꾸로 가는 건 혼돈이 그만큼 가까이 있다는 뜻이야."),
                new Line("제자", "그럼 이 문 너머에도 혼돈이 있나요?"),
                new Line("의문의 잔영", "저 안에는 최초의 문지기 에르벤이 있다. 다섯 대마법사 가운데 하나였고, 결계를 처음부터 지켰지."),
                new Line("제자", "그분이 저를 도와주실 수 있나요?"),
                new Line("의문의 잔영", "저 안의 문지기가 나다. 네 앞의 나는 내가 제단에 남긴 기억 한 조각이지."),
                new Line("제자", "에르벤 님이… 저 안에 있다고요? 무슨 일이 있었던 거죠?"),
                new Line("에르벤의 잔영", "봉인이 갈라진 날, 결계에 바친 기억이 혼돈에 뒤섞여 내게 돌아왔다. 지키고 싶던 마음만 남아, 이제는 누구든 침입자로 보는구나."),
                new Line("에르벤의 잔영", "저 사람은 오랫동안 이 문을 지켰다. 부디 이제는 쉬게 해 다오."),
                new Line("제자", "알겠어요. 문을 열어 주세요.")
            }, () =>
            {
                ervenStage = ErvenStage.TrialDoor;
                ReplaceWithOpenDoor();
                Objective("오른쪽 문 너머 시련의 제단으로 가세요.");
            });
        }

        IEnumerator ChangeRoomBackdrop(string backdrop, Action setup, Action onReady = null)
        {
            transitioning = true;
            interactionText.gameObject.SetActive(false);
            velocity = depthVelocity = 0;
            for (float t = 0; t < .35f; t += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, t / .35f);
                yield return null;
            }
            fade.color = Color.black;
            SetRoomBackdrop(background, RoomTexture(backdrop));
            setup();
            for (float t = 0; t < .45f; t += Time.deltaTime)
            {
                fade.color = new Color(0, 0, 0, 1f - t / .45f);
                yield return null;
            }
            fade.color = Color.clear;
            transitioning = false;
            onReady?.Invoke();
        }

        void SetUpErvenTrial()
        {
            ervenStage = ErvenStage.Trial;
            roomDoor.gameObject.SetActive(false);
            echo.gameObject.SetActive(false);
            playerRect.anchoredPosition = new Vector2(-690, -367.2f);
            guardStoryBody ??= GuardSprite("ErvenUnifiedArt", new Rect(16, 0, 475, 887));
            guardBattleIdle ??= GuardSprite("ErvenGuard", new Rect(160, 70, 520, 780));
            guardBattleAttack ??= GuardSprite("ErvenGuard", new Rect(935, 70, 780, 780));
            slime = RoomProp("Corrupted gatekeeper", guardStoryBody, 68, 84, 59);
            Objective("시련의 제단 · 최초의 문지기");
        }

        void BeginErvenTrial() => Begin(new[] {
            new Line("문지기 에르벤", "아무도 들이지 않는다. 내가 서 있는 한, 이 문은 열리지 않아."),
            new Line("제자", "에르벤 님, 저는 봉인을 고치러 왔어요."),
            new Line("문지기 에르벤", "물러서라! 또다시 이 문을 열게 둘 순 없다!")
        }, StartBattle);

        void BeginErvenPurification()
        {
            shard = RoomProp("Shard of purification", "PurifiedShard", 56, 80, 12);
            Begin(new[] {
                new Line("문지기 에르벤", "지팡이가… 왜 이렇게 무겁지? 잠깐. 너는 아까 나를 뭐라고 불렀지?"),
                new Line("제자", "에르벤 님이요. 이 문 앞에서 님의 기억을 만났어요. 여기까지 와서 꼭 그분을 쉬게 해 달라고 했어요."),
                new Line("문지기 에르벤", "내가 너를 여기로 보냈다고? …발밑에 떨어진 파편을 내게 가져다주겠니? 금이 간 곳에서 저 빛이 새어 나오는구나.")
            }, () =>
            {
                ervenStage = ErvenStage.Shard;
                Objective("제단의 파편을 조사해 에르벤을 정화하세요.");
            });
        }

        void UsePurifiedShard() => StartCoroutine(PurifyWithShard());

        IEnumerator PurifyWithShard()
        {
            transitioning = true;
            inventoryShard = shard.sprite;
            Vector2 from = shard.rectTransform.anchoredPosition + Vector2.up * 48f;
            Vector2 to = slime.rectTransform.anchoredPosition + Vector2.up * 350f;
            yield return CarryPurifyingLight(from, to, new Color(.83f, .76f, 1f));
            shard.gameObject.SetActive(false);
            yield return ChangeRoomBackdrop("Room5Purified", () =>
            {
                Destroy(slime.gameObject);
                purifiedErvenBody ??= GuardSprite("ErvenUnifiedArt", new Rect(597, 0, 503, 887));
                slime = RoomProp("Purified Erven", purifiedErvenBody, 68, 84, 58);
            }, () => Begin(new[] {
                new Line("에르벤", "이제 네 얼굴이 보이는구나. 아까는 문 너머에서 동료들 목소리만 들렸어. 네가 나를 여기로 불러 줬구나."),
                new Line("제자", "문은 제가 지킬게요. 스승님과 함께 이 결계를 고칠 거예요."),
                new Line("에르벤", "그렇다면… 이제 이 문을 떠나도 되겠구나. 가기 전에 내게 남은 힘을 너에게 주마. 앞으로 조금이라도 더 버틸 수 있도록.")
            }, () => StartCoroutine(BestowErvenBlessing())));
        }

        IEnumerator CarryPurifyingLight(Vector2 from, Vector2 to, Color color)
        {
            Sound("Purify", .58f);
            var light = Label("Purifying light", scenery, "✦", from, new Vector2(172, 172), 126, color);
            for (float t = 0; t < .85f; t += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0, 1, t / .85f);
                light.rectTransform.anchoredPosition = Vector2.Lerp(from, to, progress) +
                    Vector2.up * (Mathf.Sin(progress * Mathf.PI) * 82f);
                light.rectTransform.localScale = Vector3.one * Mathf.Lerp(.5f, 1.24f, progress);
                light.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 145f);
                yield return null;
            }
            Destroy(light.gameObject);
        }

        IEnumerator BestowErvenBlessing()
        {
            transitioning = true;
            yield return CarryPurifyingLight(slime.rectTransform.anchoredPosition + Vector2.up * 350f,
                playerRect.anchoredPosition + Vector2.up * 175f, new Color(1f, .84f, .46f));
            if (!hasErvenBlessing)
            {
                hasErvenBlessing = true;
                heroHp = HeroMaxHp;
            }
            for (float t = 0; t < .72f; t += Time.deltaTime)
            {
                slime.color = new Color(1f, 1f, 1f, 1f - t / .72f);
                slime.rectTransform.anchoredPosition += Vector2.up * (24 * Time.deltaTime);
                yield return null;
            }
            slime.gameObject.SetActive(false);
            hasPurifiedShard = true;
            Sound("Shard", .58f);
            RefreshInventory();
            ervenStage = ErvenStage.Return;
            Objective("정화의 파편 획득 · 왼쪽 출구로 돌아가세요.");
            transitioning = false;
            Begin(new[] { new Line("시스템 안내", $"에르벤의 축복을 받았습니다. 최대 HP {ErvenBlessingHp} 증가 · 최대 HP {HeroMaxHp}.") }, null);
        }

        void ReturnToErvenChamber()
        {
            Destroy(echo.gameObject);
            Destroy(roomDoor.gameObject);
            roomDoor = MakeRoomDoor(false);
            playerRect.anchoredPosition = new Vector2(510, -367.2f);
            SetUpErvenChamber(true);
            Objective("잔영에게 돌아가 파편에 대해 물어보세요.");
        }

        void SayFarewellToErven() => Begin(new[] {
            new Line("에르벤의 잔영", "고맙다. 그 파편에는 혼돈이 걷힌 뒤 남은 결계의 빛이 깃들어 있다. 다음 방의 서재에서 네 스승이 남긴 마도서를 열 수 있을 거다."),
            new Line("제자", "스승님도 에르벤 님처럼 위험한 거예요?"),
            new Line("에르벤의 잔영", "네 스승이 지금까지 어떻게 버텨 왔는지, 그 책에서 직접 읽어 보거라.")
        }, () => StartCoroutine(FinishErvenChamber()));

        IEnumerator FinishErvenChamber()
        {
            yield return FadeEcho();
            OpenRoomDoor();
        }

        void SetUpFinalDoorPedestal()
        {
            pedestal = RoomProp("Final door pedestal", "Pedestal", 50, 84, 26);
            var fingers = new[] {
                new Vector2(.22f, .49f), new Vector2(.36f, .72f), new Vector2(.49f, .80f),
                new Vector2(.62f, .76f), new Vector2(.74f, .65f)
            };
            var print = PaintBattleSprite(28, 36, uv =>
            {
                float opacity = 1f - ((uv - new Vector2(.51f, .39f)) * new Vector2(3.6f, 4.8f)).magnitude;
                foreach (var finger in fingers)
                    opacity = Mathf.Max(opacity, 1f - ((uv - finger) * new Vector2(15f, 5.8f)).magnitude);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(opacity * 3f));
            });
            for (int i = -2; i <= 2; i++)
            {
                float y = i == 0 ? 253f : Mathf.Abs(i) == 1 ? 238f : 217f;
                var mark = Picture("Archmage handprint", pedestal.transform, print, new Vector2(i * 44f, y),
                    new Vector2(27f, 25f), false);
                mark.color = new Color(.20f, .24f, .38f, .38f);
                mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -i * 7f);
            }
        }

        void ReadFinalDoorPedestal()
        {
            Begin(new[] {
                new Line("석대에 새겨진 글", "이 문 너머에 혼돈을 가두었다. 문을 지나 결계의 수식을 완성하면, 열 겹의 봉인이 다시 이어진다.")
            }, () => StartCoroutine(RevealFinalDoorEcho()));
        }

        IEnumerator RevealFinalDoorEcho()
        {
            transitioning = true;
            echo = RoomProp("Erven at the final seal", "Echo", 59, 84, 49);
            echo.color = new Color(EchoTint.r, EchoTint.g, EchoTint.b, 0f);
            yield return CarryPurifyingLight(playerRect.anchoredPosition + Vector2.up * 140f,
                echo.rectTransform.anchoredPosition + Vector2.up * 282f, new Color(.77f, .84f, 1f));
            for (float t = 0; t < .64f; t += Time.deltaTime)
            {
                echo.color = Color.Lerp(new Color(EchoTint.r, EchoTint.g, EchoTint.b, 0f), EchoTint, t / .64f);
                yield return null;
            }
            echo.color = EchoTint;
            transitioning = false;
            Begin(new[] {
                new Line("에르벤의 잔영", "네가 앞서 열어 온 문에도 이 석대와 같은 푸른 선이 있었지. 기억하느냐?"),
                new Line("제자", "네. 수식을 풀 때마다 선이 다시 켜졌어요. 그 선이 다 여기까지 이어져요?"),
                new Line("에르벤의 잔영", "그래. 앞선 문들에 새긴 식은 끊어진 길을 한 겹씩 되잇는 법이다. 안쪽의 마지막 식을 완성하면 그 빛이 중심에서 바깥까지 이어지고, 열 겹이 다시 닫힌다."),
                new Line("제자", "다섯 분이 남긴 기억도 그 안에 있는 거죠?"),
                new Line("에르벤의 잔영", "그렇다. 다섯이 처음 이 문을 닫던 날, 네 스승은 바깥에서 파동을 막고 나는 틈 안쪽에 남은 혼돈을 붙들었다. 그러는 동안 나머지 세 사람이 수식을 완성했지."),
                new Line("제자", "그럼 이번에도 누군가 안으로 들어가야 하나요?"),
                new Line("에르벤의 잔영", "혼돈이 터지기 전에 식을 마칠 수 있으면 좋겠구나. 나는 이 파편의 빛을 따라 네 곁에 있겠다. 먼저 저 문부터 열어 보자.")
            }, () => StartCoroutine(BeginFinalDoorPuzzle()));
        }

        IEnumerator BeginFinalDoorPuzzle()
        {
            transitioning = true;
            for (float t = 0; t < .48f; t += Time.deltaTime)
            {
                echo.color = new Color(EchoTint.r, EchoTint.g, EchoTint.b, EchoTint.a * (1f - t / .48f));
                yield return null;
            }
            echo.gameObject.SetActive(false);
            transitioning = false;
            Begin(new[] {
                new Line("제자", "더하기, 빼기, 곱하기, 나누기. 여기까지 오면서 전부 한 번씩 풀었어. 순서대로 하면 돼.")
            }, ShowRoomQuestion);
        }

        IEnumerator OpenFinalDoor()
        {
            transitioning = true;
            pedestal.color = new Color(.62f, .89f, 1f);
            Vector2 start = pedestal.rectTransform.anchoredPosition + Vector2.up * 31f;
            Vector2 end = roomDoor.rectTransform.anchoredPosition + Vector2.up * 31f;
            var trace = Panel("Last seal illuminated path", scenery, start, new Vector2(0f, 5f),
                new Color(.40f, .77f, .99f, .78f));
            trace.GetComponent<Image>().raycastTarget = false;
            trace.pivot = new Vector2(0f, .5f);
            for (float t = 0; t < .65f; t += Time.deltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, t / .65f);
                trace.sizeDelta = new Vector2((end.x - start.x) * progress, 5f);
                yield return null;
            }
            OpenRoomDoor();
            var aura = PaintBattleSprite(64, 64, uv =>
            {
                float falloff = Mathf.Clamp01(1f - (uv - Vector2.one * .5f).magnitude * 2f);
                return new Color(1f, 1f, 1f, falloff * falloff);
            });
            var glow = Picture("Light spilling from the final door", roomDoor.transform, aura, new Vector2(0f, 258f),
                new Vector2(660f, 700f), false);
            glow.color = new Color(.67f, .36f, .93f, 0f);
            for (float t = 0; t < .62f; t += Time.deltaTime)
            {
                float light = Mathf.Sin(t / .62f * Mathf.PI);
                glow.color = new Color(.67f, .36f, .93f, .64f * light);
                yield return null;
            }
            Destroy(glow.gameObject);
            Destroy(aura);
            Destroy(trace.gameObject);
            transitioning = false;
            Begin(new[] {
                new Line("제자", "스승님, 마지막 문까지 열어 뒀어요.")
            }, null);
        }

        void SetUpStudy()
        {
            pedestal = RoomProp("Study lectern", "Lectern", 51, 84, 29);
            grimoire = RoomProp("Sealed grimoire", "GrimoireClosed", 51, 64, 10);
            echo = RoomProp("Erven's memory in the study", "Echo", 34, 84, 48);
            echo.color = EchoTint;
            studyEchoExplained = false;
        }

        void SpeakToStudyEcho()
        {
            if (!studyBookRead)
            {
                Begin(new[] {
                    new Line("에르벤의 잔영", "나를 쉬게 해 줘서 고맙다. 네가 챙긴 파편이 이 방까지 내 기억을 이끌어 줬구나."),
                    new Line("에르벤의 잔영", "독서대 위에 네 스승의 마도서가 있다. 파편을 가까이 대면 열릴 거다. 먼저 읽고 오너라. 그러면 내가 그 책에 담지 못한 이야기를 해 주마.")
                }, () => Objective("독서대의 마도서를 조사하세요."));
                return;
            }
            if (studyEchoExplained)
            {
                Begin(new[] { new Line("에르벤의 잔영", "네 스승이 남긴 쪽지를 기억하거라. 그 수식을 마치면, 이 결계도 마침내 다시 닫힐 거다.") }, null);
                return;
            }
            Begin(new[] {
                new Line("에르벤의 잔영", "고맙다. 네가 가져온 파편 덕분에 저 책이 다시 열리는 걸 볼 수 있었구나."),
                new Line("제자", "다섯 분이 각자의 기억을 남겼다고 쓰여 있었어요. 어떤 기억을 바치셨어요?"),
                new Line("에르벤의 잔영", "결계를 세우기 전, 우리 다섯은 이 서재에 모여 수식을 맞췄다. 밖에선 이미 등불이 하나씩 꺼지고 있었지. 나는 다시 그 불을 볼 수 있다면 기억 하나쯤 내어줄 수 있다고 생각했다."),
                new Line("에르벤의 잔영", "문을 지킨다는 약속은 남았지만, 우리가 누구를 위해 그 약속을 했는지는 점점 흐려졌다. 틈에서 돌아온 목소리를 내 동료의 것이라 믿고 귀를 기울인 것도 그때부터였어."),
                new Line("제자", "스승님은 틈을 메울 때마다 힘이 줄었다고 적으셨어요. 그래서 도서관의 등불 하나도 켜기 힘드셨구나."),
                new Line("에르벤의 잔영", "다른 이들이 떠난 뒤에는 네 스승만 여기까지 내려왔다. 금이 간 자리마다 수식을 다시 새기고, 아침이면 빈손으로 도서관에 돌아갔지. 마지막 기록에도 결계가 아니라 네 수업 이야기가 남아 있더구나."),
                new Line("제자", "책갈피 뒤의 쪽지도 읽었어요. 마지막 수식을 제가 완성하라는 말씀이죠?"),
                new Line("에르벤의 잔영", "그래. 지금까지 문에서 풀어 온 수식에는 모두 다음 문을 여는 일이 담겨 있었다. 마지막 식은 결계 자체를 닫을 거다. 네 스승은 네가 그 순서를 기억할 거라고 믿었어."),
                new Line("에르벤의 잔영", "이 일을 끝내고 나면, 원할 때 이 서재로 돌아오렴. 저 마도서에는 우리 대마법사들이 평생 익힌 마법과 수식이 담겨 있다."),
                new Line("에르벤의 잔영", "어려운 장도 있겠지만 네가 오늘 해 온 것처럼 한 장씩 읽으면 결국 다 익힐 수 있을 거다. 언젠가 우리 다섯보다 더 뛰어난 대마법사가 될지도 모르지.")
            }, () =>
            {
                studyEchoExplained = true;
                Objective("오른쪽에 열린 문으로 이동하세요.");
            });
        }

        void ReadStudyBook()
        {
            if (!hasPurifiedShard) return;
            if (studyBookRead)
            {
                Begin(new[] { new Line("마도서 · 계산 순서",
                    "곱셈과 나눗셈을 덧셈·뺄셈보다 먼저 계산한다. 우선순위가 같을 때는 왼쪽부터 풀어라.") }, null);
                return;
            }
            StartCoroutine(OpenStudyBook());
        }

        IEnumerator OpenStudyBook()
        {
            transitioning = true;
            var light = Label("Shard resonance", scenery, "✦", grimoire.rectTransform.anchoredPosition + Vector2.up * 68,
                new Vector2(180, 180), 104, new Color(.84f, .67f, 1f));
            for (float t = 0; t < .65f; t += Time.deltaTime)
            {
                light.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 120);
                light.rectTransform.localScale = Vector3.one * Mathf.Lerp(.35f, 1.20f, t / .65f);
                yield return null;
            }
            Destroy(light.gameObject);
            Destroy(grimoire.gameObject);
            grimoire = RoomProp("Teacher's open grimoire", "GrimoireOpen", 51, 64, 11);
            transitioning = false;
            Begin(new[] {
                new Line("마도서 · 속표지", "다섯이 함께 세운 봉인의 기록. 마지막 식을 맡은 벨로안이 엮다."),
                new Line("제자", "벨로안… 석비에 있던 그 이름이야. 이 책을 엮은 사람이었구나."),
                new Line("마도서 · 첫 장", "혼돈을 가둘 결계를 완성했다. 다섯은 각자 간직하고 싶었던 기억과 감정의 일부를 결계에 남겼다. 오늘부터 다시 저녁이 되면 사람들이 집집마다 등불을 밝힐 수 있을 것이다."),
                new Line("마도서 · 그 뒤의 기록", "혼돈은 아직 살아 있다. 안에서 조금씩 결계를 갉아먹고 있다. 우리는 틈이 생길 때마다 마력으로 메웠다. 동료들이 하나둘 세상을 떠났고, 에르벤마저 혼돈에 잠식되어 목숨을 잃었다. 결계를 보강할 수 있는 사람은 이제 나 하나다."),
                new Line("마도서 · 마지막 기록", "틈을 메울 때마다 내 마력이 줄어든다. 오늘은 도서관의 등불 하나 밝히기도 버거웠다. 그래도 내일 수업은 평소대로 해야겠다. 제자에게 덧셈을 가르치기로 했다."),
                new Line("제자", "아침마다 그렇게 기침하셨던 게… 수십 년 동안 혼자 결계를 고치고 계셨던 거구나."),
                new Line("마도서 · 책갈피 뒤의 쪽지", "혹시 네가 여기까지 내려왔다면, 결계 중심의 마지막 수식을 찾아라. 배운 순서대로 빈칸을 채우면 결계가 다시 닫힌다. 스승이라고 해서 너보다 더 잘할 수 있는 일은 아니다."),
                new Line("제자", "스승님, 저 그 수업 잘 기억해요. 마지막 식도 풀어 볼게요.")
            }, () =>
            {
                studyBookRead = true;
                heroHp = HeroMaxHp;
                Begin(new[] { new Line("시스템 안내", "체력을 회복했습니다. 마도서를 다시 조사하면 나눗셈과 계산 순서 힌트를 읽을 수 있습니다.") },
                    () =>
                    {
                        OpenRoomDoor();
                        Objective("잔영과 이야기하거나 열린 문으로 이동하세요.");
                    });
            });
        }
    }
}
