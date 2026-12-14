using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        static readonly Question CoreSealQuestion = new("(8 × 3) − (42 ÷ □) + 1 = 19", "24 − 6 + 1 = 19", 7, 6, 7, 8);
        static readonly float[] CoreStops = { -1100f, 0f, 900f };
        const string EpilogueApprenticeName = "미아";
        int coreStop;
        bool coreEpilogue, coreBossRevealed, coreApprenticeRetreating;
        Image coreGlyph, coreBarrier, coreTether, apprenticeWard;
        RawImage coreFarewellArt;
        Sprite revisedTeacherStanding, adultApprenticePortrait, newApprenticePortrait, coreTeacherPortrait;
        Sprite GetRevisedTeacher() => revisedTeacherStanding ??=
            LoadTeacherSprite("TeacherStanding");
        bool ChaosBattle => room == 10;
        int ChaosPhase => enemyHp <= 25 ? 3 : enemyHp <= 55 ? 2 : 1;
        float CurrentDodgeSeconds => ChaosBattle ? 6.65f : DodgeSeconds;

        void SetUpCoreRoom()
        {
            coreStop = 0;
            coreEpilogue = false;
            coreBossRevealed = false;
            playerRect.anchoredPosition = new Vector2(-1660f, -252f);
            cameraX = -960f;
            cameraVelocity = 0f;
            scenery.anchoredPosition = new Vector2(960f, 0f);
            coreGlyph = RoomProp("Fractured core seal", GetGuardSealArt(), 50f, 69f, 51f);
            coreGlyph.rectTransform.anchoredPosition = new Vector2(1325f, -205f);
            coreGlyph.color = new Color(.76f, .53f, .95f, .21f);
            slime = RoomProp("Manifestation of Chaos", "Chaos", 86f, 73f, 62f);
            slime.rectTransform.anchoredPosition = new Vector2(1550f, -247f);
            slime.gameObject.SetActive(false);
        }

        void ExploreCoreRoom()
        {
            if (coreEpilogue || coreStop >= CoreStops.Length || playerRect.anchoredPosition.x < CoreStops[coreStop]) return;
            switch (coreStop++)
            {
                case 0:
                    Begin(new[] {
                        new Line("제자", "여긴 너무 어두워. 뒤에 둔 문빛도 벌써 안 보여."),
                        new Line("제자", "회중시계 소리만 들려. 아까까진 초침이 거꾸로 움직였는데… 지금은 같은 자리만 떨고 있어."),
                        new Line("제자", "그래도 스승님이 길을 찾으실 수 있게 문은 열어 둬야 해. 조금만 더 가 보자.")
                    }, null);
                    break;
                case 1:
                    Begin(new[] {
                        new Line("제자", "벽에 금이 난 줄 알았는데, 가까이 보니 문마다 지나온 선이 안에서 만나고 있어."),
                        new Line("제자", "하나, 둘… 불이 살아 있는 선은 아홉 개. 내가 연 문이 하나도 빠지지 않았어."),
                        new Line("제자", "에르벤 님 말대로였어. 마지막 식을 푸는 건, 이 선들이 서로 끊어지지 않게 잇는 일이야."),
                        new Line("제자", "근데 발소리가 왜 두 번씩 나지? 내가 멈춰도 한 번 더 울려.")
                    }, null);
                    break;
                default:
                    Sound("Omen", .52f);
                    Begin(new[] {
                        new Line("의문의 소리", "그르르르… 드드득."),
                        new Line("제자", "저 앞에서 돌 긁는 소리가 났어. 벽의 금이 한곳으로 모이고 있어…")
                    }, () => StartCoroutine(RevealCoreBoss()));
                    break;
            }
        }

        IEnumerator RevealCoreBoss()
        {
            transitioning = true;
            coreBossRevealed = true;
            slime.color = Color.clear;
            slime.gameObject.SetActive(true);
            Sound("Omen", .45f);
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                slime.color = Color.Lerp(Color.clear, Color.white, Mathf.SmoothStep(0f, 1f, (t - .18f) / .8f));
                yield return null;
            }
            slime.color = Color.white;
            transitioning = false;
            Begin(new[] {
                new Line("제자", "저게 마지막 결계야. 벽의 금이 전부 한곳으로 모여들고 있어."),
                new Line("제자", "…잠깐. 내 발소리를 흉내 내던 게 저 안에 있었어."),
                new Line("혼돈", "열어 준 문이 아홉. 마지막 하나도 열어다오."),
                new Line("제자", "아까부터 나를 따라온 건 스승님이 아니었구나. 길을 비켜. 난 결계를 닫으러 왔어.")
            }, StartBattle);
        }

        void BeginCoreClimax() => StartCoroutine(ChaosReels());

        IEnumerator ChaosReels()
        {
            transitioning = true;
            slime.sprite = CreateRoomSprite("ChaosWounded");
            slime.gameObject.SetActive(true);
            Sound("Omen", .72f);
            libraryShakeUntil = Time.time + .8f;
            Vector2 position = slime.rectTransform.anchoredPosition;
            for (float t = 0; t < .85f; t += Time.deltaTime)
            {
                float impact = Mathf.Sin(t / .85f * Mathf.PI);
                slime.rectTransform.anchoredPosition = position +
                    new Vector2(Mathf.Sin(t * 35f) * 33f, -26f) * impact;
                slime.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -impact * 7f);
                yield return null;
            }
            slime.rectTransform.anchoredPosition = position;
            slime.rectTransform.localRotation = Quaternion.identity;
            transitioning = false;
            Begin(new[] {
                new Line("제자", "겨우 멈췄어. 다리가 떨려서 제대로 서 있기도 힘들어…"),
                new Line("혼돈", "분하다. 내 몸을 부쉈다고 내가 열어 둔 틈까지 닫힌 줄 아느냐?"),
                new Line("제자", "부서진 가슴에서 빛이 다시 쏟아져 나와. 벽까지 흔들리고 있어!")
            }, () => StartCoroutine(BringCoreAllies()));
        }

        IEnumerator BringCoreAllies()
        {
            transitioning = true;
            if (teacher != null) Destroy(teacher.gameObject);
            coreTeacherPortrait = LoadTeacherSprite("TeacherPortraitSerious");
            var walkFrames = new Sprite[4];
            for (int i = 0; i < walkFrames.Length; i++)
                walkFrames[i] = GuardSprite("TeacherWalkCycle", new Rect(i * 443.5f, 0f, 443.5f, 887f));
            teacher = RoomProp("Teacher at the final seal", walkFrames[0], 50, 73, TeacherHeight / 10.8f);
            var entrance = new Vector2(-245f, -251f);
            var post = new Vector2(1080f, -251f);
            for (float t = 0; t < 2.6f; t += Time.deltaTime)
            {
                teacher.sprite = walkFrames[(int)(t * 11f) % walkFrames.Length];
                float step = Mathf.Sin(t * 17f);
                teacher.rectTransform.anchoredPosition = Vector2.Lerp(entrance, post, t / 2.6f)
                    + Vector2.up * (Mathf.Abs(step) * 11f);
                teacher.rectTransform.localRotation = Quaternion.Euler(0f, 0f, step * 1.4f);
                yield return null;
            }
            teacher.rectTransform.anchoredPosition = post;
            teacher.rectTransform.localRotation = Quaternion.identity;
            teacher.sprite = LoadTeacherSprite("TeacherStandingSerious");
            teacher.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                teacher.rectTransform.rect.height * teacher.sprite.rect.width / teacher.sprite.rect.height);
            echo = RoomProp("Erven to the teacher's left", "Echo", 50, 72, 47);
            echo.rectTransform.anchoredPosition = new Vector2(860f, -207f);
            echo.color = Color.clear;
            coreBarrier = Picture("Teacher's blue ward", scenery, GetGuardSealArt(),
                new Vector2(1305f, 48f), new Vector2(390f, 520f), false);
            Sound("Seal", .56f);
            for (float t = 0; t < .55f; t += Time.deltaTime)
            {
                echo.color = Color.Lerp(Color.clear, EchoTint, t / .55f);
                coreBarrier.color = new Color(.41f, .78f, 1f, .72f * t / .55f);
                yield return null;
            }
            echo.color = EchoTint;
            transitioning = false;
            Begin(new[] {
                new Line("스승", "뒤로 물러서렴. 내 뒤로 오거라.")
            }, () => StartCoroutine(RetreatBehindTeacher()));
        }

        IEnumerator RetreatBehindTeacher()
        {
            transitioning = true;
            coreApprenticeRetreating = true;
            Vector2 start = playerRect.anchoredPosition;
            Vector2 destination = start + Vector2.left * 245f;
            facingLeft = true;
            hasSideFacing = true;
            depthFacing = 0;
            running = false;
            for (float t = 0; t < .88f; t += Time.deltaTime)
            {
                Vector2 next = Vector2.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, t / .88f));
                float distance = Vector2.Distance(playerRect.anchoredPosition, next);
                playerRect.anchoredPosition = next;
                AnimatePlayer(true, distance);
                PlayFootstep(distance);
                yield return null;
            }
            playerRect.anchoredPosition = destination;
            facingLeft = false;
            AnimatePlayer(false);
            coreApprenticeRetreating = false;
            transitioning = false;
            Begin(new[] {
                new Line("스승", "에르벤, 왼쪽 틈을 잡아 주게!"),
                new Line("혼돈", "에르벤. 한 번 삼킨 이름인데, 또 나를 막으러 왔느냐."),
                new Line("에르벤의 잔영", "그 이름을 되찾게 해 준 아이가 바로 여기 있네. 이번엔 내가 지킬 차례야."),
                new Line("제자", "두 분 다 손을 놓으면 안 돼요. 제가 지금 식을 끝낼게요."),
                new Line("스승", "그래. 바깥쪽은 우리가 붙들고 있으마. 차근차근, 괄호 안부터 보렴.")
            }, () => StartCoroutine(EnterCoreRift()));
        }

        IEnumerator EnterCoreRift()
        {
            transitioning = true;
            Vector2 from = echo.rectTransform.anchoredPosition;
            for (float t = 0; t < .65f; t += Time.deltaTime)
            {
                echo.rectTransform.anchoredPosition = Vector2.Lerp(from, new Vector2(910f, -180f), t / .65f);
                echo.color = Color.Lerp(EchoTint, new Color(.78f, .80f, 1f, .54f), t / .65f);
                coreBarrier.rectTransform.localScale = Vector3.one * (1f + .06f * Mathf.Sin(t * 25f));
                yield return null;
            }
            Objective("두 사람이 버티는 동안 마지막 수식을 완성하세요.");
            transitioning = false;
            ShowRoomQuestion();
        }

        IEnumerator CompleteCoreSeal()
        {
            transitioning = true;
            Sound("Seal", .75f);
            coreGlyph.color = new Color(.53f, .86f, 1f, .96f);
            Vector2 seal = new Vector2(1480f, -190f);
            Vector2 from = slime.rectTransform.anchoredPosition;
            for (float t = 0; t < .85f; t += Time.deltaTime)
            {
                float p = t / .85f;
                fade.color = new Color(.55f, .80f, 1f, Mathf.Sin(p * Mathf.PI) * .54f);
                slime.rectTransform.anchoredPosition = Vector2.Lerp(from, seal, p);
                slime.rectTransform.localScale = Vector3.one * (1f - p * .25f);
                yield return null;
            }
            fade.color = Color.clear;
            Vector2 playerFrom = playerRect.anchoredPosition;
            Vector2 dragged = playerFrom + Vector2.right * 95f;
            var strand = Panel("Chaos reaches for the apprentice", scenery, Vector2.zero,
                new Vector2(1f, 22f), new Color(.78f, .39f, .91f, .78f));
            coreTether = strand.GetComponent<Image>();
            coreTether.raycastTarget = false;
            libraryShakeUntil = Time.time + .52f;
            Sound("Omen", .64f);
            for (float t = 0; t < .52f; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / .52f);
                playerRect.anchoredPosition = Vector2.Lerp(playerFrom, dragged, p);
                Vector2 tip = Vector2.Lerp(seal, playerRect.anchoredPosition + Vector2.up * 75f, p);
                Vector2 delta = tip - seal;
                strand.anchoredPosition = (tip + seal) * .5f;
                strand.sizeDelta = new Vector2(delta.magnitude, 14f + Mathf.Sin(t * 27f) * 7f);
                strand.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                yield return null;
            }
            transitioning = false;
            Begin(new[] {
                new Line("제자", "열 번째 문까지 빛이 닿았어요! 그런데 발이 바닥에서 안 떨어져요. 몸이 틈 쪽으로 끌려가요!"),
                new Line("혼돈", "나를 다시 가두느니 내 핵부터 부수겠다. 여기 있는 너희도, 이 지하도 전부 함께 끝나는 거다."),
                new Line("에르벤의 잔영", "핵에 마력이 몰리고 있어. 여기서 터지면 이 층만이 아니라 던전 전체가 무너진다."),
                new Line("스승", "폭발하기 전에 저걸 봉인 안쪽까지 밀어 넣어야 하네. 에르벤, 나와 함께해 주겠나?"),
                new Line("에르벤의 잔영", "가지. 자네가 아이를 감싸는 동안 내가 핵을 붙들고 있겠네."),
                new Line("제자", "잠깐만요! 그럼 두 분은 어떻게 나오시려고요?"),
                new Line("스승", "나를 보렴. 지금부터 네 몸은 내가 지킬 테니, 무슨 일이 있어도 보호막 안에 있어야 한다.")
            }, () => StartCoroutine(FinishCoreFarewell()));
        }

        IEnumerator FinishCoreFarewell()
        {
            transitioning = true;
            var teacherRect = teacher.rectTransform;
            var echoRect = echo.rectTransform;
            Vector2 teacherStart = teacherRect.anchoredPosition;
            Vector2 echoStart = echoRect.anchoredPosition;
            Vector2 apprenticeStart = playerRect.anchoredPosition;
            var wardArt = PaintBattleSprite(112, 144, uv =>
            {
                float radius = (uv - Vector2.one * .5f).magnitude * 2f;
                float rim = 1f - Mathf.SmoothStep(.012f, .09f, Mathf.Abs(radius - .89f));
                float fill = (1f - Mathf.SmoothStep(.79f, .92f, radius)) * .14f;
                return new Color(.56f + .35f * rim, .83f + .14f * rim, 1f, .78f * rim + fill);
            });
            Vector2 wardSize = playerRect.rect.size + new Vector2(124f, 105f);
            Vector2 wardOffset = Vector2.up * (playerRect.rect.height * .5f);
            apprenticeWard = Picture("Full-body shield around the apprentice", scenery, wardArt,
                apprenticeStart + wardOffset, wardSize, false);
            apprenticeWard.preserveAspect = false;
            Sound("Seal", .7f);
            for (float t = 0; t < .42f; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / .42f);
                apprenticeWard.rectTransform.localScale = Vector3.one * Mathf.Lerp(.12f, 1f, p);
                apprenticeWard.color = new Color(1f, 1f, 1f, p);
                yield return null;
            }
            apprenticeWard.rectTransform.localScale = Vector3.one;
            apprenticeWard.color = Color.white;
            Vector2 barrierCenter = new Vector2(1450f, 26f);
            coreBarrier.rectTransform.anchoredPosition = barrierCenter;
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / .8f);
                teacherRect.anchoredPosition = Vector2.Lerp(teacherStart, new Vector2(1418f, -247f), p);
                echoRect.anchoredPosition = Vector2.Lerp(echoStart, new Vector2(1230f, -191f), p);
                playerRect.anchoredPosition = apprenticeStart + Vector2.left * Mathf.Clamp01((p - .4f) / .6f) * 307f;
                apprenticeWard.rectTransform.anchoredPosition = playerRect.anchoredPosition + wardOffset;
                coreTether.color = new Color(.75f, .36f, .95f, .72f * (1f - p));
                coreBarrier.rectTransform.localScale = Vector3.one * (1f + .65f * p);
                slime.rectTransform.localScale = Vector3.one * (.75f - .55f * p);
                yield return null;
            }
            var artwork = RoomTexture("CoreFarewellSD");
            coreFarewellArt = Raw("The teacher and Erven farewell", fade.transform.parent, artwork);
            coreFarewellArt.transform.SetSiblingIndex(dialoguePanel.transform.GetSiblingIndex());
            float width = Mathf.Min(1f, 16f / 9f * artwork.height / artwork.width);
            float height = Mathf.Min(1f, artwork.width / (float)artwork.height * 9f / 16f);
            coreFarewellArt.uvRect = new Rect((1f - width) * .5f, (1f - height) * .5f, width, height);
            transitioning = false;
            Begin(new[] {
                new Line("스승", "미안하구나. 네가 더 크면 알려 주겠다고 했는데, 이제야 약속을 지키는구나. 내 이름은 벨로안이다. 저 석비에 새겨진 마지막 이름이 내 이름이란다."),
                new Line("제자", "벨로안… 그게 스승님이셨어요?"),
                new Line("스승", "그래. 나 벨로안은 너를 내 뒤를 이을 마법사로 인정한다. 내 이름과 뜻을 이어, 네가 지키고 싶은 사람들을 지켜 주는 새로운 대마법사가 되거라."),
                new Line("제자", "스승님…… 스승님!!!")
            }, () => StartCoroutine(CoreExplosion()));
        }

        IEnumerator CoreExplosion()
        {
            transitioning = true;
            Sound("CoreExplosion", .86f);
            libraryShakeUntil = Time.time + .46f;
            fade.color = Color.white;
            Destroy(coreFarewellArt.gameObject);
            coreFarewellArt = null;
            yield return new WaitForSeconds(.25f);
            coreTether.gameObject.SetActive(false);
            coreBarrier.gameObject.SetActive(false);
            slime.gameObject.SetActive(false);
            teacher.gameObject.SetActive(false);
            echo.gameObject.SetActive(false);
            cleared = true;
            UpdateMap();
            hasPurifiedShard = false;
            RefreshInventory();
            watch = RoomProp("Master's pocket watch", "Watch", 50, 80, 9);
            watch.rectTransform.anchoredPosition = playerRect.anchoredPosition + new Vector2(122f, 10f);
            for (float t = 0; t < 1.1f; t += Time.deltaTime)
            {
                fade.color = new Color(1f, 1f, 1f, 1f - t / 1.1f);
                apprenticeWard.color = new Color(1f, 1f, 1f, 1f - t / 1.1f);
                yield return null;
            }
            fade.color = Color.clear;
            Destroy(apprenticeWard.gameObject);
            Objective("열 겹의 봉인이 다시 이어졌습니다.");
            Sound("Clock", .49f);
            transitioning = false;
            Begin(new[] {
                new Line("제자", "스승님? 에르벤…?"),
                new Line("제자", "시계 소리가 들려. 스승님이 마지막으로 서 계셨던 곳에 떨어져 있어."),
                new Line("제자", "이 시계는 제가 가져갈게요. 스승님과 에르벤 님을 잊지 않도록.")
            }, () => StartCoroutine(ShowCoreEpilogue()));
        }

        IEnumerator ShowCoreEpilogue()
        {
            transitioning = true;
            for (float t = 0; t < .8f; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, t / .8f);
                yield return null;
            }
            fade.color = Color.black;
            coreEpilogue = true;
            yield return ShowEpilogueNarration();
            watch.gameObject.SetActive(false);
            coreGlyph.gameObject.SetActive(false);
            background.texture = backgrounds[0];
            ExplorationMusic(0);
            background.rectTransform.sizeDelta = new Vector2(3840f, 1080f);
            scenery.anchoredPosition = new Vector2(650f, 0f);
            adultApprenticePortrait = CreateRoomSprite("AdultApprenticeFront");
            newApprenticePortrait = CreateRoomSprite("NewApprenticeFront");
            leftPortrait.rectTransform.sizeDelta = new Vector2(525f, 655f);
            var adult = RoomProp("Adult apprentice wearing the pocket watch",
                GuardSprite("AdultApprentice", new Rect(147, 0, 453, 887)), 50, 80, 57f);
            adult.rectTransform.anchoredPosition = new Vector2(-445f, -425f);
            player.gameObject.SetActive(false);
            book.sprite = bookOpen;
            book.gameObject.SetActive(true);
            Objective("다시 밝힌 등불");
            for (float t = 0; t < .72f; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, 1f - t / .72f);
                yield return null;
            }
            fade.color = Color.clear;
            yield return ShowChapterCard("에필로그", "다시 밝힌 등불", backgrounds[0], new Rect(.25f, 0f, .5f, 1f));
            transitioning = false;
            Begin(new[] {
                new Line("제자", "어서 오렴. 이름이 뭐니?"),
                new Line(EpilogueApprenticeName, "미아예요. 선생님, 목에 걸고 계신 건 시계예요?"),
                new Line("제자", "내게 처음 마법을 가르쳐 주신 분의 시계란다. 긴장되는 날엔 이 소리를 들으면 조금 마음이 놓여."),
                new Line(EpilogueApprenticeName, "저도 선생님처럼 마법을 배울 수 있어요?"),
                new Line("제자", "그럼. 여기 앉아서 첫 장부터 같이 읽어 보자. 더하기부터 시작해 볼까?")
            }, ShowEnding);
        }

        IEnumerator ShowEpilogueNarration()
        {
            var overlay = Panel("Epilogue narration", fade.transform.parent,
                Vector2.zero, Vector2.zero, Color.black);
            SetIntroBounds(overlay, Vector2.zero, Vector2.one);
            overlay.SetAsLastSibling();
            var narration = Label("Narration", overlay, "", Vector2.zero,
                new Vector2(1350f, 350f), 38, Color.white);
            narration.alignment = TextAnchor.MiddleCenter;
            string[] pages = {
                "지하의 결계는 다시 닫혔다.\n스승님과 에르벤이 마지막 틈을 붙든 덕분에\n열 겹의 봉인이 이어지고, 혼돈은 지하 깊숙이 잠들었다.",
                "두 사람은 돌아오지 않았다.\n나는 스승님의 회중시계에 줄을 끼워 목에 걸었다.\n시계가 멎을 때마다 직접 태엽을 감았다.",
                "나의 스승님, 벨로안 님은 생전에 전 재산을 내게 물려주셨다.\n유산은 생각보다 훨씬 컸다. 덕분에 생활에 큰 어려움 없이\n공부를 이어 가고, 훗날 무너진 도서관을 다시 일으킬 수 있었다.",
                "여섯 번째 방의 서재로 돌아가, 그날 읽었던 마도서를 다시 펼쳤다.\n대마법사들이 남긴 수식을 하나씩 익히는 데 여러 해가 걸렸다.\n마지막 장을 덮을 무렵, 나도 대마법사라 불리게 되었다.",
                "무너진 서가를 다시 세우고, 젖은 책들을 한 권씩 말렸다.\n오래된 도서관의 문을 다시 여는 날,\n문 앞에는 마법을 배우고 싶다는 아이가 서 있었다."
            };
            foreach (string page in pages)
            {
                narration.text = page;
                float shownAt = Time.unscaledTime;
                yield return null;
                while (Time.unscaledTime - shownAt < .8f ||
                    !(Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                      Mouse.current?.leftButton.wasPressedThisFrame == true))
                    yield return null;
            }
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
        }

        void ShowEnding()
        {
            transitioning = true;
            var card = Panel("Ending", fade.transform.parent, Vector2.zero, Vector2.zero, new Color(.08f, .065f, .13f, .97f));
            SetIntroBounds(card, Vector2.zero, Vector2.one);
            card.SetAsLastSibling();
            Label("End", card, "END", new Vector2(0f, 245f), new Vector2(950f, 156f), 112, Color.white);
            Label("Ending title", card, "다시 밝힌 등불", new Vector2(0f, 95f), new Vector2(950f, 132f), 66, new Color(1f, .86f, .61f));
            Label("Ending status", card, "열 겹의 봉인  ·  완료", new Vector2(0f, -10f), new Vector2(700f, 74f), 28, Color.white);
            var restart = Panel("Restart story", card, new Vector2(0f, -143f), new Vector2(258f, 66f), plum);
            var button = restart.gameObject.AddComponent<Button>();
            button.targetGraphic = restart.GetComponent<Image>();
            button.onClick.AddListener(() => SceneManager.LoadScene(gameObject.scene.name));
            Label("Restart", restart, "처음부터", Vector2.zero, new Vector2(236f, 60f), 29, Color.white);
        }
        enum ChaosPattern { Collapse, Pincer, Refraction, Rings, Scissor }

        static readonly string[] ChaosLines = {
            "문을 닫겠다고? 그 사람들도 그렇게 말했지.",
            "다섯이 내 앞에 섰을 때도 네 얼굴을 하고 있었다. 자기들이 옳다고 믿는 얼굴.",
            "그들은 지상에 다시 등불을 밝히겠다고 했다. 그러고는 그 불빛이 닿지 않을 곳에 나를 가뒀지.",
            "세상은 그들을 대마법사라 부르지. 나는 그 이름들을 잊을 때마다 벽에 다시 새겼다.",
            "에르벤은 문밖에서 동료들이 돌아오길 기다렸다. 가장 먼저 대답해 준 건 나였지.",
            "처음엔 그도 내 목소리를 알아들었다. 오래 기다리다 보니, 누구 목소리든 반가웠겠지.",
            "네 스승은 에르벤이 쓰러진 뒤에도 밤마다 내려왔다. 새벽이면 또 네게 돌아갔고.",
            "아침마다 그 손이 떨리던 이유를 물어본 적 있니?",
            "네게 덧셈을 가르치던 그 손으로, 밤에는 금이 간 벽을 하나씩 짚었다.",
            "그 사람을 살리고 싶다면 지금이라도 멈춰라. 마지막 식까지 풀 이유는 없잖아.",
            "처음 이 문을 지킨 에르벤도 오래 버틸 수 있다고 믿었다. 그다음은 네 스승이었지.",
            "이제 네 차례라고 생각하니? 누가 정했지, 네 운명을?",
            "네가 등불 하나를 켜 보겠다고 들떴던 날에도, 저 아래에선 벽이 갈라지고 있었다.",
            "넌 내가 네 스승을 미워하는 이유가 궁금하지 않나? 그 사람은 내가 말을 걸 때마다 틈부터 메웠다.",
            "나를 봉인하고 올라가면 너도 매일 밤 돌아오게 될 거다. 네 스승이 그랬듯이."
        };

        readonly List<Vector2> chaosTiles = new();
        readonly List<Vector2[]> chaosPaths = new();
        static readonly Vector2 ChaosTileSize = new Vector2(229f, 117f);
        static readonly Color ChaosMagenta = new Color(.84f, .32f, .64f);
        static readonly Color ChaosViolet = new Color(.60f, .40f, .90f);
        ChaosPattern chaosPattern;
        Vector2 chaosArenaHalf, chaosArenaFrom, chaosArenaTarget;
        RectTransform chaosArenaShade, chaosArenaFrame;
        int chaosArenaWave;
        float chaosWarningStarted;
        const float ArenaResizeSeconds = .26f;

        void SetChaosArenaVisible(bool visible)
        {
            if (visible && chaosArenaShade == null)
            {
                chaosArenaShade = Panel("Outside the Chaos arena", battleField, Vector2.zero, FieldHalf * 2f,
                    new Color(.17f, .13f, .26f, .76f));
                chaosArenaShade.GetComponent<Image>().raycastTarget = false;
                chaosArenaShade.SetSiblingIndex(dodgeField.GetSiblingIndex());
                chaosArenaFrame = Panel("Moving Chaos arena frame", battleField, Vector2.zero, FieldHalf * 2f,
                    new Color(.84f, .73f, .98f));
                var frame = chaosArenaFrame.GetComponent<Image>();
                frame.sprite = battleRimSprite;
                frame.type = Image.Type.Sliced;
                frame.fillCenter = false;
                frame.raycastTarget = false;
                chaosArenaFrame.SetSiblingIndex(dodgeField.GetSiblingIndex() + 1);
            }
            if (chaosArenaShade != null)
            {
                chaosArenaShade.gameObject.SetActive(visible);
                chaosArenaFrame.gameObject.SetActive(visible);
            }
            dodgeField.GetComponent<Image>().color = visible ? new Color(.92f, .88f, .96f) : Color.clear;
            ApplyChaosArena(FieldHalf);
            chaosArenaWave = -1;
        }

        void ApplyChaosArena(Vector2 half)
        {
            chaosArenaHalf = half;
            dodgeField.sizeDelta = half * 2f;
            if (chaosArenaFrame != null) chaosArenaFrame.sizeDelta = half * 2f + Vector2.one * 5f;
        }

        bool ResizeChaosArenaForWave(float waveAge)
        {
            if (chaosArenaWave != nextWave)
            {
                chaosArenaWave = nextWave;
                chaosArenaFrom = chaosArenaHalf;
                if (GuardBattle)
                {
                    int shape = (nextWave + battleRound) % 3;
                    chaosArenaTarget = shape == 0 ? FieldHalf : shape == 1 ? new Vector2(680f, 165f) : new Vector2(554f, 149f);
                }
                else if (ChaosPhase == 1) chaosArenaTarget = FieldHalf;
                else
                {
                    int shape = (nextWave + battleRound) % 3;
                    chaosArenaTarget = shape == 0 ? new Vector2(196f, 196f) :
                        shape == 1 ? new Vector2(576f, 92f) :
                        ChaosPhase == 3 ? new Vector2(128f, 180f) : FieldHalf;
                }
                if (chaosArenaFrom != chaosArenaTarget)
                {
                    ClearBattleHazards();
                    battleMessage.text = "공간 왜곡 · 밝은 경계 안에서 움직이세요.";
                }
            }
            if (chaosArenaFrom == chaosArenaTarget) return false;
            float progress = Mathf.Clamp01(waveAge / ArenaResizeSeconds);
            if (progress < 1f || chaosArenaHalf != chaosArenaTarget)
            {
                ApplyChaosArena(Vector2.Lerp(chaosArenaFrom, chaosArenaTarget, Mathf.SmoothStep(0f, 1f, progress)));
                battleStar.anchoredPosition = ClampBattleStar(battleStar.anchoredPosition, chaosArenaHalf);
            }
            return progress < 1f;
        }

        Vector2 ChaosArenaScale => new Vector2(chaosArenaHalf.x / FieldHalf.x, chaosArenaHalf.y / FieldHalf.y);

        Question RollChaosQuestion()
        {
            int answer = Random.Range(3, 13);
            int quotient = Random.Range(3, 10);
            int term = Random.Range(3, 10);
            int factor = Random.Range(2, 6);
            int last = Random.Range(2, 8);
            int dividend = answer * quotient;
            string formula = Random.value < .5f
                ? $"({term} × {factor}) + ({dividend} ÷ ☆) − {last} = {term * factor + quotient - last}"
                : $"{term + last} − ({dividend} ÷ ☆) + ({term} × {factor}) = {term + last - quotient + term * factor}";
            int[] options = { answer - 1, answer, answer + 2 };
            for (int i = options.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (options[i], options[j]) = (options[j], options[i]);
            }
            return new Question(formula, formula.Replace("☆", answer.ToString()), answer, options);
        }

        void WarnChaosWave()
        {
            chaosTiles.Clear();
            chaosPaths.Clear();
            chaosPattern = (ChaosPattern)((battleRound * 3 + nextWave) % 5);
            Vector2 scale = ChaosArenaScale;
            Vector2 liveAim = battleStar.anchoredPosition;
            Vector2 aim = new Vector2(liveAim.x / scale.x, liveAim.y / scale.y);
            switch (chaosPattern)
            {
                case ChaosPattern.Collapse:
                {
                    int column = Mathf.Clamp(Mathf.RoundToInt(aim.x / 239f), -3, 3);
                    int near = column + (column >= 0 ? -1 : 1);
                    int row = Mathf.Clamp(Mathf.RoundToInt(aim.y / 128f), -1, 1);
                    int escapeRow = row == 0 ? (nextWave % 2 == 0 ? -1 : 1) : 0;
                    for (int x = -3; x <= 3; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        if (x == near && (y == escapeRow || (ChaosPhase < 3 && y == row))) continue;
                        if ((ChaosPhase < 3 || chaosArenaHalf.x <= 200f) && x == column && y == escapeRow) continue;
                        Vector2 tile = Vector2.Scale(new Vector2(x * 239f, y * 128f), scale);
                        chaosTiles.Add(tile);
                        var warning = Panel("Fracture preview", dodgeField, tile, Vector2.Scale(ChaosTileSize, scale),
                            WithOpacity(ChaosMagenta, .40f));
                        warning.GetComponent<Image>().raycastTarget = false;
                        laneWarnings.Add(warning.gameObject.AddComponent<CanvasGroup>());
                    }
                    battleMessage.text = "결계 붕괴 · 비어 있는 칸으로 이동하세요.";
                    break;
                }
                case ChaosPattern.Pincer:
                {
                    for (int side = -1; side <= 1; side += 2)
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 from = new Vector2(side * 870f, i * 152f);
                        Vector2 to = new Vector2(-side * 870f, -i * 145f);
                        Vector2 control = new Vector2(aim.x * .56f, aim.y * 1.45f + i * 84f);
                        chaosPaths.Add(QuadraticPairPath(from, control, to));
                    }
                    battleMessage.text = "교차 균열 · 휘어 들어오는 양쪽 궤도를 피하세요.";
                    break;
                }
                case ChaosPattern.Rings:
                {
                    Vector2 center = new Vector2(Mathf.Clamp(aim.x + (aim.x < 0 ? 112f : -112f), -570f, 570f), 0f);
                    for (int index = 0; index < 4; index++)
                    {
                        var path = new Vector2[15];
                        for (int i = 0; i < path.Length; i++)
                        {
                            float t = i / (float)(path.Length - 1);
                            float angle = index * Mathf.PI * .5f + t * Mathf.PI * 1.25f;
                            path[i] = center + new Vector2(Mathf.Cos(angle) * Mathf.Lerp(255f, 110f, t),
                                Mathf.Sin(angle) * Mathf.Lerp(155f, 68f, t));
                        }
                        chaosPaths.Add(path);
                    }
                    battleMessage.text = "나선 파편 · 안쪽으로 감겨 들어오는 궤도를 피하세요.";
                    break;
                }
                case ChaosPattern.Scissor:
                {
                    float center = Mathf.Clamp(aim.x, -640f, 640f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Vector2 from = new Vector2(center + i * 280f, -i * 215f);
                        Vector2 to = new Vector2(center - i * 270f, i * 220f);
                        chaosPaths.Add(QuadraticPairPath(from, new Vector2(center + i * 28f, aim.y), to));
                        chaosPaths.Add(QuadraticPairPath(from + Vector2.right * (i * 154f),
                            new Vector2(center + i * 157f, aim.y * .75f), to + Vector2.right * (i * 86f)));
                    }
                    battleMessage.text = "엇갈린 절단 · 위아래에서 닫히는 궤도를 피하세요.";
                    break;
                }
                default:
                {
                    float side = aim.x > 0 ? -1f : 1f;
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 from = new Vector2(side * 858f, i * 106f);
                        Vector2 turning = new Vector2(-side * 677f, Mathf.Clamp(aim.y + i * 44f, -153f, 153f));
                        var outward = QuadraticPairPath(from, new Vector2(0f, i * 264f), turning);
                        var inward = QuadraticPairPath(turning, new Vector2(0f, -i * 280f + 52f), from);
                        var path = new Vector2[outward.Length + inward.Length - 1];
                        outward.CopyTo(path, 0);
                        System.Array.Copy(inward, 1, path, outward.Length, inward.Length - 1);
                        chaosPaths.Add(path);
                    }
                    battleMessage.text = "뒤틀린 초침 · 파편이 돌아오는 두 번째 길도 피하세요.";
                    break;
                }
            }
            foreach (var path in chaosPaths)
            {
                for (int i = 0; i < path.Length; i++) path[i] = Vector2.Scale(path[i], scale);
                DrawChaosTrace(path);
            }
            battleStar.SetAsLastSibling();
        }

        void DrawChaosTrace(Vector2[] path)
        {
            var group = Panel("Chaos trajectory preview", dodgeField, Vector2.zero, Vector2.zero, Color.clear);
            group.GetComponent<Image>().enabled = false;
            laneWarnings.Add(group.gameObject.AddComponent<CanvasGroup>());
            for (int i = 1; i < path.Length; i++)
            {
                Vector2 step = path[i] - path[i - 1];
                bool returning = chaosPattern == ChaosPattern.Refraction && i > path.Length / 2;
                Color color = returning ? WithOpacity(ChaosMagenta, .29f) : WithOpacity(ChaosViolet, .44f);
                var segment = Panel("Chaos trajectory segment", group, (path[i] + path[i - 1]) * .5f,
                    new Vector2(step.magnitude + 4f, ChaosProjectileSize.y * .94f), color);
                segment.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg);
                segment.GetComponent<Image>().raycastTarget = false;
            }
        }

        void FireChaosWave()
        {
            Vector2 tileSize = Vector2.Scale(ChaosTileSize, ChaosArenaScale);
            foreach (var position in chaosTiles)
            {
                var tile = Panel("Core rupture", dodgeField, position, tileSize, WithOpacity(ChaosMagenta, .70f));
                tile.GetComponent<Image>().raycastTarget = false;
                var fissure = Picture("Rupturing seal", tile, GetAttackArt(AttackArt.Claw), Vector2.zero, tileSize * .83f, false);
                fissure.color = new Color(.93f, .78f, .96f);
                battleBolts.Add(new BattleBolt { Body = tile, Rectangular = true, HitRadius = tileSize * .5f,
                    ExpiresAt = battleAge + .47f, FadingEffect = tile.gameObject.AddComponent<CanvasGroup>(), ArtKind = AttackArt.Claw });
            }
            foreach (var path in chaosPaths)
            {
                bool returning = chaosPattern == ChaosPattern.Refraction;
                float duration = returning ? 1.32f : 1.16f;
                var art = returning ? AttackArt.Boomerang : AttackArt.Crystal;
                var size = ChaosProjectileSize;
                var projectile = Picture("Chaos shard", dodgeField, GetAttackArt(art), path[0], size, false);
                projectile.preserveAspect = false;
                projectile.color = returning ? ChaosMagenta : new Color(.74f, .59f, .97f);
                battleBolts.Add(new BattleBolt { Body = projectile.rectTransform, HitRadius = size * .47f,
                    Path = path, PathStart = battleAge, PathDuration = duration, ExpiresAt = battleAge + duration, ArtKind = art });
            }
        }

        Vector2 ChaosProjectileSize
        {
            get
            {
                Vector2 scale = ChaosArenaScale;
                Vector2 size = ChaosPhase == 3 ? new Vector2(84f, 70f) : new Vector2(73f, 55f);
                return size * Mathf.Clamp(Mathf.Sqrt(Mathf.Min(scale.x, scale.y)), .48f, 1f);
            }
        }

        void AnimateChaos()
        {
            bool windingUp = battlePhase == BattlePhase.Dodge && laneWarnings.Count > 0;
            bool hurt = battleAge < hurtUntil;
            float breath = Mathf.Sin(battleAge * (2.4f + ChaosPhase * .60f));
            var rect = battleEnemy.rectTransform;
            rect.anchoredPosition = new Vector2(hurt ? Mathf.Sin(battleAge * 64f) * 13f : breath * 9f,
                162f + breath * 8f - (windingUp ? 12f : 0f));
            rect.localScale = Vector3.one * (1f + breath * .044f + (windingUp ? .09f : 0f));
            rect.localRotation = Quaternion.Euler(0f, 0f, breath * 3f);
            battleEnemy.color = hurt ? new Color(1f, .68f, .80f) :
                Color.Lerp(Color.white, new Color(.95f, .46f, .76f), windingUp ? .55f : (ChaosPhase - 1) * .15f);
        }
    }
}
