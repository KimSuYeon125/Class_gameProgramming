using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        const string IntroResourcePath = "OpeningIntro/";
        const int IntroCutCount = 8;
        RectTransform openingIntro;
        RawImage introArtwork;
        Text introDialogue;
        string[] introLines;
        int introCut;
        float introReveal;
        Text introHint;
        string introLine;
#if UNITY_EDITOR
        const string BattlePreviewCode = "8840";
        int battlePreviewCodeIndex;
        bool openingBattlePreview;
#endif

        bool ShowOpeningIntro()
        {
            var narration = Resources.Load<TextAsset>(IntroResourcePath + "Narration");
            introLines = narration == null ? null : narration.text.Replace("\r\n", "\n")
                .Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            if (introLines == null || introLines.Length != IntroCutCount)
            {
                Debug.LogWarning("Opening intro requires eight narration entries.", this);
                return false;
            }

            Transform canvas = dialoguePanel.GetComponentInParent<Canvas>().transform;
            openingIntro = Panel("Opening intro", canvas, Vector2.zero, Vector2.zero, Color.black);
            SetIntroBounds(openingIntro, Vector2.zero, Vector2.one);
            var artworkArea = Panel("Illustration area", openingIntro, Vector2.zero, Vector2.zero, Color.clear);
            artworkArea.GetComponent<Image>().raycastTarget = false;
            SetIntroBounds(artworkArea, new Vector2(.25f, .37f), new Vector2(.75f, .89f));
            introArtwork = Raw("Illustration", artworkArea, null);
            var fit = introArtwork.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            introDialogue = Label("Narration", openingIntro, "", Vector2.zero, Vector2.zero, 32, Color.white);
            SetIntroBounds(introDialogue.rectTransform, new Vector2(.13f, .13f), new Vector2(.87f, .36f));
            introDialogue.resizeTextForBestFit = true;
            introDialogue.resizeTextMinSize = 12;
            introDialogue.resizeTextMaxSize = 32;
            introDialogue.lineSpacing = 1.2f;

            introHint = Label("Advance hint", openingIntro, "SPACE  ·  다음", Vector2.zero, Vector2.zero,
                22, new Color(.72f, .72f, .72f));
            SetIntroBounds(introHint.rectTransform, new Vector2(.25f, .035f), new Vector2(.75f, .11f));

            var skip = Panel("Skip intro", openingIntro, new Vector2(-24, -24), new Vector2(140, 52),
                new Color(.19f, .19f, .19f));
            skip.anchorMin = skip.anchorMax = skip.pivot = Vector2.one;
            skip.anchoredPosition = new Vector2(-24, -24);
            var button = skip.gameObject.AddComponent<Button>();
            button.targetGraphic = skip.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(FinishOpeningIntro);
            Label("Skip label", skip, "스킵", Vector2.zero, new Vector2(140, 52), 24, Color.white);

            introCut = 0;
            PresentIntroCut();
            return true;
        }

        static void SetIntroBounds(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        void PresentIntroCut()
        {
            introArtwork.texture = Resources.Load<Texture2D>(IntroResourcePath + (introCut + 1).ToString("00"));
            introLine = introLines[introCut].Trim();
            introReveal = 0;
            ShowIntroCharacters(0);
        }

        void UpdateOpeningIntro(Keyboard keyboard)
        {
#if UNITY_EDITOR
            if (openingBattlePreview || CheckBattlePreviewCode(keyboard)) return;
#endif
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                if (introReveal >= introLine.Length) AdvanceOpeningIntro();
                else
                {
                    introReveal = introLine.Length;
                    ShowIntroCharacters(introLine.Length);
                }
                return;
            }
            if (introReveal >= introLine.Length) return;
            int previous = (int)introReveal;
            introReveal = Mathf.Min(introLine.Length, introReveal + Time.unscaledDeltaTime * 36f);
            if ((int)introReveal != previous) ShowIntroCharacters((int)introReveal);
        }

        void ShowIntroCharacters(int visible)
        {
            // Keep the next words in the text layout so wrapping stays steady as they appear.
            introDialogue.text = visible == introLine.Length ? introLine :
                introLine.Substring(0, visible) + "<color=#FFFFFF00>" + introLine.Substring(visible) + "</color>";
            introHint.text = visible < introLine.Length ? "SPACE  ·  문장 펼치기" :
                introCut == IntroCutCount - 1 ? "SPACE  ·  시작" : "SPACE  ·  다음";
        }

        void AdvanceOpeningIntro()
        {
            introCut++;
            if (introCut == IntroCutCount) FinishOpeningIntro();
            else PresentIntroCut();
        }

        void FinishOpeningIntro()
        {
#if UNITY_EDITOR
            if (openingBattlePreview) return;
#endif
            CloseOpeningIntro();
            StartCoroutine(ShowPrologueCard());
        }

        IEnumerator ShowPrologueCard()
        {
            transitioning = true;
            yield return ShowChapterCard("프롤로그", "마법 도서관", backgrounds[0], new Rect(.25f, 0, .5f, 1));
            ExplorationMusic(0);
            transitioning = false;
            ShowApprenticeNamePrompt();
        }

        IEnumerator ShowChapterCard(string chapter, string location, Texture backdrop, Rect crop)
        {
            var card = Panel("Chapter title", fade.transform.parent, Vector2.zero, Vector2.zero, new Color(.08f, .06f, .13f));
            card.SetAsLastSibling();
            SetIntroBounds(card, Vector2.zero, Vector2.one);
            var group = card.gameObject.AddComponent<CanvasGroup>();
            var gold = new Color(.90f, .78f, .58f);
            var artwork = Raw("Chapter backdrop", card, backdrop);
            SetIntroBounds(artwork.rectTransform, Vector2.zero, Vector2.one);
            artwork.uvRect = crop;
            var veil = Panel("Title shade", card, Vector2.zero, Vector2.zero, new Color(.09f, .06f, .12f, .66f));
            SetIntroBounds(veil, Vector2.zero, Vector2.one);
            foreach (float side in new[] { -1f, 1f })
            {
                Panel("Gold horizontal border", card, new Vector2(0, side * 456), new Vector2(1744, 2), gold);
                Panel("Gold vertical border", card, new Vector2(side * 872, 0), new Vector2(2, 912), gold);
                foreach (float height in new[] { -1f, 1f })
                    Label("Corner ornament", card, "◇", new Vector2(side * 872, height * 456), new Vector2(50, 50), 34, gold);
            }
            Label("Chapter", card, chapter, new Vector2(0, 82), new Vector2(640, 54), 30, gold);
            Label("Ornament", card, "✦", new Vector2(0, 28), new Vector2(80, 50), 28, gold);
            Label("Location", card, location, new Vector2(0, -48), new Vector2(1000, 110), 74, Color.white);
            for (float t = 0; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Clamp01(Mathf.Min(t, 1.8f - t) / .3f);
                yield return null;
            }
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }

        void CloseOpeningIntro()
        {
            openingIntro.gameObject.SetActive(false);
            Destroy(openingIntro.gameObject);
            openingIntro = null;
            introArtwork = null;
            introDialogue = null;
            introLines = null;
        }

#if UNITY_EDITOR
        bool CheckBattlePreviewCode(Keyboard keyboard)
        {
            if (keyboard == null) return false;

            char digit = keyboard.digit8Key.wasPressedThisFrame || keyboard.numpad8Key.wasPressedThisFrame ? '8' :
                keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame ? '4' :
                keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame ? '0' : '\0';
            if (digit == '\0' && !keyboard.anyKey.wasPressedThisFrame) return false;

            if (digit == BattlePreviewCode[battlePreviewCodeIndex]) battlePreviewCodeIndex++;
            else battlePreviewCodeIndex = digit == '8' ? 1 : 0;
            if (battlePreviewCodeIndex < BattlePreviewCode.Length) return false;

            openingBattlePreview = true;
            StartCoroutine(EnterRoom(3, () =>
            {
                CloseOpeningIntro();
                echo.gameObject.SetActive(false);
                watch.gameObject.SetActive(false);
                echoGone = true;
                slime.gameObject.SetActive(true);
                StartBattle();
            }));
            return true;
        }
#endif
    }
}
