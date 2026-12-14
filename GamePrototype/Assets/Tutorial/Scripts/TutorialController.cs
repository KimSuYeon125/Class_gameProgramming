using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace GamePrototype.Tutorial
{
    // Tutorial only: UI-space scenery keeps the hand-painted composition intact.
    public sealed partial class TutorialController : MonoBehaviour
    {
        public Texture2D[] backgrounds;
        public Sprite[] apprenticeWalk;
        public Sprite[] apprenticeRun, apprenticeWalkFront, apprenticeWalkBack;
        public Sprite apprenticeIdle, apprenticePortrait, teacherPortrait;
        public Sprite bookClosed, bookOpen, entranceDoor, monument;
        public Sprite numberBubble;
        public Font koreanFont;

        [SerializeField] RawImage background, nextBackground;
        [SerializeField] Image player, book, door, stone, leftPortrait, rightPortrait, fade;
        Image teacher, libraryPromptTarget;
        GameObject inventoryPanel, keyNotice;
        GameObject inventoryKey, inventoryKeyIcon, inventoryEmpty;
        Image inventoryItemImage;
        Sprite inventoryDungeonKey, inventoryShard;
        Text inventoryItemName, inventoryItemDescription;
        bool hasDungeonKey, entranceUnlocked;
        float keyNoticeTime;
        static readonly Vector2 StonePosition = new Vector2(880, -234);
        const float StoneFront = -262f;
        const float StonePlinthHalfWidth = 246f;
        Sprite apprenticeBackIdle;
        [SerializeField] RectTransform playerRect;
        [SerializeField] RectTransform scenery;
        [SerializeField] GameObject dialoguePanel, puzzlePanel, completionPanel;
        [SerializeField] Text speakerText, dialogueText, advanceText, objectiveText, interactionText, puzzleFeedback;
        enum Phase { Opening, Book, Puzzle, Practice, Crisis, Door, Ruins, Stone, Exit, Complete }
        Phase phase;
        struct Line
        {
            public string speaker, text;
            public Line(string speaker, string text) { this.speaker = speaker; this.text = text; }
        }
        Line[] lines;
        int lineIndex;
        float reveal, walkTime, velocity, depthVelocity, cameraX, cameraVelocity;
        bool running, hasSideFacing;
        int depthFacing;
        bool talking, transitioning, facingLeft, dialogueSpaceOnly;
        Action afterDialogue;
        const float FloorY = -420f;
        const float DepthMin = -480f, DepthMax = -350f;
        const float LibraryDepthMax = -405f;
        const float RuinsDepthMax = -238f;
        const float WorldLimit = 1760f;
        static readonly Vector2 BookPosition = new Vector2(-680, -258);
        static readonly Vector2 BookSize = new Vector2(160, 80);
        const float BookReach = 85f;
        const float TeacherX = -1188f;
        const float TeacherHeight = 554.04f;
        const float TeacherReach = 102f;
        const float DeskFrontY = -450f;
        const float LibraryStartX = 180f;
        const float Speed = 300f;
        const float RunSpeed = 600f;
        const float RuinsArrivalX = -1360f;
        const float WalkCycleDistance = 240f;
        public const float PlayerHeight = 380f;
        readonly Color ink = new Color(.20f, .16f, .22f);

        void Start()
        {
            InitializeGameAudio();
            // Scene-built UnityEvents do not persist AddListener callbacks; bind at runtime.
            StyleBookPuzzle();
            lessonAnswers = puzzlePanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < lessonAnswers.Length; i++)
            {
                int choice = i;
                lessonAnswers[i].gameObject.AddComponent<NumberBubbleMotion>();
                lessonAnswers[i].onClick.AddListener(() => ChooseAnswer(lessonQuestions[lessonQuestion].Options[choice]));
            }
            foreach (var label in puzzlePanel.GetComponentsInChildren<Text>(true))
                if (label.name == "Equation") lessonEquation = label;
            var inputModule = FindFirstObjectByType<InputSystemUIInputModule>();
            if (inputModule != null && inputModule.actionsAsset == null) inputModule.AssignDefaultActions();
            phase = Phase.Opening;
            ConfigureExploration();
            StyleVisualNovelDialogue();
            PlaceTeacher();
            BuildInventory();
            var backIdleTexture = Resources.Load<Texture2D>("ApprenticeBackIdle");
            if (backIdleTexture != null)
                apprenticeBackIdle = Sprite.Create(backIdleTexture, new Rect(0, 0, backIdleTexture.width, backIdleTexture.height), new Vector2(.5f, 0));
            // Start on the open floor to the right of the desk, never inside its legs.
            playerRect.anchoredPosition = new Vector2(LibraryStartX, FloorY);
            AnimatePlayer(false);
            dialoguePanel.SetActive(false);
            dialogueText.supportRichText = false;
            speakerText.supportRichText = false;
            speakerText.resizeTextForBestFit = true;
            speakerText.resizeTextMinSize = 13;
            speakerText.resizeTextMaxSize = speakerText.fontSize;
            puzzlePanel.SetActive(false);
            completionPanel.SetActive(false);
            interactionText.gameObject.SetActive(false);
            fade.color = Color.clear;
            nextBackground.color = Color.clear;
            ShowTitleScreen();
        }

        void StartLibraryDialogue()
        {
            StartCoroutine(BeginLibraryLesson());
        }

        void Update()
        {
            UpdateGameAudio();
            var keyboard = Keyboard.current;
            if (titleScreen != null)
            {
                if (titleSettings != null && titleSettings.gameObject.activeSelf &&
                    keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CloseTitleSettings();
                return;
            }
            if (gameplaySettings != null && gameplaySettings.gameObject.activeSelf)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CloseGameplaySettings();
                return;
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame &&
                openingIntro == null && namePrompt == null && !talking && !transitioning &&
                (inventoryPanel == null || !inventoryPanel.activeSelf))
            {
                ShowGameplaySettings();
                return;
            }
            if (openingIntro != null)
            {
                UpdateOpeningIntro(keyboard);
                return;
            }
            if (namePrompt != null)
            {
                UpdateApprenticeNamePrompt(keyboard);
                return;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TrySkipPrologue(keyboard)) return;
#endif
            if (room == 0) UpdateLibraryProps();
            if (libraryPractice)
            {
                UpdateLibraryPractice(keyboard);
                return;
            }
            if (keyNotice.activeSelf && Time.unscaledTime >= keyNoticeTime) keyNotice.SetActive(false);
            if (keyboard != null && keyboard.iKey.wasPressedThisFrame &&
                (inventoryPanel.activeSelf || (!talking && !transitioning && phase != Phase.Puzzle && (room == 0 || roomMode == RoomMode.Explore))))
            {
                inventoryPanel.SetActive(!inventoryPanel.activeSelf);
                interactionText.gameObject.SetActive(false);
                if (inventoryPanel.activeSelf)
                {
                    inventoryPanel.transform.SetAsLastSibling();
                    velocity = depthVelocity = 0;
                    AnimatePlayer(false);
                }
                return;
            }
            if (inventoryPanel.activeSelf)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) inventoryPanel.SetActive(false);
                return;
            }
            if (talking)
            {
                string full = lines[lineIndex].text;
                int previous = (int)reveal;
                reveal = Mathf.Min(full.Length, reveal + Time.deltaTime * 36f);
                if (previous != (int)reveal) dialogueText.text = full.Substring(0, (int)reveal);
                string advanceKey = dialogueSpaceOnly ? "SPACE" : "클릭 / SPACE";
                if (previous == 0 || previous < full.Length && reveal == full.Length)
                    advanceText.text = advanceKey + (reveal < full.Length ? " · 문장 펼치기" : " · 다음 대사  ▸");
                if ((keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                    (!dialogueSpaceOnly && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)) Advance();
                AnimatePlayer(false);
                return;
            }
            if (room != 0 && UpdateRooms(keyboard)) return;
            if (transitioning || phase == Phase.Puzzle || phase == Phase.Complete)
            {
                if (!coreApprenticeRetreating) AnimatePlayer(false);
                return;
            }
            Vector2 input = Vector2.zero;
            bool shift = false;
            if (keyboard != null)
            {
                if (keyboard.leftArrowKey.isPressed) input.x -= 1;
                if (keyboard.rightArrowKey.isPressed) input.x += 1;
                if (keyboard.upArrowKey.isPressed) input.y += 1;
                if (keyboard.downArrowKey.isPressed) input.y -= 1;
                shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            }
            Vector2 positionBeforeMove = playerRect.anchoredPosition;
            MovePlayer(input, shift, Time.deltaTime);
            promptShown = false;
            if (!UpdateMovementLesson(Mathf.Abs(playerRect.anchoredPosition.x - positionBeforeMove.x), keyboard))
            {
                if (room != 0) ExploreRoom();
                else UpdateLibraryPrompts();
            }
            if (!promptShown) interactionText.gameObject.SetActive(false);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        int prologueSkipDigits, prologueSkipTarget;

        bool TrySkipPrologue(Keyboard keyboard)
        {
            if (room != 0 || keyboard == null) return false;
            if (transitioning || libraryPractice)
            {
                prologueSkipDigits = 0;
                return false;
            }
            int target = keyboard.digit9Key.wasPressedThisFrame || keyboard.numpad9Key.wasPressedThisFrame ? 9 :
                keyboard.digit6Key.wasPressedThisFrame || keyboard.numpad6Key.wasPressedThisFrame ? 5 : 0;
            if (target == 0)
            {
                if (keyboard.anyKey.wasPressedThisFrame) prologueSkipDigits = 0;
                return false;
            }
            if (target != prologueSkipTarget)
            {
                prologueSkipTarget = target;
                prologueSkipDigits = 0;
            }
            if (++prologueSkipDigits < 4) return false;

            prologueSkipDigits = 0;
            talking = false;
            afterDialogue = null;
            dialoguePanel.SetActive(false);
            leftPortrait.gameObject.SetActive(false);
            rightPortrait.gameObject.SetActive(false);
            puzzlePanel.SetActive(false);
            inventoryPanel.SetActive(false);
            keyNotice.SetActive(false);
            if (movementLesson != null)
            {
                movementLesson.gameObject.SetActive(false);
                Destroy(movementLesson.gameObject);
                movementLesson = null;
            }
            hasDungeonKey = false;
            if (target == 9)
            {
                inventoryShard = CreateRoomSprite("PurifiedShard");
                hasPurifiedShard = true;
                hasErvenBlessing = true;
                heroHp = HeroMaxHp;
                studyBookRead = true;
            }
            RefreshInventory();
            HideLibraryProps();
            phase = Phase.Exit;
            StartCoroutine(EnterRoom(target));
            return true;
        }
#endif

        bool promptShown;

        void UpdateLibraryPrompts()
        {
            libraryPromptTarget = null;
            if ((phase == Phase.Book || phase == Phase.Door) && PromptTeacher()) return;
            if (phase == Phase.Book) PromptBook();
            else if (phase == Phase.Door)
                Prompt(48, entranceUnlocked ? "[F] 지하 유적으로 들어가기" : "[F] 열쇠로 문 열기",
                    entranceUnlocked ? EnterRuins : UnlockEntrance);
            else if (phase == Phase.Stone && Vector2.Distance(playerRect.anchoredPosition,
                new Vector2(StonePosition.x, StoneFront - 64f)) <= 125f)
            {
                libraryPromptTarget = stone;
                ShowPrompt("[F] 석비 조사하기", ReadStone);
            }
            else if (phase == Phase.Exit && playerRect.anchoredPosition.x > WorldLimit - 40) Complete();
        }

        void LateUpdate()
        {
            if (scenery == null || (room != 0 && room != 10) || coreEpilogue) return;
            float target = frameFlameLesson ? -480f : CameraTarget(playerRect.anchoredPosition.x);
            if (room == 10) target = coreBossRevealed ? 960f : Mathf.Min(target, 510f);
            cameraX = Mathf.SmoothDamp(cameraX, target, ref cameraVelocity, .16f);
            float shake = Time.time < libraryShakeUntil ? Mathf.Sin(Time.time * 104) * (libraryShakeUntil - Time.time) * 23 : 0;
            scenery.anchoredPosition = new Vector2(-cameraX + shake, 0);
            if (libraryPromptTarget != null && interactionText.gameObject.activeSelf)
            {
                RectTransform targetRect = libraryPromptTarget.rectTransform;
                interactionText.rectTransform.anchoredPosition = scenery.anchoredPosition +
                    targetRect.anchoredPosition + Vector2.up * (targetRect.rect.height + 36);
            }
        }

        static float CameraTarget(float x) => Mathf.Clamp(x - Mathf.Clamp(x, -300, 300), -960, 960);

        void MovePlayer(Vector2 input, bool shift, float deltaTime)
        {
            input = Vector2.ClampMagnitude(input, 1f);
            // Diagonal and front/back input remain walking, even while Shift is held.
            bool wantsRun = shift && Mathf.Abs(input.x) > 0 && Mathf.Approximately(input.y, 0);
            velocity = Mathf.MoveTowards(velocity, input.x * (wantsRun ? RunSpeed : Speed), deltaTime * 2600f);
            depthVelocity = Mathf.MoveTowards(depthVelocity, input.y * 150f, deltaTime * 1800f);
            if (!wantsRun) velocity = Mathf.Clamp(velocity, -Speed, Speed);
            Vector2 previous = playerRect.anchoredPosition;
            Vector2 next = previous + new Vector2(velocity, depthVelocity) * deltaTime;
            float limit = room == 0 ? WorldLimit : room == 10 ? 1740f : 870f;
            next.x = Mathf.Clamp(next.x, -limit, limit);
            bool inLibrary = phase == Phase.Book || phase == Phase.Door;
            bool inRuins = room == 0 && (phase == Phase.Stone || phase == Phase.Exit);
            float depthMax = inRuins ? RuinsDepthMax : inLibrary ? LibraryDepthMax : DepthMax;
            next.y = room == 10 ? Mathf.Clamp(next.y, -280f, -205f) : Mathf.Clamp(next.y, DepthMin, depthMax);
            if (inLibrary)
            {
                next = AvoidObstacle(previous, next, -1080, -320);
                if (teacher != null) next = AvoidObstacle(previous, next, TeacherX - 66, TeacherX + 66);
            }
            if (inRuins)
                next = AvoidObstacle(previous, next, StonePosition.x - StonePlinthHalfWidth, StonePosition.x + StonePlinthHalfWidth, StoneFront);
            playerRect.anchoredPosition = next;
            Vector2 moved = next - previous;
            if (Mathf.Abs(moved.x) < .001f) velocity = 0;
            if (Mathf.Abs(moved.y) < .001f) depthVelocity = 0;
            if (Mathf.Abs(moved.x) > .001f)
            {
                hasSideFacing = true;
                facingLeft = moved.x < 0;
                depthFacing = 0;
            }
            else if (Mathf.Abs(moved.y) > .001f) depthFacing = moved.y > 0 ? 1 : -1;
            bool wasRunning = running;
            running = wantsRun && Mathf.Abs(moved.x) > .001f;
            if (wasRunning != running) walkTime = 0;
            AnimatePlayer(moved.sqrMagnitude > .000001f, moved.magnitude);
            PlayFootstep(moved.magnitude);
        }

        // The desk and teacher block the rear lane. The front strip stays walkable.
        static Vector2 AvoidObstacle(Vector2 previous, Vector2 next, float left, float right, float front = DeskFrontY)
        {
            if (next.x <= left || next.x >= right || next.y <= front) return next;
            if (previous.y <= front) next.y = front;
            else if (previous.x >= right) next.x = right;
            else if (previous.x <= left) next.x = left;
            else next.x = right;
            return next;
        }

        void AnimatePlayer(bool walking, float distance = 0)
        {
            Sprite[] frames = depthFacing > 0 ? apprenticeWalkBack : depthFacing < 0 ? apprenticeWalkFront : apprenticeWalk;
            if (frames == null || frames.Length == 0) frames = apprenticeWalk;
            if (walking && frames != null && frames.Length > 0)
            {
                float cycleDistance = depthFacing == 0 ? WalkCycleDistance : 110f;
                walkTime = Mathf.Repeat(walkTime + distance / cycleDistance, 1f);
                int frame = Mathf.FloorToInt(walkTime * frames.Length);
                SetPlayerSprite(frames[frame]);
                // All new frames face right and share the same canvas and foot baseline.
                playerRect.localScale = new Vector3(depthFacing == 0 && facingLeft ? -1 : 1, 1, 1);
                playerRect.localRotation = Quaternion.Euler(0, 0, running ? (facingLeft ? 6f : -6f) : 0f);
            }
            else
            {
                Sprite idle = depthFacing > 0 && apprenticeBackIdle != null ? apprenticeBackIdle : apprenticeIdle;
                if (depthFacing == 0 && hasSideFacing && apprenticeWalk != null && apprenticeWalk.Length > 2)
                    idle = apprenticeWalk[2];
                SetPlayerSprite(idle);
                playerRect.localScale = new Vector3(depthFacing == 0 && hasSideFacing && facingLeft ? -1 : 1, 1, 1);
                playerRect.localRotation = Quaternion.identity;
                walkTime = 0;
            }
        }

        void SetPlayerSprite(Sprite sprite)
        {
            if (player.sprite != sprite) player.sprite = sprite;
            if (sprite == null) return;
            Vector2 size = new Vector2(PlayerHeight * sprite.rect.width / sprite.rect.height, PlayerHeight);
            if (playerRect.sizeDelta != size) playerRect.sizeDelta = size;
        }

        void PromptBook()
        {
            // Measure from the floor directly in front of the book, outside the desk collision.
            var approach = new Vector2(book.rectTransform.anchoredPosition.x, DeskFrontY);
            if ((playerRect.anchoredPosition - approach).sqrMagnitude > BookReach * BookReach) return;
            libraryPromptTarget = book;
            ShowPrompt("[F] 책 조사하기", OpenBook);
        }

        void PlaceTeacher()
        {
            var sprite = GetRevisedTeacher();
            if (sprite == null) return;
            teacher = Picture("Teacher at the desk", scenery, sprite, new Vector2(TeacherX, FloorY),
                new Vector2(TeacherHeight * sprite.rect.width / sprite.rect.height, TeacherHeight), true);
            teacher.transform.SetSiblingIndex(player.transform.GetSiblingIndex());
        }

        static Sprite LoadTeacherSprite(string resource)
        {
            var texture = Resources.Load<Texture2D>(resource);
            return texture == null ? null :
                Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, 0));
        }

        void UseSeriousTeacherExpression()
        {
            if (teacher != null) teacher.sprite = LoadTeacherSprite("TeacherStandingSerious");
            teacherPortrait = LoadTeacherSprite("TeacherPortraitSerious");
        }

        bool PromptTeacher()
        {
            var approach = new Vector2(TeacherX, DeskFrontY);
            if (teacher == null || (playerRect.anchoredPosition - approach).sqrMagnitude > TeacherReach * TeacherReach)
                return false;

            libraryPromptTarget = teacher;
            ShowPrompt("[F] 스승과 대화하기", TalkToTeacher);
            return true;
        }

        void TalkToTeacher()
        {
            string text = phase == Phase.Book
                ? "바로 옆 책상에 놓인 마법 서식을 보아라. 빈칸에 어떤 수를 더하면 식이 성립할지 천천히 생각해 보렴."
                : "책장 사이의 입구로 가거라. 서두르지 말고, 내가 가르쳐 준 것부터 하나씩 떠올려 보렴.";
            Begin(new[] { new Line("스승", text) }, null);
        }

        void Prompt(float x, string label, Action action, float range = 150f)
        {
            if (Mathf.Abs(playerRect.anchoredPosition.x - x) > range) return;
            if (Mathf.Abs(playerRect.anchoredPosition.y - FloorY) > 90f) return;
            interactionText.rectTransform.anchoredPosition = new Vector2(0, -180);
            ShowPrompt(label, action);
        }

        void ShowPrompt(string label, Action action)
        {
            promptShown = true;
            interactionText.gameObject.SetActive(true);
            interactionText.text = label;
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
            {
                Sound("Inspect", .42f);
                action();
            }
        }

        void Begin(Line[] sequence, Action finished, bool spaceOnly = false)
        {
            lines = sequence; lineIndex = 0; afterDialogue = finished; talking = true;
            dialogueSpaceOnly = spaceOnly;
            velocity = depthVelocity = 0; running = false;
            interactionText.gameObject.SetActive(false);
            dialoguePanel.SetActive(true);
            ShowLine();
        }

        void ShowLine()
        {
            reveal = 0; dialogueText.text = "";
            string speaker = lines[lineIndex].speaker;
            speakerText.text = speaker == "제자" ? apprenticeName : speaker;
            leftPortrait.gameObject.SetActive(speaker == "제자" && coreFarewellArt == null);
            if (speaker == "제자")
                leftPortrait.sprite = coreEpilogue ? adultApprenticePortrait : apprenticePortrait;
            bool echoSpeaking = (speaker == "의문의 잔영" || speaker == "에르벤의 잔영") && echo != null;
            bool guardSpeaking = speaker == "문지기 에르벤";
            bool purifiedSpeaking = speaker == "에르벤" && room == 5;
            bool newApprenticeSpeaking = coreEpilogue && speaker == EpilogueApprenticeName;
            rightPortrait.gameObject.SetActive(coreFarewellArt == null &&
                (speaker == "스승" || echoSpeaking || guardSpeaking || purifiedSpeaking || newApprenticeSpeaking));
            rightPortrait.sprite = newApprenticeSpeaking ? newApprenticePortrait :
                purifiedSpeaking ? GetPurifiedErvenPortrait() :
                guardSpeaking ? GetGuardStoryPortrait() : echoSpeaking ? GetEchoPortrait() :
                room == 10 && coreTeacherPortrait != null ? coreTeacherPortrait : teacherPortrait;
            rightPortrait.color = echoSpeaking ? new Color(.91f, .81f, 1f, .95f) : Color.white;
        }

        Sprite echoPortrait;

        Sprite GetEchoPortrait()
        {
            if (echoPortrait != null) return echoPortrait;
            var portrait = RoomTexture("EchoPortraitWatercolor") ?? RoomTexture("EchoPortrait");
            if (portrait != null)
            {
                echoPortrait = Sprite.Create(portrait, new Rect(0, 0, portrait.width, portrait.height), new Vector2(.5f, 0));
                return echoPortrait;
            }
            var texture = echo.sprite.texture;
            var crop = new Rect(0, Mathf.Floor(texture.height * .38f), texture.width, Mathf.Ceil(texture.height * .62f));
            echoPortrait = Sprite.Create(texture, crop, new Vector2(.5f, 0));
            return echoPortrait;
        }

        void Advance()
        {
            if (reveal < lines[lineIndex].text.Length)
            {
                reveal = lines[lineIndex].text.Length;
                dialogueText.text = lines[lineIndex].text;
                advanceText.text = (dialogueSpaceOnly ? "SPACE" : "클릭 / SPACE") + " · 다음 대사  ▸";
                return;
            }
            if (++lineIndex < lines.Length) { ShowLine(); return; }
            talking = false; dialoguePanel.SetActive(false);
            leftPortrait.gameObject.SetActive(false); rightPortrait.gameObject.SetActive(false);
            var callback = afterDialogue; afterDialogue = null; callback?.Invoke();
        }

        void Objective(string text) { objectiveText.text = text; }

        void RevealEntrance()
        {
            StartCoroutine(Crossfade(2, .4f, () => {
                door.gameObject.SetActive(true);
                Begin(new[] {
                    new Line("스승", "이 열쇠로 저 문을 열어라. 아래엔 수식이 새겨진 문들이 있다. 오늘 풀었던 것처럼 하나씩 열어 가거라."),
                    new Line("제자", "같이 가요. 저 혼자 가면 스승님은요?"),
                    new Line("스승", "내가 손을 떼면 틈이 더 벌어진다. 네가 아래로 내려갈 때까진 여기 있어야 해."),
                    new Line("제자", "그럼 제가 문을 열어 둘게요. 꼭 오셔야 해요."),
                    new Line("스승", "그래. 나도 곧 뒤따라가마.")
                }, GiveDungeonKey);
            }));
        }

        void GiveDungeonKey()
        {
            Sound("Shard", .48f);
            hasDungeonKey = true;
            phase = Phase.Door;
            RefreshInventory();
            keyNotice.SetActive(true);
            keyNoticeTime = Time.unscaledTime + 4f;
            Objective("책장 사이의 문으로 이동하세요. [F] 열쇠 사용");
        }

        void UnlockEntrance()
        {
            if (!hasDungeonKey || entranceUnlocked || transitioning) return;
            hasDungeonKey = false;
            RefreshInventory();
            keyNotice.SetActive(false);
            StartCoroutine(OpenEntrance());
        }

        IEnumerator OpenEntrance()
        {
            Sound("Door", .60f);
            transitioning = true;
            for (float t = 0; t < .7f; t += Time.deltaTime) { door.color = new Color(1,1,1,1-t/.7f); yield return null; }
            door.gameObject.SetActive(false); entranceUnlocked = true; transitioning = false;
            Objective("스승의 뜻을 따라, 책장 사이의 입구로 이동하세요. [F] 들어가기");
        }

        void EnterRuins() { StartCoroutine(Descend()); }
        IEnumerator Descend()
        {
            transitioning = true;
            for (float t = 0; t < .7f; t += Time.deltaTime) { fade.color = new Color(0,0,0,t/.7f); yield return null; }
            fade.color = Color.black;
            HideLibraryProps();
            ExplorationMusic(1);
            background.texture = backgrounds[3]; book.gameObject.SetActive(false); door.gameObject.SetActive(false);
            if (teacher != null) teacher.gameObject.SetActive(false);
            stone.gameObject.SetActive(true); playerRect.anchoredPosition = new Vector2(RuinsArrivalX, -320f);
            cameraX = CameraTarget(RuinsArrivalX); cameraVelocity = 0;
            scenery.anchoredPosition = new Vector2(-cameraX, 0);
            phase = Phase.Ruins;
            for (float t = 0; t < .7f; t += Time.deltaTime) { fade.color = new Color(0,0,0,1-t/.7f); yield return null; }
            fade.color = Color.clear; transitioning = false;
            phase = Phase.Stone;
            Objective("오른쪽 안쪽 벽에 있는 석비를 조사하세요. [F] 조사하기");
        }

        void ReadStone()
        {
            Begin(new[] {
                new Line("석비의 글", "혼돈을 가두고 이 결계를 세운 다섯 대마법사의 이름을 여기에 새긴다."),
                new Line("석비의 글", "최초의 문지기 에르벤, 리에나, 카르덴, 세레스. 그리고 마지막 봉인의 식을 새긴 벨로안."),
                new Line("제자", "에르벤이랑 다른 세 분은 도서관 책에서 본 이름들이야. 그런데 벨로안… 이 이름은 처음 봐."),
                new Line("제자", "스승님이 오실 때까지, 내가 먼저 길을 열어야 해.")
            }, () => { phase = Phase.Exit; Objective("튜토리얼 완료 · 오른쪽 끝으로 이동하세요."); });
        }

        void Complete() => StartCoroutine(EnterRoom(1));

        IEnumerator Crossfade(int index, float duration, Action finished)
        {
            transitioning = true; nextBackground.texture = backgrounds[index];
            for (float t = 0; t < duration; t += Time.deltaTime) { nextBackground.color = new Color(1,1,1,Mathf.SmoothStep(0, 1, t / duration)); yield return null; }
            background.texture = backgrounds[index]; nextBackground.color = Color.clear;
            transitioning = false; finished?.Invoke();
        }

        public void BuildVisuals()
        {
            var canvasObject = new GameObject("Tutorial Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
            var frame = new GameObject("Composition 16x9",typeof(RectTransform),typeof(AspectRatioFitter));
            frame.transform.SetParent(canvasObject.transform,false);
            var fit = frame.GetComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 16f/9;
            Transform root = frame.transform;
            background = Raw("Library background",root,backgrounds[0]);
            nextBackground = Raw("Background crossfade",root,backgrounds[0]); nextBackground.color = Color.clear;
            book = Picture("Book",root,bookClosed,BookPosition,BookSize,true);
            door = Picture("Entrance door",root,entranceDoor,new Vector2(48,-356),new Vector2(300,508),true); door.gameObject.SetActive(false);
            stone = Picture("Stone monument",root,monument,StonePosition,new Vector2(176,235),true); stone.gameObject.SetActive(false);
            player = Picture("Apprentice - arrow keys",root,apprenticeIdle,new Vector2(LibraryStartX,FloorY),new Vector2(PlayerHeight * apprenticeIdle.rect.width / apprenticeIdle.rect.height,PlayerHeight),true);
            playerRect = player.rectTransform;
            var top = Panel("Header",root,new Vector2(0,477),new Vector2(1800,80),new Color(.10f,.13f,.20f,.90f));
            Label("Chapter",top,"프롤로그  ·  마법 도서관",new Vector2(-600,0),new Vector2(530,65),28,new Color(.94f,.84f,.64f));
            objectiveText = Label("Objective",top,"스승과 대화하기",new Vector2(280,0),new Vector2(1040,65),25,Color.white);
            var controls = Panel("Controls",root,new Vector2(-430,-440),new Vector2(1000,42),new Color(.10f,.13f,.20f,.85f));
            Label("Controls text",controls,"방향키 이동  ·  Shift + ← → 달리기  ·  F 조사  ·  I 가방  ·  SPACE / 클릭 대화",Vector2.zero,new Vector2(980,38),20,Color.white);
            interactionText = Label("Interaction prompt",root,"[F] 조사하기",new Vector2(0,-180),new Vector2(750,64),30,Color.white);
            interactionText.GetComponent<Outline>().effectColor = new Color(0,0,0,.9f);
            interactionText.gameObject.SetActive(false);
            leftPortrait = Picture("Dialogue apprentice",root,apprenticePortrait,new Vector2(-625,-302),new Vector2(368,465),true);
            rightPortrait = Picture("Dialogue teacher",root,teacherPortrait,new Vector2(625,-302),new Vector2(490,620),true);
            dialoguePanel = Panel("Visual novel dialogue",root,new Vector2(0,-409),new Vector2(1800,212),Color.clear).gameObject;
            var namePlate = Panel("Speaker plate",dialoguePanel.transform,new Vector2(-696,102),new Vector2(312,60),Color.clear);
            speakerText = Label("Speaker",namePlate,"제자",Vector2.zero,new Vector2(236,44),28,new Color(1f,.93f,.80f));
            dialogueText = Label("Dialogue",dialoguePanel.transform,"",new Vector2(0,15),new Vector2(1620,118),30,new Color(.22f,.16f,.23f));
            dialogueText.alignment = TextAnchor.UpperLeft; dialogueText.lineSpacing = 1.22f;
            advanceText = Label("Advance",dialoguePanel.transform,"클릭 / SPACE · 다음 대사  ▸",new Vector2(592,-80),new Vector2(470,34),20,new Color(.36f,.27f,.34f));
            advanceText.alignment = TextAnchor.MiddleRight;
            puzzlePanel = Panel("Addition puzzle",root,new Vector2(0,20),new Vector2(930,490),new Color(.96f,.92f,.83f,.99f)).gameObject;
            Label("Puzzle title",puzzlePanel.transform,"마법 서식  ·  기초 덧셈",new Vector2(0,177),new Vector2(850,60),30,ink);
            Label("Equation",puzzlePanel.transform,"2 + □ = 5",new Vector2(0,67),new Vector2(850,100),60,ink);
            for (int i=0; i<3; i++) { int answer=i+2; Button("Number "+answer,puzzlePanel.transform,answer.ToString(),new Vector2((i-1)*190,-67),new Vector2(142,142)); }
            puzzleFeedback = Label("Feedback",puzzlePanel.transform,"숫자 버블을 클릭해 빈칸을 채우세요.",new Vector2(0,-180),new Vector2(850,70),24,ink);
            puzzlePanel.SetActive(false);
            completionPanel = Panel("Tutorial complete",root,Vector2.zero,new Vector2(1020,370),new Color(.10f,.13f,.20f,.97f)).gameObject;
            Label("Complete title",completionPanel.transform,"튜토리얼 완료",new Vector2(0,92),new Vector2(900,80),46,new Color(1,.88f,.65f));
            Label("Complete body",completionPanel.transform,"좌우 이동과 조사, 수식 퍼즐을 익혔습니다.\n1번 방 연결은 다음 단계에서 진행합니다.",new Vector2(0,-20),new Vector2(900,120),29,Color.white);
            completionPanel.SetActive(false);
            fade = Panel("Transition fade",root,Vector2.zero,new Vector2(1920,1080),Color.clear).GetComponent<Image>(); fade.raycastTarget=false;
            if (FindFirstObjectByType<EventSystem>() == null) new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            ConfigureExploration();
        }

        void StyleVisualNovelDialogue()
        {
            if (dialoguePanel == null) return;

            var box = (RectTransform)dialoguePanel.transform;
            box.anchoredPosition = new Vector2(0f, -409f);
            box.sizeDelta = new Vector2(1800f, 212f);
            var boxImage = box.GetComponent<Image>();
            if (boxImage != null)
            {
                boxImage.sprite = null;
                boxImage.color = Color.clear;
                boxImage.raycastTarget = true;
            }

            if (leftPortrait != null) leftPortrait.rectTransform.anchoredPosition = new Vector2(-625f, -302f);
            if (rightPortrait != null) rightPortrait.rectTransform.anchoredPosition = new Vector2(625f, -302f);

            var namePlate = (RectTransform)speakerText.transform.parent;
            foreach (Transform child in box)
                if (child != namePlate && child != dialogueText.transform && child != advanceText.transform)
                    Destroy(child.gameObject);
            foreach (Transform child in namePlate)
                if (child != speakerText.transform)
                    Destroy(child.gameObject);

            var rounded = MakeBattleShape(72, 22f, true);
            var hairline = MakeDialogueOutline(72, 18f, 2.2f);
            Color brass = new Color(.65f, .49f, .31f);
            Color paperFill = new Color(.98f, .95f, .88f, .99f);
            Color paperInk = new Color(.22f, .16f, .23f);

            DialogueSurface("Dialogue shadow", box, new Vector2(0f, -6f), new Vector2(1812f, 224f),
                new Color(.08f, .05f, .10f, .28f), rounded);
            DialogueSurface("Brass frame", box, Vector2.zero, new Vector2(1800f, 212f), brass, rounded);
            DialogueSurface("Parchment", box, Vector2.zero, new Vector2(1790f, 202f), paperFill, rounded);
            DialogueSurface("Inner filigree", box, Vector2.zero, new Vector2(1764f, 176f),
                new Color(.72f, .56f, .35f, .48f), hairline);

            foreach (float x in new[] { -864f, 864f })
            foreach (float y in new[] { -72f, 72f })
                Label("Corner filigree", box, "◇", new Vector2(x, y), new Vector2(26f, 26f),
                    18, new Color(.69f, .52f, .31f, .82f));

            var divider = Panel("Divider", box, new Vector2(0f, -56f), new Vector2(1640f, 2f),
                new Color(.65f, .49f, .31f, .36f));
            divider.GetComponent<Image>().raycastTarget = false;
            Label("Divider ornament", box, "◇", new Vector2(0f, -56f), new Vector2(24f, 24f),
                15, new Color(.65f, .49f, .31f, .78f));

            namePlate.anchoredPosition = new Vector2(-696f, 102f);
            namePlate.sizeDelta = new Vector2(312f, 60f);
            var plateImage = namePlate.GetComponent<Image>();
            if (plateImage != null)
            {
                plateImage.sprite = rounded;
                plateImage.type = Image.Type.Sliced;
                plateImage.color = brass;
                plateImage.raycastTarget = false;
            }
            DialogueSurface("Speaker plate inset", namePlate, Vector2.zero, new Vector2(304f, 52f),
                new Color(.27f, .19f, .31f), rounded);
            DialogueSurface("Speaker plate trim", namePlate, Vector2.zero, new Vector2(294f, 42f),
                new Color(.88f, .73f, .49f, .50f), hairline);
            foreach (float side in new[] { -1f, 1f })
                Label("Speaker plate ornament", namePlate, "◇", new Vector2(side * 128f, 0f),
                    new Vector2(20f, 20f), 13, new Color(.92f, .79f, .56f, .85f));

            speakerText.rectTransform.anchoredPosition = Vector2.zero;
            speakerText.rectTransform.sizeDelta = new Vector2(236f, 44f);
            speakerText.fontSize = 28;
            speakerText.color = new Color(1f, .93f, .80f);
            speakerText.alignment = TextAnchor.MiddleCenter;
            speakerText.transform.SetAsLastSibling();

            dialogueText.rectTransform.anchoredPosition = new Vector2(0f, 15f);
            dialogueText.rectTransform.sizeDelta = new Vector2(1620f, 118f);
            dialogueText.fontSize = 30;
            dialogueText.lineSpacing = 1.22f;
            dialogueText.color = paperInk;
            dialogueText.alignment = TextAnchor.UpperLeft;
            dialogueText.transform.SetAsLastSibling();

            advanceText.rectTransform.anchoredPosition = new Vector2(592f, -80f);
            advanceText.rectTransform.sizeDelta = new Vector2(470f, 34f);
            advanceText.fontSize = 20;
            advanceText.color = new Color(.36f, .27f, .34f);
            advanceText.alignment = TextAnchor.MiddleRight;
            advanceText.transform.SetAsLastSibling();
            namePlate.SetAsLastSibling();
        }

        static Sprite MakeDialogueOutline(int size, float radius, float thickness)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            float center = (size - 1) * .5f;
            float flat = size * .5f - radius;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var corner = new Vector2(Mathf.Max(0, Mathf.Abs(x - center) - flat), Mathf.Max(0, Mathf.Abs(y - center) - flat));
                float distance = corner.magnitude - radius;
                float outer = Mathf.Clamp01(.25f - distance);
                float inner = Mathf.Clamp01(distance + thickness + .25f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, outer * inner);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 23);
        }

        RectTransform DialogueSurface(string name, Transform parent, Vector2 position, Vector2 size, Color color, Sprite shape)
        {
            var surface = Panel(name,parent,position,size,color);
            var image = surface.GetComponent<Image>();
            image.sprite = shape;
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return surface;
        }

        public void ConfigureExploration()
        {
            if (scenery == null)
            {
                Transform viewport = background.transform.parent;
                if (viewport.GetComponent<RectMask2D>() == null) viewport.gameObject.AddComponent<RectMask2D>();
                var obj = new GameObject("Scrolling room", typeof(RectTransform));
                obj.transform.SetParent(viewport, false);
                scenery = obj.GetComponent<RectTransform>();
                scenery.anchorMin = scenery.anchorMax = new Vector2(.5f,.5f);
                scenery.sizeDelta = new Vector2(1920,1080);
                scenery.SetAsFirstSibling();
                foreach (Transform child in new Transform[] { background.transform, nextBackground.transform, book.transform, door.transform, stone.transform, player.transform })
                    child.SetParent(scenery, false);
            }
            foreach (RawImage image in new[] { background, nextBackground })
            {
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(3840,1080);
            }
            book.rectTransform.anchoredPosition = BookPosition;
            book.rectTransform.sizeDelta = BookSize;
            stone.rectTransform.anchoredPosition = StonePosition;
            stone.rectTransform.sizeDelta = new Vector2(176, 235);
            foreach (var label in GetComponentsInChildren<Text>(true))
                if (label.name == "Controls text")
                {
                    label.text = "방향키 이동  ·  Shift + ← → 달리기  ·  F 조사  ·  I 가방  ·  SPACE / 클릭 대화";
                    label.fontSize = 20;
                    label.rectTransform.sizeDelta = new Vector2(980,38);
                    var panel = (RectTransform)label.transform.parent;
                    panel.sizeDelta = new Vector2(1000,42);
                    panel.anchoredPosition = new Vector2(-430,-440);
                }
        }

        void BuildInventory()
        {
            Transform viewport = dialoguePanel.transform.parent;
            var parchment = new Color(.97f, .93f, .85f);
            var plum = new Color(.23f, .18f, .29f);
            var brass = new Color(.68f, .50f, .30f);
            var texture = Resources.Load<Texture2D>("DungeonKey");
            var icon = texture == null ? null : Sprite.Create(texture,
                new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);

            var overlay = Panel("Inventory backdrop", viewport, Vector2.zero, Vector2.zero, new Color(.08f, .06f, .12f, .68f));
            SetIntroBounds(overlay, Vector2.zero, Vector2.one);
            inventoryPanel = overlay.gameObject;
            var frame = Panel("Inventory frame", overlay, Vector2.zero, new Vector2(810, 438), brass);
            var panel = Panel("Inventory", frame, Vector2.zero, new Vector2(800, 428), parchment);
            var header = Panel("Bag header", panel, new Vector2(0, 168), new Vector2(800, 92), plum);
            Label("Title", header, "가방", new Vector2(-294, 0), new Vector2(155, 66), 39, parchment);
            var close = Panel("Close bag", header, new Vector2(312, 0), new Vector2(116, 48), new Color(.37f, .29f, .42f));
            var closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            closeButton.onClick.AddListener(() => inventoryPanel.SetActive(false));
            Label("Close", close, "닫기", Vector2.zero, new Vector2(110, 48), 23, parchment);

            var slotFrame = Panel("Item slot frame", panel, new Vector2(-242, -15), new Vector2(188, 188), brass);
            var slot = Panel("Item slot", slotFrame, Vector2.zero, new Vector2(178, 178), plum);
            inventoryDungeonKey = icon;
            inventoryItemImage = Picture("Inventory item", slot, icon, Vector2.zero, new Vector2(152, 152), false);
            inventoryKeyIcon = inventoryItemImage.gameObject;
            var details = Panel("Key details", panel, new Vector2(113, -15), new Vector2(477, 188), new Color(.90f, .83f, .72f));
            inventoryKey = details.gameObject;
            inventoryItemName = Label("Item name", details, "", new Vector2(0, 49), new Vector2(420, 48), 32, ink);
            inventoryItemName.alignment = TextAnchor.MiddleLeft;
            Panel("Description divider", details, new Vector2(0, 16), new Vector2(420, 2), brass);
            inventoryItemDescription = Label("Item description", details, "", new Vector2(0, -33), new Vector2(420, 86), 24, ink);
            inventoryItemDescription.alignment = TextAnchor.MiddleLeft;
            inventoryEmpty = Label("Empty bag", panel, "가방이 비어 있습니다.", new Vector2(113, -15),
                new Vector2(477, 90), 27, ink).gameObject;
            Label("Close hint", panel, "I / ESC  ·  닫기", new Vector2(0, -159), new Vector2(400, 48), 22, ink);
            RefreshInventory();
            inventoryPanel.SetActive(false);

            var notice = Panel("Key acquired", viewport, new Vector2(0, 345), new Vector2(650, 80), plum);
            notice.GetComponent<Image>().raycastTarget = false;
            Picture("Acquired key icon", notice, icon, new Vector2(-265, 0), new Vector2(60, 60), false);
            Label("Notice", notice, "지하 유적 열쇠를 얻었다!  [I] 가방", new Vector2(25, 0), new Vector2(540, 70), 29, parchment);
            keyNotice = notice.gameObject;
            keyNotice.SetActive(false);
        }

        void RefreshInventory()
        {
            bool hasItem = hasDungeonKey || hasPurifiedShard;
            inventoryKey.SetActive(hasItem);
            inventoryKeyIcon.SetActive(hasItem);
            inventoryEmpty.SetActive(!hasItem);
            inventoryItemImage.sprite = hasPurifiedShard ? inventoryShard : inventoryDungeonKey;
            inventoryItemName.text = hasPurifiedShard ? "정화의 파편" : "지하 유적 열쇠";
            inventoryItemDescription.text = hasPurifiedShard ? "에르벤이 남긴 결계의 빛.\n서재에 있는 스승의 마도서에 반응한다." :
                "스승이 건네준 열쇠.\n책장 사이에 숨겨진 지하 유적의 문을 연다.";
        }

        RawImage Raw(string name,Transform parent,Texture texture)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(RawImage)); obj.transform.SetParent(parent,false);
            var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=obj.GetComponent<RawImage>(); image.texture=texture; image.raycastTarget=false; return image;
        }
        Image Picture(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size,bool bottom)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(Image)); obj.transform.SetParent(parent,false);
            var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.pivot=bottom?new Vector2(.5f,0):new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
            var image=obj.GetComponent<Image>(); image.sprite=sprite; image.preserveAspect=true; image.raycastTarget=false; return image;
        }
        RectTransform Panel(string name,Transform parent,Vector2 position,Vector2 size,Color color)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(Image)); obj.transform.SetParent(parent,false);
            var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
            var image=obj.GetComponent<Image>(); image.color=color; image.raycastTarget=true; return rect;
        }
        Text Label(string name,Transform parent,string value,Vector2 position,Vector2 size,int fontSize,Color color)
        {
            var obj=new GameObject(name,typeof(RectTransform),typeof(Text),typeof(Outline)); obj.transform.SetParent(parent,false);
            var rect=obj.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f); rect.anchoredPosition=position; rect.sizeDelta=size;
            var text=obj.GetComponent<Text>(); text.font=koreanFont; text.text=value; text.fontSize=fontSize; text.color=color; text.alignment=TextAnchor.MiddleCenter; text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap; text.verticalOverflow=VerticalWrapMode.Truncate;
            obj.GetComponent<Outline>().effectColor=Color.clear; return text;
        }
        Button Button(string name,Transform parent,string label,Vector2 position,Vector2 size)
        {
            var rect=Panel(name,parent,position,size,Color.white);
            var image=rect.GetComponent<Image>(); image.sprite=numberBubble; image.preserveAspect=true;
            var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image;
            Label("Label",rect,label,Vector2.zero,size,40,ink);
            if (Application.isPlaying) button.gameObject.AddComponent<NumberBubbleMotion>();
            return button;
        }
    }
}

