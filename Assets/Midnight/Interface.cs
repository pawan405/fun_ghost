using UnityEngine;
using System.Linq;
public partial class MidnightGame
{
    readonly Color gold = new Color(.94f, .77f, .48f), ink = new Color(.025f, .036f, .055f, .92f);
    void Panel(float x, float y, float w, float h, Color color)
    {
        GUI.color = color; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white;
    }
    void Label(string text, float x, float y, float width, int size, bool center = false, bool fancy = false)
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = size, font = fancy ? font : null, alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, wordWrap = true };
        style.normal.textColor = fancy ? gold : Color.white;
        GUI.Label(new Rect(x, y, width, size * 2 + 10), text, style);
    }
    float row;
    bool Button(string text)
    {
        var rect = new Rect(461, row, 358, 41); row += 47;
        bool hot = rect.Contains(Event.current.mousePosition);
        Panel(rect.x, rect.y, 358, 41, hot ? new Color(.43f, .29f, .18f) : new Color(.13f, .15f, .18f));
        Label(text, 461, rect.y - 3, 358, 18, true);
        if (!GUI.Button(rect, "", GUIStyle.none)) return false;
        Play(5); return true;
    }
    float Slider(string title, float v)
    {
        Label(title, 461, row, 145, 16);
        float result = GUI.HorizontalSlider(new Rect(615, row + 15, 204, 21), v, 0, 1); row += 42; return result;
    }
    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / 1280f, Screen.height / 720f, 1));
        if (Playing)
        {
            Panel(29, 25, 480, 105, ink); Panel(29, 25, 3, 105, gold);
            Label(practice ? "STEALTH PRACTICE" : (chapter + 1).ToString("00") + "    /    " + titles[chapter], 49, 29, 445, 20, false, true);
            Label(goal, 49 + Mathf.Max(0, notice - 3.6f) * 30, 69, 445, 18);
            Panel(29, 617, 365, 77, ink);
            Label("Breath       Light " + (int)save.battery + "%       Seals " + save.bag.Count(i => i.EndsWith(".Seal")) + "/" + (practice ? 1 : titles.Length), 45, 619, 344, 16);
            Panel(46, 668, 328, 4, Color.gray); Panel(46, 668, 3.28f * stamina, 4, gold);
            if (tension > .01f)
            {
                Panel(540, 49, 200, 5, ink); Panel(540, 49, 200 * tension, 5, tension < .5f ? Color.Lerp(Color.white, Color.yellow, tension * 2) : Color.Lerp(Color.yellow, Color.red, tension * 2 - 1));
                Label(tension > .9f ? "HUNTED" : "WATCHED", 520, 57, 240, 15, true);
            }
            if (focus != null) { Panel(450, 575, 380, 52, ink); Label("E    /    " + (Hidden ? "Leave wardrobe" : focus.item.description), 450, 576, 380, 20, true); }
            if (notice > 0) { Panel(260, 485, 760, 62, ink); Label(toast, 264, 486, 752, 21, true, true); }
            if (EscapeRun) Label(Mathf.CeilToInt(save.remaining) + " s", 1030, 30, 180, 40, true, true);
            if (!Got("Torch") && chapter == 0) Label("WASD   Move     Shift   Run     Ctrl   Creep     E   Use     H   Hint", 535, 641, 715, 18, true);
            else if (TighterPatrols) Label("Ctrl   Creep      F   Light      J   Journal      H   Hint", 695, 641, 555, 16, true);
            else Label("Tab   Inventory      J   Journal      H   Hint      Esc   Pause", 695, 641, 555, 16, true);
            if (Input.GetKey(KeyCode.H)) Hint();
            if (elapsed < 3)
            {
                float fade = Mathf.Clamp01(3 - elapsed);
                Panel(0, 0, 1280, 720, new Color(.01f, .02f, .04f, .87f * fade));
                if (elapsed < 2) { Label(titles[chapter], 0, 278, 1280, 50, true, true); Label(chapter == 0 ? "I woke to the sound of a clock. I could not remember my name." : Clue(), 260, 408, 760, 20, true); }
            }
            return;
        }
        Panel(0, 0, 1280, 720, new Color(.01f, .02f, .04f, page == "Title" ? .48f : .81f));
        Panel(398, 55, 484, 615, ink); Panel(398, 55, 484, 2, gold);
        Label("M   C   M      •      X   I   I", 402, 83, 476, 15, true);
        Label(page == "Title" ? "The Last Midnight" : page == "Ending" ? ending : page, 399, 111, 482, page == "Ending" ? 34 : 43, true, true);
        row = 235;
        switch (page)
        {
            case "Title":
                if (Button("New Game")) { var r = new Record(); save = r; Commit(); Load(r); }
                if (Button("Continue")) { var r = ReadCheckpoint(); if (r != null) Load(r); else Message("No valid checkpoint"); }
                if (Button("Level Select")) ReturnToMenu();
                if (Button("Settings")) { back = page; page = "Settings"; }
                if (Button("Credits")) page = "Credits";
                if (Button("Quit")) Application.Quit();
                if (notice > 0) Label(toast, 410, 560, 460, 15, true);
                break;
            case "Pause":
                if (Button("Resume")) page = "Play";
                if (Button("Restart checkpoint")) Load(CurrentCheckpoint());
                if (Button("Settings")) { back = page; page = "Settings"; }
                if (Button("Main Menu"))
                {
                    Commit();
                    ReturnToMenu();
                }
                break;
            case "Settings":
                AudioListener.volume = Slider("Master", AudioListener.volume); music = Slider("Ambience", music); effects = Slider("Effects", effects); brightness = Slider("Light", brightness / 2) * 2;
                if (Button(Screen.fullScreen ? "Windowed mode" : "Fullscreen")) Screen.fullScreen = !Screen.fullScreen;
                if (Button("Resolution   " + Screen.width + " × " + Screen.height)) { bool large = Screen.width < 1900; Screen.SetResolution(large ? 1920 : 1280, large ? 1080 : 720, Screen.fullScreen); }
                if (Button("Quality   " + QualitySettings.names[QualitySettings.GetQualityLevel()])) QualitySettings.SetQualityLevel((QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length);
                if (Button("Back")) { PlayerPrefs.SetFloat("volume", AudioListener.volume); PlayerPrefs.SetFloat("music", music); PlayerPrefs.SetFloat("effects", effects); PlayerPrefs.SetFloat("light", brightness); PlayerPrefs.Save(); page = back; }
                break;
            case "Journal":
                Label(Clue(), 432, 201, 416, 17, true);
                row = 291;
                for (int i = Mathf.Max(0, chapter - 4); i <= chapter; i++) if (save.bag.Contains(i + ".Memory")) { Label(History[i], 432, row, 416, 15); row += 51; }
                row = 590; if (Button("Close")) page = "Play"; break;
            case "Inventory":
                foreach (var id in save.bag)
                {
                    string item = id.Substring(2);
                    if (item == "Seal") item = seals[id[0] - '0'];
                    if (item == "Solved" || item == "Memory" || item == "Cell") continue;
                    var slot = new Rect(440 + (int)((row - 235) / 240) * 200, 235 + (row - 235) % 240, 188, 36);
                    Panel(slot.x,slot.y,4,34,gold);
                    Label(item,slot.x+12,slot.y-4,176,16);
                    if (GUI.Button(slot,"",GUIStyle.none))
                        inspection = id.EndsWith(".Seal") ? item + "    /    Seal " + (id[0]-'0'+1) + " of five. Return it to its jar at midnight."
                            : item.StartsWith("Fuse") ? "Porcelain and copper. Fitted to the circuit."
                            : item == "Torch" ? "A borrowed light. F toggles the beam. Bright light attracts ghosts."
                            : item == "Key" ? "The teeth fit the lock in the clock."
                            : item == "Letter" ? "I woke here too. Look for the brass key in the east."
                            : "The voices have gone quiet.";
                    row += 40;
                }
                Label(inspection,432,497,416,16,true);
                row = 590; if (Button("Close")) page = "Play"; break;
            case "Ending":
                Label(ending == "Forever trapped" ? "The clock strikes twelve. Your portrait joins the others." : Got("Release") ? "Five voices fade into the dawn." : "Behind you, a child still counts the hours.", 434, 245, 412, 19, true);
                row = 420; if (Button("Credits")) page = "Credits"; break;
            case "Credits":
                Label("Unity Technologies   /   Haunted House", 418, 240, 444, 17, true);
                Label("GhostCharacter Free   •   Little Ghost 2", 418, 303, 444, 17, true);
                Label("Little Ghost LP   •   Skeleton Ghost", 418, 349, 444, 17, true);
                Label("Snowman Creature Lite", 418, 395, 444, 17, true);
                row = 512; if (Button("Main Menu")) ReturnToMenu(); break;
        }
    }
    UnityEngine.AI.NavMeshPath hintPath;
    string hint, inspection = "Select an item to inspect it.";
    float nextHint;
    void Hint()
    {
        if (Time.time >= nextHint)
        {
            nextHint = Time.time + .3f;
            var r = sites.FirstOrDefault(s => s.item.id == Target() && s.root.gameObject.activeSelf);
            if (r == null) return;
            var d = r.root.position - P;
            hintPath ??= new UnityEngine.AI.NavMeshPath();
            if (UnityEngine.AI.NavMesh.CalculatePath(P, r.root.position, -1, hintPath) && hintPath.corners.Length > 1) d = hintPath.corners[1] - P;
            hint = r.item.description + "     " + Mathf.RoundToInt(Mathf.Abs(d.x)) + (d.x > 0 ? " E  " : " W  ") + Mathf.RoundToInt(Mathf.Abs(d.z)) + (d.z > 0 ? " N" : " S");
        }
        Panel(410, 132, 460, 48, ink); Label(hint ?? "", 410, 132, 460, 19, true, true);
    }
}
