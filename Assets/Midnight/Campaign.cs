using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;
using static UnityEngine.Mathf;

[Serializable]
public class Record
{
    public int version = 1, level, unlocked;
    public float seconds, battery = 100, remaining = 120;
    public List<string> bag = new List<string>();
    public Vector3 checkpoint;
    public int sequenceLevel = -1, sequenceStep;
    public bool Valid() => version == 1 && level >= 0 && level <= unlocked && unlocked < MidnightGame.titles.Length && bag != null && bag.All(key => ItemChapter(key) >= 0) && bag.Distinct().Count() == bag.Count && Enumerable.Range(0, level).All(index => bag.Contains(index + ".Seal")) && remaining >= 0 && remaining <= 120 && battery >= 0 && battery <= 100;

    internal static int ItemChapter(string key)
    {
        int separator = key?.IndexOf('.') ?? -1;
        return separator > 0 && separator < key.Length - 1 &&
            int.TryParse(key.Substring(0, separator), out int index) &&
            index >= 0 && index < MidnightGame.titles.Length && key.StartsWith(index + ".", StringComparison.Ordinal)
            ? index : -1;
    }
}
public partial class MidnightGame
{
    static bool testing => AutomatedEditorCheck || Environment.GetCommandLineArgs().Contains("-midnightCheck");
    static string file => Path.Combine(Application.persistentDataPath, testing ? "midnight-test.json" : "midnight.json");
    static Record transfer;
    static bool saveOnArrival;
    Record save;
    static string editorCheckpoint;
    public static Record Read(string path)
    {
        try { var json = File.ReadAllText(path); if (!json.Contains("\"version\"") || !json.Contains("\"bag\"")) return null; var r = JsonUtility.FromJson<Record>(json); return r != null && r.Valid() ? r : null; } catch { return null; }
    }
    void Commit()
    {
        if (practice) return;
        if (IsolatedEditorSave)
        {
            editorCheckpoint = JsonUtility.ToJson(save);
            return;
        }
        try
        {
            File.WriteAllText(file + ".tmp", JsonUtility.ToJson(save, true));
            if (File.Exists(file)) File.Replace(file + ".tmp", file, file + ".bak"); else File.Move(file + ".tmp", file);
        }
        catch (Exception e) { Debug.LogWarning(e); Message("Checkpoint in memory only"); }
    }
    internal static readonly string[] titles = {
        "The Awakening", "The Silent Library", "The Broken Power", "The Forgotten Portraits", "The Last Midnight",
        "The Ashen Nursery", "The Black Archive", "The Flooded Circuit", "The Hall of Echoes", "The Final Toll"
    };
    internal const string MainMenuScene = "Assets/Scenes/MainMenu.unity";
    internal const string PracticeScene = "Assets/Scenes/SampleScene.unity";
    bool Finale => chapter == titles.Length - 1;

    internal static Record ReadCheckpoint() => IsolatedEditorSave
        ? (editorCheckpoint == null ? null : JsonUtility.FromJson<Record>(editorCheckpoint))
        : Read(file) ?? Read(file + ".bak");

    Record CurrentCheckpoint() => (practice ? null : ReadCheckpoint()) ?? save;

    internal static Record PrepareChapter(Record record, int level)
    {
        record ??= new Record();
        record.level = level;
        record.checkpoint = Vector3.zero;
        record.remaining = 120;
        record.sequenceLevel = -1;
        record.sequenceStep = 0;
        record.bag.RemoveAll(key => Record.ItemChapter(key) >= level);
        for (int prior = 0; prior < level; prior++)
            if (!record.bag.Contains(prior + ".Seal")) record.bag.Add(prior + ".Seal");
        if (level > 0 && !record.bag.Contains("0.Torch")) record.bag.Add("0.Torch");
        record.battery = 100;
        return record;
    }

    internal static string ChapterScene(int level) =>
        level == 0 ? "Assets/Scenes/Awakening.unity" : "Assets/Scenes/Chapter" + (level + 1) + ".unity";

