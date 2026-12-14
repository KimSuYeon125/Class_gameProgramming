using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GamePrototype.Tutorial
{
    public sealed partial class TutorialController
    {
        RectTransform titleScreen, titleSettings, titleMenu;
        RectTransform gameplaySettings;
        Button titleStart;
        float titleMusicVolume, titleEffectsVolume;

        void ShowTitleScreen()
        {
            titleMusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", 1f));
            titleEffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("EffectsVolume", 1f));
            if (PlayerPrefs.HasKey("FullScreen"))
                Screen.fullScreen = PlayerPrefs.GetInt("FullScreen") == 1;

            titleScreen = Panel("Title screen", fade.transform.parent, Vector2.zero, Vector2.zero,
                new Color(.17f, .10f, .11f));
            SetIntroBounds(titleScreen, Vector2.zero, Vector2.one);
            titleScreen.SetAsLastSibling();
            var titleBackdrop = RoomTexture("TitleLibrary");
            var backdrop = Raw("Warm library", titleScreen, titleBackdrop ?? backgrounds[0]);
            if (titleBackdrop == null) backdrop.uvRect = new Rect(.17f, 0f, .57f, 1f);

            var shade = Panel("Title shade", titleScreen, Vector2.zero, Vector2.zero, new Color(.20f, .11f, .12f, .12f));
            SetIntroBounds(shade, Vector2.zero, Vector2.one);
            titleMenu = Panel("Title menu", titleScreen, new Vector2(-465f, 0f), new Vector2(750f, 854f),
                new Color(.13f, .085f, .11f, .88f));
            Color brass = new Color(.81f, .63f, .39f);
            Panel("Top rule", titleMenu, new Vector2(0f, 394f), new Vector2(648f, 2f), brass);
            Panel("Bottom rule", titleMenu, new Vector2(0f, -394f), new Vector2(648f, 2f), brass);
            var lettering = GuardSprite("TitleLettering", new Rect(20f, 104f, 1734f, 644f));
            Picture("열 겹의 수식", titleMenu, lettering, new Vector2(0f, 175f), new Vector2(540f, 373f), false);
            Panel("Title divider", titleMenu, new Vector2(0f, -27f), new Vector2(198f, 2f), brass);
            titleStart = MenuButton(titleMenu, "새 게임", -113f, StartNewGame);
            MenuButton(titleMenu, "설정", -207f, ShowTitleSettings);
            MenuButton(titleMenu, "게임 종료", -301f, QuitFromTitle);
            EventSystem.current?.SetSelectedGameObject(titleStart.gameObject);
        }

        Button MenuButton(Transform parent, string caption, float y, UnityEngine.Events.UnityAction action)
        {
            var surface = Panel(caption, parent, new Vector2(0f, y), new Vector2(430f, 72f),
                new Color(.31f, .19f, .21f));
            var button = surface.gameObject.AddComponent<Button>();
            button.targetGraphic = surface.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = new Color(.84f, .76f, .72f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.80f, .68f, .51f);
            button.colors = colors;
            button.onClick.AddListener(action);
            var rim = new Color(.86f, .68f, .44f, .92f);
            foreach (float side in new[] { -1f, 1f })
            {
                Panel("Gold inlay", surface, new Vector2(0f, side * 32f), new Vector2(402f, 2f), rim).GetComponent<Image>().raycastTarget = false;
                Label("Corner diamond", surface, "◇", new Vector2(side * 186f, 0f), new Vector2(36f, 45f), 22, rim);
            }
            Label("Button caption", surface, caption, Vector2.zero, new Vector2(350f, 64f), 33, new Color(1f, .92f, .75f));
            return button;
        }

        void StartNewGame()
        {
            Sound("Advance");
            EventSystem.current?.SetSelectedGameObject(null);
            titleScreen.gameObject.SetActive(false);
            Destroy(titleScreen.gameObject);
            titleScreen = null;
            Music("Opening", .28f);
            if (!ShowOpeningIntro()) ShowApprenticeNamePrompt();
        }

        void ShowTitleSettings()
        {
            Sound("Advance");
            titleMenu.gameObject.SetActive(false);
            if (titleSettings == null)
            {
                titleSettings = Panel("Settings", titleScreen, new Vector2(-465f, 0f), new Vector2(750f, 640f),
                    new Color(.13f, .085f, .11f, .94f));
                Label("Heading", titleSettings, "설정", new Vector2(0f, 235f), new Vector2(460f, 75f), 55, Color.white);
                BuildVolumeSlider("배경음", 127f, titleMusicVolume, value =>
                {
                    titleMusicVolume = value;
                    PlayerPrefs.SetFloat("MusicVolume", value);
                });
                BuildVolumeSlider("효과음", 11f, titleEffectsVolume, value =>
                {
                    titleEffectsVolume = value;
                    PlayerPrefs.SetFloat("EffectsVolume", value);
                });
                var fullscreen = MenuButton(titleSettings, Screen.fullScreen ? "전체 화면 켜짐" : "전체 화면 꺼짐", -117f, () => { });
                fullscreen.onClick.AddListener(() =>
                {
                    int current = PlayerPrefs.GetInt("FullScreen", Screen.fullScreen ? 1 : 0);
                    int selected = 1 - current;
                    Screen.fullScreen = selected == 1;
                    PlayerPrefs.SetInt("FullScreen", selected);
                    fullscreen.GetComponentInChildren<Text>().text = selected == 1 ? "전체 화면 켜짐" : "전체 화면 꺼짐";
                });
                MenuButton(titleSettings, "게임 종료", -205f, QuitFromTitle);
                MenuButton(titleSettings, "돌아가기", -291f, CloseTitleSettings);
            }
            titleSettings.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(titleSettings.GetComponentInChildren<Slider>().gameObject);
        }

        void BuildVolumeSlider(string caption, float y, float initial, UnityEngine.Events.UnityAction<float> change)
        {
            RectTransform settingsRoot = titleSettings != null && titleSettings.gameObject.activeSelf ? titleSettings : gameplaySettings;
            Color ivory = new Color(1f, .93f, .78f);
            Label(caption, settingsRoot, caption, new Vector2(-159f, y + 39f), new Vector2(110f, 34f), 25, ivory);
            var sliderRect = Panel(caption + " slider", settingsRoot, new Vector2(0f, y), new Vector2(430f, 36f), Color.clear);
            sliderRect.GetComponent<Image>().raycastTarget = false;
            var track = Panel("Track", sliderRect, Vector2.zero, Vector2.zero, new Color(.43f, .33f, .33f));
            SetIntroBounds(track, new Vector2(0f, .34f), new Vector2(1f, .66f));
            var fill = Panel("Volume fill", track, Vector2.zero, Vector2.zero, new Color(.84f, .67f, .41f));
            SetIntroBounds(fill, Vector2.zero, Vector2.one);
            var handle = Panel("Volume handle", sliderRect, Vector2.zero, new Vector2(24f, 36f), ivory);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.SetValueWithoutNotify(initial);
            var percent = Label("Percentage", settingsRoot, "", new Vector2(168f, y + 39f), new Vector2(102f, 34f), 22, ivory);
            percent.text = Mathf.RoundToInt(initial * 100f) + "%";
            slider.onValueChanged.AddListener(value =>
            {
                percent.text = Mathf.RoundToInt(value * 100f) + "%";
                change(value);
            });
        }

        void CloseTitleSettings()
        {
            PlayerPrefs.Save();
            titleSettings.gameObject.SetActive(false);
            titleMenu.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(titleStart.gameObject);
            Sound("Advance");
        }

        void QuitFromTitle()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ShowGameplaySettings()
        {
            if (gameplaySettings == null)
            {
                gameplaySettings = Panel("Gameplay settings", fade.transform.parent, Vector2.zero, Vector2.zero,
                    new Color(.13f, .085f, .11f, .97f));
                SetIntroBounds(gameplaySettings, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
                gameplaySettings.sizeDelta = new Vector2(750f, 640f);
                Label("Heading", gameplaySettings, "설정", new Vector2(0f, 235f), new Vector2(460f, 75f), 55, Color.white);
                BuildVolumeSlider("배경음", 127f, Mathf.Clamp01(PlayerPrefs.GetFloat("MusicVolume", 1f)), value =>
                {
                    titleMusicVolume = value;
                    PlayerPrefs.SetFloat("MusicVolume", value);
                });
                BuildVolumeSlider("효과음", 11f, Mathf.Clamp01(PlayerPrefs.GetFloat("EffectsVolume", 1f)), value =>
                {
                    titleEffectsVolume = value;
                    PlayerPrefs.SetFloat("EffectsVolume", value);
                });
                var fullscreen = MenuButton(gameplaySettings, Screen.fullScreen ? "전체 화면 켜짐" : "전체 화면 꺼짐", -117f, () => { });
                fullscreen.onClick.AddListener(() =>
                {
                    Screen.fullScreen = !Screen.fullScreen;
                    PlayerPrefs.SetInt("FullScreen", Screen.fullScreen ? 1 : 0);
                    fullscreen.GetComponentInChildren<Text>().text = Screen.fullScreen ? "전체 화면 켜짐" : "전체 화면 꺼짐";
                });
                MenuButton(gameplaySettings, "게임 종료", -205f, QuitFromTitle);
                MenuButton(gameplaySettings, "돌아가기", -291f, CloseGameplaySettings);
            }
            gameplaySettings.gameObject.SetActive(true);
            gameplaySettings.SetAsLastSibling();
            Time.timeScale = 0f;
        }

        void CloseGameplaySettings()
        {
            PlayerPrefs.Save();
            gameplaySettings.gameObject.SetActive(false);
            Time.timeScale = 1f;
            Sound("Advance");
        }
    }
}
