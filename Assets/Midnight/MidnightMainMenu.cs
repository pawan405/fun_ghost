using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MidnightMainMenu : MonoBehaviour
{
    [SerializeField] Text title;
    [SerializeField] Text subtitle;
    [SerializeField] Text status;
    [SerializeField] Button[] buttons;
    [SerializeField] GameObject settingsPanel;
    [SerializeField] Slider[] sliders;

    static readonly string[] SettingKeys = { "volume", "music", "effects", "light" };
    static readonly float[] Defaults = { .8f, .55f, .8f, 1f };

    Text[] labels;
    string[] homeLabels;
    Action[] actions;
    string homeTitle;
    string homeSubtitle;
    Record checkpoint;
    bool home;
    bool loading;
    int chapterPage;

    void Start()
    {
        if (!title)
        {
            if (Application.CanStreamedLevelBeLoaded(MidnightGame.MainMenuScene))
                SceneManager.LoadSceneAsync(MidnightGame.MainMenuScene);
            return;
        }

        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        homeTitle = title.text;
        homeSubtitle = subtitle.text;
        labels = new Text[buttons.Length];
        homeLabels = new string[buttons.Length];
        actions = new Action[buttons.Length];
        for (int index = 0; index < buttons.Length; index++)
        {
            int slot = index;
            labels[slot] = buttons[slot].GetComponentInChildren<Text>();
            homeLabels[slot] = labels[slot].text;
            buttons[slot].onClick.AddListener(() => actions[slot]?.Invoke());
        }

        for (int index = 0; index < sliders.Length; index++)
        {
            string key = SettingKeys[index];
            sliders[index].SetValueWithoutNotify(PlayerPrefs.GetFloat(key, Defaults[index]));
            sliders[index].onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetFloat(key, value);
                if (key == "volume") AudioListener.volume = value;
            });
        }
        AudioListener.volume = sliders[0].value;
        ShowHome();
        if (MidnightGame.AutomatedEditorCheck && !MidnightGame.FinishIfReturnedFromPractice()) buttons[0].onClick.Invoke();
    }

    void Update()
    {
        if (title && !home && !loading && Input.GetKeyDown(KeyCode.Escape)) ShowHome();
    }

    void ShowHome()
    {
        if (settingsPanel.activeSelf) PlayerPrefs.Save();
        checkpoint = MidnightGame.ReadCheckpoint();
        Page(homeTitle, homeSubtitle);
        home = true;
        Option(0, homeLabels[0], NewGame);
        Option(1, homeLabels[1], () => Enter(checkpoint, false), checkpoint != null);
        Option(2, homeLabels[2], () => { chapterPage = 0; ShowChapters(); });
        Option(3, homeLabels[3], ShowSettings);
        Option(4, homeLabels[4], ShowCredits);
        Option(5, homeLabels[5], ShowQuit);
        if (status) status.text = checkpoint == null ? "NO SAVED CHECKPOINT" : "CHECKPOINT  /  CHAPTER " + (checkpoint.level + 1);
        Focus(buttons[0]);
    }

    void NewGame()
    {
        if (checkpoint == null) { Enter(new Record()); return; }
        Page("New Game?", "Starting over replaces your current checkpoint.");
        Option(0, "Keep my checkpoint", ShowHome);
        Option(1, "Start over", () => Enter(new Record()));
        Focus(buttons[0]);
    }

    void ShowChapters()
    {
        const int pageSize = 4;
        int pages = (MidnightGame.titles.Length + pageSize - 1) / pageSize;
        Page("Chapters", "Page " + (chapterPage + 1) + " / " + pages + "    •    Choosing a chapter restarts it.");
        for (int slot = 0; slot < pageSize && chapterPage * pageSize + slot < MidnightGame.titles.Length; slot++)
        {
            int level = chapterPage * pageSize + slot;
            bool unlocked = level <= (checkpoint?.unlocked ?? 0);
            Option(slot, (level + 1).ToString("00") + "   " + MidnightGame.titles[level] + (unlocked ? "" : "   /   Locked"),
                () => Enter(MidnightGame.PrepareChapter(checkpoint, level)), unlocked);
        }
        if (chapterPage == pages - 1) Option(2, "Stealth practice", StartPractice);
        Option(4, "Browse next page", () => { chapterPage = (chapterPage + 1) % pages; ShowChapters(); });
        Option(5, "Back", ShowHome);
        Focus(buttons[0].interactable ? buttons[0] : buttons[4]);
    }

    void StartPractice()
    {
        if (!Application.CanStreamedLevelBeLoaded(MidnightGame.PracticeScene)) return;
        loading = true;
        Page("Stealth practice", "Loading practice...");
        SceneManager.LoadSceneAsync(MidnightGame.PracticeScene);
    }

    void ShowSettings()
    {
        Page("Settings", "Audio and lantern settings carry over into the game.");
        settingsPanel.SetActive(true);
        void Display()
        {
            labels[4].text = "Display   /   " + (Screen.fullScreen ? "Fullscreen" : "Windowed");
        }
        Option(4, "", () =>
        {
            Screen.fullScreen = !Screen.fullScreen;
            labels[4].text = "Display   /   " + (Screen.fullScreen ? "Fullscreen" : "Windowed");
        });
        Display();
        Option(5, "Back", ShowHome);
        Focus(sliders[0]);
    }

    void ShowCredits()
    {
        Page("Credits", "Haunted House / Unity Technologies\nGhostCharacter Free, Little Ghost 2, Little Ghost LP\nSkeleton Ghost, Snowman Creature Lite");
        Option(0, "Back", ShowHome);
        Focus(buttons[0]);
    }

    void ShowQuit()
    {
        Page("Leave the estate?", "Do you want to quit The Last Midnight?");
        Option(0, "Stay", ShowHome);
        Option(1, "Quit game", Quit);
        Focus(buttons[0]);
    }

    void Enter(Record record, bool persist = true)
    {
        if (!MidnightGame.StartFromMenu(record, persist))
        {
            if (status) status.text = "CHAPTER UNAVAILABLE  /  CHECK THE BUILD SCENE LIST";
            else Debug.LogError("Chapter unavailable. Check the Unity build scene list.", this);
            return;
        }
        loading = true;
        Page("Entering the estate", "Loading chapter...");
    }

    void Page(string heading, string description)
    {
        home = false;
        title.text = heading;
        title.fontSize = heading == homeTitle ? 88 : 51;
        subtitle.text = description;
        if (status) status.text = "";
        settingsPanel.SetActive(false);
        for (int index = 0; index < buttons.Length; index++)
        {
            buttons[index].gameObject.SetActive(false);
            actions[index] = null;
        }
    }

    void Option(int index, string label, Action action, bool enabled = true)
    {
        labels[index].text = label;
        actions[index] = action;
        buttons[index].interactable = enabled;
        buttons[index].gameObject.SetActive(true);
    }

    static void Focus(Selectable control)
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(control.gameObject);
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