    internal static bool StartFromMenu(Record record, bool persist)
    {
        var scene = ChapterScene(record.level);
        if (!Application.CanStreamedLevelBeLoaded(scene)) return false;
        transfer = record;
        saveOnArrival = persist;
        Time.timeScale = 1;
        SceneManager.LoadSceneAsync(scene);
        return true;
    }
    readonly string[] seals = { "Ash", "Tide", "Thorn", "Bone", "Star", "Cinder", "Ink", "Copper", "Echo", "Dawn" };
    readonly List<Relic> sites = new();
    readonly List<Watcher> foes = new();
    string page = "Title", toast = "", goal = "", back = "Title", ending = "";
    float notice, grace, stamina = 100, tension, elapsed;
    bool Has(string key) => save.bag.Contains(key);
    string Key(string id) => chapter + "." + id;
    bool Got(string id) => Has(Key(id));
    void Message(string text) { toast = text; notice = 4; goal = ""; }
    void Take(string id, string text)
    {
        if (!Got(id)) save.bag.Add(Key(id));
        Message(text); Play(5); Commit();
    }
    void Load(Record r)
    {
        transfer = r; page = "Loading"; Time.timeScale = 1;
        SceneManager.LoadSceneAsync(practice ? PracticeScene : ChapterScene(r.level));
    }
    void Awake()
    {
        Time.timeScale = 1;
        save = transfer ?? PrepareChapter(new Record { unlocked = chapter }, chapter);
        page = transfer != null || practice || chapter > 0 ? "Play" : "Title"; transfer = null;
        persistOnStart = saveOnArrival;
        saveOnArrival = false;
        save.remaining = save.remaining < 15 ? EscapeLimit : Min(save.remaining, EscapeLimit);
        spawn = player.transform.position;
        body = player.GetComponent<Rigidbody>();
        body.interpolation = RigidbodyInterpolation.Interpolate;
        anim = player.GetComponent<Animator>(); anim.applyRootMotion = false;
        feet = player.GetComponent<AudioSource>();
        feet.clip = sounds[6]; feet.loop = true;
        player.enabled = false;
        player.MoveAction.Enable();
        if (save.checkpoint != Vector3.zero && points.Any(p => Vector3.Distance(p, save.checkpoint) < .2f)) body.position = save.checkpoint;
        grace = save.checkpoint == Vector3.zero ? 2.8f : 4f;
        if (chapter > 0 && save.sequenceLevel == chapter && !Got("Solved"))
            step = Clamp(save.sequenceStep, 0, Order.Length - 1);
        lamp = new GameObject("Lantern").AddComponent<Light>();
        lamp.transform.SetParent(player.transform, false); lamp.transform.localPosition = new Vector3(0, 1, .45f);
        lamp.type = LightType.Spot; lamp.range = 10; lamp.spotAngle = 66; lamp.intensity = 9; lamp.color = new Color(1, .83f, .57f);
        lamp.enabled = false;
        SetupSound();
        if (chapter < 5) RenderSettings.fog = false;
    }
    Vector3 spawn;
    bool persistOnStart;
    Rigidbody body;
    Animator anim;
    AudioSource feet;
    Light lamp;
    public Vector3 P => player.transform.position;
    public bool Hidden => closet != null;
    Relic focus, closet;
    public float Noise { get; private set; }
    public bool Safe => grace > 0 || (!EscapeRun && Vector3.Distance(P, spawn) < 1.8f);
    public bool Lit => lamp.enabled;
    public bool Playing => page == "Play";
    public GameObject Display(int index, Transform parent, float size)
    {
        var obj = Instantiate(models[index], parent, false);
        obj.transform.localPosition = Vector3.zero;
        foreach (var c in obj.GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var c in obj.GetComponentsInChildren<Rigidbody>()) c.isKinematic = true;
        foreach (var c in obj.GetComponentsInChildren<MonoBehaviour>()) if (c) c.enabled = false;
        foreach (var c in obj.GetComponentsInChildren<CharacterController>()) c.enabled = false;
        foreach (var c in obj.GetComponentsInChildren<AudioSource>()) c.enabled = false;
        foreach (var c in obj.GetComponentsInChildren<Light>()) c.enabled = false;
        foreach (var a in obj.GetComponentsInChildren<Animator>()) a.applyRootMotion = false;
        var rs = obj.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length > 0)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs)
            {
                b.Encapsulate(r.bounds);
                foreach (var m in r.materials) if (m && (!m.shader.isSupported || m.shader.name.StartsWith("Standard") || m.shader.name.Contains("InternalError")))
                    {
                        Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                        m.shader = shader; m.mainTexture = tex; m.color = new Color(.62f, .84f, .94f);
                    }
            }
            float k = size / Max(.01f, b.size.y, b.size.x * .55f);
            obj.transform.localScale *= k;
            obj.transform.position += (parent.position - b.center + Vector3.up * b.extents.y) * k;
        }
        return obj;
    }
    Vector3[] reachablePoints;

    Vector3 Place(Vector3 near)
    {
        var available = reachablePoints.Where(point => Vector3.Distance(point, spawn) > 1.65f &&
            (!authoredSeal || Vector3.Distance(point, authoredSeal.position) > 1.5f) &&
            (!authoredExit || Vector3.Distance(point, authoredExit.position) > 1.5f) &&
            (authoredHideSpots == null || authoredHideSpots.All(spot => !spot || Vector3.Distance(point, spot.position) > 1.5f)))
            .OrderBy(point => (near - point).sqrMagnitude).ToArray();
        foreach (float spacing in new[] { 2.15f, 1.65f, 1.25f })
            foreach (var point in available)
                if (sites.All(site => Vector3.Distance(site.root.position, point) > spacing)) return point;
        return available.OrderByDescending(point => sites.Min(site => Vector3.Distance(site.root.position, point))).First();
    }
    Relic Add(string id, string label, int model, Vector3 target, Action use, bool repeat = false, Transform marker = null)
    {
        var item = ScriptableObject.CreateInstance<ItemData>(); item.id = id; item.description = label; item.model = model;
        var node = new GameObject(label).transform; node.position = marker ? marker.position : Place(target);
        var site = new Relic { root = node, item = item, action = use, reusable = repeat };
        sites.Add(site);
        Display(model, node, model == 6 ? 1.9f : model == 14 ? 1.2f : .66f);
        var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mark.GetComponent<Collider>().enabled = false; mark.transform.SetParent(node, false);
        mark.transform.localPosition = Vector3.up * (model == 6 ? 2 : .95f); mark.transform.localScale = new Vector3(.105f, .19f, .105f);
        mark.transform.rotation = Quaternion.Euler(45, 0, 45);
        var mat = new Material(shader); mat.color = model == 6 ? Color.cyan : new Color(1, .69f, .2f);
        mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", mat.color * 2);
        mark.GetComponent<Renderer>().sharedMaterial = mat;
        node.gameObject.SetActive(repeat || !Got(id));
        return site;
    }
    Vector3 At(float x, float z) => new Vector3(x, 0, z);
    void BuildChapter()
    {
        var path = new NavMeshPath();
        reachablePoints = points.Where(point => NavMesh.CalculatePath(spawn, point, NavMesh.AllAreas, path) &&
            path.status == NavMeshPathStatus.PathComplete).ToArray();
        if (reachablePoints.Length < 15)
        {
            Debug.LogError("Chapter needs more reachable encounter points: " + reachablePoints.Length, this);
            reachablePoints = points;
        }
        if (chapter == 0)
        {
            Add("Torch", "Take flashlight", 16, spawn + Vector3.forward * 2, () => Take("Torch", "F   •   Toggle your light"));
            Add("Letter", "Read the letter", 10, At(-8, 1), () =>
            {
                if (!Got("Torch")) { Message("Find a light to read this."); return; }
                Take("Letter", "I woke here too. Look for the brass key in the east.");
            });
            Add("Key", "Take brass key", 7, At(13, -7), () => { if (Got("Letter")) Take("Key", "The clock has a keyhole."); else Message("Read the letter first."); });
        }
        else Later();
        Add("Seal", "Claim " + seals[chapter], 8, chapter >= 5 ? ExtraTrial.Seal : At(8, 8), () =>
        {
            if (!(chapter == 0 ? Got("Key") : chapter == 4 || Got("Solved"))) { Message("The clock is sealed."); return; }
            Take("Seal", "Recovered " + seals[chapter] + "   •   Journal updated"); Play(3);
        }, marker: authoredSeal);
        Add("Memory", "Read a lost page", 11, At(-11, 9), () => Take("Memory", History[chapter]));
        Add("Cell", "Take battery", 17, At(2, -6), () => { save.battery = 100; Take("Cell", "Light recharged"); });
        if (authoredHideSpots != null && authoredHideSpots.Length > 0)
        {
            foreach (var spot in authoredHideSpots) AddWardrobe(spot.position, spot);
        }
        else
        {
            AddWardrobe(At(0, 0));
            AddWardrobe(At(7, 2));
        }
        var exit = Add("Exit", Finale ? "Open the final exit" : practice ? "Open practice exit" : chapter == 5 ? "Open the front door" : "Open exit door",
            14, chapter >= 5 ? ExtraTrial.Exit : chapter == 4 ? spawn : At(-6, 7), UseExit, true, authoredExit);
        CreateExitArch(exit.root);
        PopulateGhosts();
    }

    void AddWardrobe(Vector3 position, Transform marker = null)
    {
        Add("Hide", "Hide in wardrobe", 6, position, () => { closet = focus; lamp.enabled = false; Play(4); }, true, marker);
    }

    void UseExit()
    {
        if (!Got("Seal") || chapter > 0 && !Got("Solved"))
        {
            Message("Exit locked. Finish the puzzle and recover the seal.");
            return;
        }
        if (practice)
        {
            ReturnToMenu();
            return;
        }
        if (Finale)
        {
            End(save.bag.Contains("4.Release") ? "The souls walk free" : "Only you escaped");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(ChapterScene(chapter + 1)))
        {
            Message("Next chapter is missing from the build.");
            return;
        }
        save.level = chapter + 1;
        save.unlocked = Max(save.unlocked, save.level);
        save.checkpoint = Vector3.zero;
        save.remaining = 120;
        save.sequenceLevel = -1;
        save.sequenceStep = 0;
        Commit();
        Play(3);
        Load(save);
    }

    void ReturnToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MainMenuScene)) return;
        page = "Loading";
        Time.timeScale = 1;
        SceneManager.LoadSceneAsync(MainMenuScene);
    }

    void CreateExitArch(Transform door)
    {
        var trim = new Material(shader) { color = new Color(.22f, .55f, .48f) };
        trim.EnableKeyword("_EMISSION");
        trim.SetColor("_EmissionColor", new Color(.2f, .78f, .57f));
        foreach (float side in new[] { -.62f, .62f })
            ExitBeam(door, new Vector3(side, .96f, 0), new Vector3(.09f, 1.92f, .11f), trim);
        ExitBeam(door, new Vector3(0, 1.93f, 0), new Vector3(1.33f, .12f, .11f), trim);
    }

    static void ExitBeam(Transform door, Vector3 center, Vector3 scale, Material trim)
    {
        var beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beam.name = "Exit frame";
        beam.GetComponent<Collider>().enabled = false;
        beam.GetComponent<Renderer>().sharedMaterial = trim;
        beam.transform.SetParent(door, false);
        beam.transform.localPosition = center;
        beam.transform.localScale = scale;
    }
    readonly string[] History = {
        "I sewed the key into Father's coat. At twelve, his pocket began to tick.", "The books outlived their readers. Each spine carries a year of death.",
        "The wire was cut from inside the nursery.", "There are five shadows in our photograph. We were four.", "Give back our names before you leave. Ring the little bell.",
        "Even after the fire, someone put the toys back in order.", "A name in the black ledger buys one more night.",
        "The flood reached the switches before it reached the stairs.", "Our echoes walked across the hall before we did.",
        "The tower counted down, not up. At dawn it would be quiet again."
    };
}
