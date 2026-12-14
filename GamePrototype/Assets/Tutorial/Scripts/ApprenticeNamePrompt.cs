using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        const int MaxApprenticeNameLength = 16;
        string apprenticeName = "제자";
        string nameDraft = "";
        string nameComposition = "";
        int nameCompositionEndFrame = -1;
        RectTransform namePrompt;
        Text nameLabel;
        Button nameConfirm;
        Keyboard nameKeyboard;

        void ShowApprenticeNamePrompt()
        {
            var canvas = dialoguePanel.GetComponentInParent<Canvas>().transform;
            var cream = new Color(.97f, .93f, .85f);
            var plum = new Color(.24f, .18f, .30f);
            namePrompt = Panel("Apprentice name prompt", canvas, Vector2.zero, Vector2.zero, Color.black);
            SetIntroBounds(namePrompt, Vector2.zero, Vector2.one);
            var frame = Panel("Name prompt frame", namePrompt, Vector2.zero, new Vector2(680, 356), new Color(.68f, .50f, .30f));
            var panel = Panel("Name prompt card", frame, Vector2.zero, new Vector2(668, 344), cream);
            Label("Title", panel, "제자의 이름을 정하세요", new Vector2(0, 104), new Vector2(568, 66), 38, ink);
            var field = Panel("Name field", panel, new Vector2(0, 15), new Vector2(500, 76), new Color(1, .98f, .94f));
            nameLabel = Label("Name text", field, "", Vector2.zero, new Vector2(460, 68), 30, ink);
            nameLabel.supportRichText = false;
            nameLabel.resizeTextForBestFit = true;
            nameLabel.resizeTextMinSize = 16;
            nameLabel.resizeTextMaxSize = 30;
            nameLabel.alignment = TextAnchor.MiddleLeft;
            Label("Name input help", panel, "한글·영문 입력  ·  Ctrl+V 붙여넣기",
                new Vector2(0, -39), new Vector2(524, 34), 19, ink);

            var confirm = Panel("Confirm name", panel, new Vector2(0, -97), new Vector2(214, 65), plum);
            nameConfirm = confirm.gameObject.AddComponent<Button>();
            nameConfirm.targetGraphic = confirm.GetComponent<Image>();
            nameConfirm.navigation = new Navigation { mode = Navigation.Mode.None };
            nameConfirm.onClick.AddListener(ConfirmApprenticeName);
            Label("Start", confirm, "시작", Vector2.zero, new Vector2(196, 60), 28, Color.white);
            EventSystem.current?.SetSelectedGameObject(null);
            AttachNameKeyboard(Keyboard.current);
            RefreshApprenticeName();
        }

        void OnApplicationFocus(bool focused)
        {
            if (focused && namePrompt != null) AttachNameKeyboard(Keyboard.current);
        }

        void AttachNameKeyboard(Keyboard keyboard)
        {
            if (nameKeyboard != null)
            {
                nameKeyboard.onTextInput -= AppendNameCharacter;
                nameKeyboard.onIMECompositionChange -= ComposeName;
                nameKeyboard.SetIMEEnabled(false);
            }
            nameKeyboard = keyboard;
            if (nameKeyboard == null) return;
            nameKeyboard.onTextInput += AppendNameCharacter;
            nameKeyboard.onIMECompositionChange += ComposeName;
            nameKeyboard.SetIMEEnabled(true);
            UpdateNameImeCursor();
        }

        void AppendNameCharacter(char character)
        {
            if (char.IsControl(character) || nameDraft.Length >= MaxApprenticeNameLength) return;
            nameDraft += character;
            RefreshApprenticeName();
        }

        void ComposeName(IMECompositionString composition)
        {
            string next = composition.ToString();
            if (nameComposition.Length > 0 && next.Length == 0) nameCompositionEndFrame = Time.frameCount;
            nameComposition = next;
            RefreshApprenticeName();
        }

        void UpdateApprenticeNamePrompt(Keyboard keyboard)
        {
            if (keyboard != nameKeyboard) AttachNameKeyboard(keyboard);
            if (keyboard == null || nameComposition.Length > 0 || nameCompositionEndFrame == Time.frameCount) return;
            if ((keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed) && keyboard.vKey.wasPressedThisFrame)
            {
                var clipboard = StringInfo.GetTextElementEnumerator(GUIUtility.systemCopyBuffer);
                while (clipboard.MoveNext())
                {
                    string element = clipboard.GetTextElement();
                    if (nameDraft.Length + element.Length > MaxApprenticeNameLength) break;
                    if (!char.IsControl(element, 0)) nameDraft += element;
                }
                RefreshApprenticeName();
                return;
            }
            if (keyboard.backspaceKey.wasPressedThisFrame && nameDraft.Length > 0)
            {
                int[] characters = StringInfo.ParseCombiningCharacters(nameDraft);
                nameDraft = nameDraft.Substring(0, characters[characters.Length - 1]);
                RefreshApprenticeName();
            }
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                ConfirmApprenticeName();
        }

        void RefreshApprenticeName()
        {
            nameLabel.text = nameDraft + nameComposition + "│";
            nameConfirm.interactable = !string.IsNullOrWhiteSpace(nameDraft + nameComposition);
            UpdateNameImeCursor();
        }

        void UpdateNameImeCursor()
        {
            if (nameKeyboard == null) return;
            RectTransform rect = nameLabel.rectTransform;
            float width = Mathf.Min(nameLabel.preferredWidth, rect.rect.width);
            Vector2 position = RectTransformUtility.WorldToScreenPoint(null,
                rect.TransformPoint(new Vector3(rect.rect.xMin + width, rect.rect.yMin)));
            nameKeyboard.SetIMECursorPosition(new Vector2(position.x, Screen.height - position.y));
        }

        void ConfirmApprenticeName()
        {
            string chosen = (nameDraft + nameComposition).Trim().Normalize();
            if (chosen.Length > MaxApprenticeNameLength) return;
            if (chosen.Length == 0) return;
            apprenticeName = chosen;
            AttachNameKeyboard(null);
            EventSystem.current?.SetSelectedGameObject(null);
            namePrompt.gameObject.SetActive(false);
            Destroy(namePrompt.gameObject);
            namePrompt = null;
            StartLibraryDialogue();
        }

        void OnDestroy()
        {
            if (nameKeyboard != null) AttachNameKeyboard(null);
            if (bossPaperMaterial != null) Destroy(bossPaperMaterial);
        }
    }
}
