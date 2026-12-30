using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public partial class MidnightGame
{
    internal static bool IsolatedEditorSave => EditorCheckMode != 0;
    internal static bool AutomatedEditorCheck => EditorCheckMode == 2;
    static bool checkingPractice;

    static int EditorCheckMode
    {
        get
        {
#if UNITY_EDITOR
            return UnityEditor.SessionState.GetInt("Midnight.CheckMode", 0);
#else
            return 0;
#endif
        }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/The Last Midnight/Play Main Menu (isolated save)")]
    static void TestMenu() => LaunchEditorCheck(1);

    [UnityEditor.MenuItem("Tools/The Last Midnight/Run campaign checks")]
    static void TestCampaign() => LaunchEditorCheck(2);

    static void LaunchEditorCheck(int mode)
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
            !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(MainMenuScene);
        editorCheckpoint = null;
        checkingPractice = false;
        UnityEditor.SessionState.SetInt("Midnight.CheckMode", mode);
        UnityEditor.EditorApplication.isPlaying = true;
    }

    [UnityEditor.InitializeOnLoadMethod]
    static void ResetEditorCheck()
    {
        UnityEditor.EditorApplication.playModeStateChanged += change =>
        {
            if (change != UnityEditor.PlayModeStateChange.EnteredEditMode) return;
            editorCheckpoint = null;
            checkingPractice = false;
            UnityEditor.SessionState.EraseInt("Midnight.CheckMode");
        };
    }
#endif

    IEnumerator Start()
    {
        BuildChapter();
        if (persistOnStart) Commit();
        if (chapter == 0 && IsolatedEditorSave && Playing && !practice)
            Debug.Log("PASS Main Menu New Game opened Awakening");
        if (!testing) yield break;
        yield return null;
        page = "Play";
        yield return new WaitForFixedUpdate();
        Check(gameObject.scene.path == (practice ? PracticeScene : ChapterScene(chapter)), "Loaded chapter scene " + gameObject.scene.name);
        Check(player.MoveAction.enabled && player.MoveAction.bindings.Count >= 5, "Movement bindings");
        if (System.Environment.GetCommandLineArgs().Contains("-midnightShots"))
        {
            elapsed = 4;
            yield return new WaitForSeconds(.4f);
            CaptureFrame("chapter" + chapter);
            if (chapter == 0)
            {
                var keyboard = InputSystem.AddDevice<Keyboard>();
                for (int frame=0;frame<22;frame++)
                {
                    InputState.Change(keyboard, new KeyboardState(UnityEngine.InputSystem.Key.W));
                    yield return new WaitForFixedUpdate();
                    if(frame%5==0)Debug.Log("MOVE "+player.MoveAction.ReadValue<Vector2>()+" body "+body.position+" origin "+spawn);
                }
                InputState.Change(keyboard, new KeyboardState());
                yield return new WaitForSeconds(.15f);
                InputSystem.RemoveDevice(keyboard);
                Debug.Log("Movement result "+P+" prompt "+focus?.item.id);
                Check(P.z > spawn.z + .2f && focus?.item.id=="Torch", "Walk to flashlight");
            }
            var ghost = foes.Last();
            var cam = Camera.main;
            var pos = cam.transform.position;
            cam.transform.position = ghost.transform.position + originalOffset;
            CaptureFrame("enemy" + chapter);
            cam.transform.position = pos;
        }
        Check(Camera.main != null && anim.runtimeAnimatorController != null, "Camera and player animator");
        foreach (var site in sites)
        {
            var path = new NavMeshPath();
            Check(NavMesh.CalculatePath(spawn, site.root.position, -1, path) && path.status == NavMeshPathStatus.PathComplete, "Path " + site.item.description + " " + site.root.position);
        }
        Check(foes.Count(enemy => !enemy.statue) == GhostCount, "Active ghost count " + GhostCount);
        var patrolGhost = foes.First(enemy => !enemy.statue && !enemy.hunter);
        Check(patrolGhost.HearsFootsteps(7, 6) == TighterPatrols && !patrolGhost.HearsFootsteps(7, .48f),
            "Late patrols hear sprinting farther, not creeping");
        foreach (var enemy in foes) Check(enemy.GetComponentsInChildren<Renderer>().Length > 0 && (enemy.statue || enemy.GetComponent<NavMeshAgent>().isOnNavMesh), "Enemy " + enemy.name);
        void Use(string id)
        {
            var site = sites.First(r => r.item.id == id);
            site.Use();
            if (!site.reusable && Got(id)) site.root.gameObject.SetActive(false);
        }
        Use("Exit"); Check(Playing, "Locked exit");
        Use("Memory");
        if (chapter == 0)
        {
            Use("Seal"); Check(!Got("Seal"), "Key gate");
            Use("Torch"); Use("Letter"); Use("Key");
        }
        else
        {
            if (chapter == 2) { Use("Fuse0"); Use("Fuse1"); Use("Fuse2"); }
            if (chapter == 4) Use("Seal");
            if (chapter >= 5)
            {
                Use("Dial" + Order[0]);
                Check(step == 0, "Relay prerequisite");
                for (int relay = 0; relay < ExtraTrial.Relays; relay++) Use("Relay" + relay);
            }
            Use("Dial" + Order[1]); Check(step == 0, "Puzzle reset");
            foreach (var digit in Order) Use("Dial" + digit);
            Check(Got("Solved"), "Puzzle solved");
        }
        if (chapter != 4) Use("Seal");
        if (chapter == 4)
        {
            Use("Release");
            Check(Got("Release"), "Secret bell");
        }
        if (practice)
        {
            Check(ReadCheckpoint()?.level == titles.Length - 1, "Practice did not overwrite the campaign save");
            Use("Exit");
            Check(page == "Loading", "Practice exit returned to the menu");
            yield break;
        }
        Check(ReadCheckpoint()?.bag.Contains(Key("Seal")) == true, "Saved seal");
        Use("Exit");
        if (!Finale)
        {
            Check(page == "Loading" && ReadCheckpoint()?.level == chapter + 1, "Exit unlocked and loaded next chapter");
        }
        else
        {
            Check(ending == "The souls walk free", "Secret ending");
            save.bag.Remove("4.Release");
            page = "Play"; Use("Exit");
            Check(ending == "Only you escaped", "Normal ending");
            page = "Play"; save.remaining = 0;
            yield return null; yield return null;
            Check(ending == "Forever trapped", "Bad ending");
            if (AutomatedEditorCheck)
            {
                checkingPractice = true;
                UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(PracticeScene);
            }
            else CompleteCampaignCheck();
        }
    }
    void CaptureFrame(string name)
    {
        var cam = Camera.main;
        var target = RenderTexture.GetTemporary(1280,720,24);
        var old = RenderTexture.active;
        cam.targetTexture = target;
        cam.Render();
        RenderTexture.active = target;
        var frame = new Texture2D(1280,720,TextureFormat.RGB24,false);
        frame.ReadPixels(new Rect(0,0,1280,720),0,0);
        frame.Apply();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath,name+".png"), frame.EncodeToPNG());
        Destroy(frame);
        cam.targetTexture = null;
        RenderTexture.active = old;
        RenderTexture.ReleaseTemporary(target);
    }
    void Check(bool result, string what)
    {
        if (!result) { Debug.LogError("FAIL " + what); FinishCheck(1); throw new System.Exception(what); }
        Debug.Log("PASS " + chapter + " " + what);
    }

    static void FinishCheck(int code)
    {
#if UNITY_EDITOR
        if (IsolatedEditorSave)
        {
            UnityEditor.EditorApplication.isPlaying = false;
            return;
        }
#endif
        Application.Quit(code);
    }

    internal static bool FinishIfReturnedFromPractice()
    {
        if (!AutomatedEditorCheck || !checkingPractice) return false;
        CompleteCampaignCheck();
        return true;
    }

    static void CompleteCampaignCheck()
    {
        Debug.Log("MIDNIGHT CHECK COMPLETE");
        FinishCheck(0);
    }
}
