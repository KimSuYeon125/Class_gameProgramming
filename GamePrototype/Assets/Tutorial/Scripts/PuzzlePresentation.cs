using UnityEngine;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        static readonly Color puzzleWarning = new Color(.59f, .19f, .23f);
        static readonly Color puzzleGold = new Color(.75f, .53f, .24f);
        RawImage roomPuzzleArt, roomTimerArt;
        Image roomPuzzleSheet, timerTrack, timerFill;

        void StyleBookPuzzle()
        {
            var root = (RectTransform)puzzlePanel.transform;
            var artwork = PuzzleArtwork("Watercolor puzzle frame", root, "PuzzleParchment", Vector2.zero, 1040);
            if (artwork == null) return;

            root.GetComponent<Image>().color = Color.clear;
            artwork.transform.SetAsFirstSibling();
            foreach (var label in root.GetComponentsInChildren<Text>(true))
            {
                if (label.name == "Puzzle title")
                {
                    label.rectTransform.anchoredPosition = new Vector2(0, 214);
                    label.fontStyle = FontStyle.Bold;
                    label.fontSize = 35;
                }
                else if (label.name == "Equation")
                {
                    label.text = "2 + □ = 5";
                    label.fontStyle = FontStyle.Bold;
                    label.fontSize = 66;
                }
                else if (label == puzzleFeedback)
                {
                    label.rectTransform.anchoredPosition = new Vector2(0, -208);
                    label.fontSize = 25;
                }
            }
        }

        void BuildRoomPuzzleArt(RectTransform sheet)
        {
            roomPuzzleSheet = sheet.GetComponent<Image>();
            roomPuzzleArt = PuzzleArtwork("Watercolor puzzle frame", roomPanel, "PuzzleParchment", Vector2.zero, 1120);
            if (roomPuzzleArt != null) roomPuzzleArt.transform.SetAsFirstSibling();

            roomTimerArt = PuzzleArtwork("Watercolor timer plaque", sheet, "PuzzleTimerPlaque", new Vector2(399, 119), 168);
            if (roomTimerArt == null) return;
            roomTimerArt.transform.SetAsFirstSibling();
            var track = Panel("Timer track", roomTimerArt.transform, new Vector2(0, -17), new Vector2(96, 5),
                new Color(.42f, .29f, .39f, .25f));
            timerTrack = track.GetComponent<Image>();
            timerTrack.raycastTarget = false;
            var fill = Panel("Time left fill", track, Vector2.zero, Vector2.zero, puzzleGold);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            timerFill = fill.GetComponent<Image>();
            timerFill.raycastTarget = false;
        }

        void SetRoomPuzzleArt(bool puzzle)
        {
            bool framed = puzzle && roomPuzzleArt != null;
            if (roomPuzzleArt != null) roomPuzzleArt.gameObject.SetActive(framed);
            roomPanel.GetComponent<Image>().color = framed ? Color.clear : border;
            roomPuzzleSheet.color = framed ? Color.clear : paper;
            roomPanel.anchoredPosition = new Vector2(puzzle ? 0 : -390, framed ? 0 : -208);
            heading.rectTransform.anchoredPosition = new Vector2(0, framed ? 232 : 210);
            heading.fontStyle = equation.fontStyle = framed ? FontStyle.Bold : FontStyle.Normal;
            heading.fontSize = framed ? 36 : 34;
            equation.fontSize = framed ? 67 : 60;
            timer.color = plum;
            bool plaque = framed && roomTimerArt != null;
            if (roomTimerArt != null) roomTimerArt.gameObject.SetActive(plaque);
            timer.rectTransform.anchoredPosition = plaque ? new Vector2(399, 127) : new Vector2(430, 210);
        }

        void UpdateQuestionTimer()
        {
            timer.text = Mathf.CeilToInt(timeLeft) + "초";
            if (timerTrack == null || !roomTimerArt.gameObject.activeSelf) return;

            bool urgent = timeLeft <= 5f;
            timer.color = urgent ? puzzleWarning : plum;
            timerFill.color = urgent ? puzzleWarning : puzzleGold;
            timerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(timeLeft / RoomPuzzleDuration), 1);
        }

        RawImage PuzzleArtwork(string name, RectTransform parent, string resource, Vector2 position, float width)
        {
            var texture = Resources.Load<Texture2D>(resource);
            if (texture == null) return null;

            var artwork = Raw(name, parent, texture);
            var rect = artwork.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, width * texture.height / texture.width);
            rect.anchoredPosition = position;
            return artwork;
        }
    }
}
