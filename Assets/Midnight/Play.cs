using UnityEngine;
using System.Linq;
using static UnityEngine.Input;
public partial class MidnightGame
{
    AudioSource ambient, chase, sfx;
    HorrorEventManager horror;
    Unity.Cinemachine.CinemachineFollow framing;
    Vector3 originalOffset;
    float music = .55f, effects = .8f, brightness = 1;
    void SetupSound()
    {
        framing = FindAnyObjectByType<Unity.Cinemachine.CinemachineFollow>();
        if (framing) originalOffset = framing.FollowOffset;
        horror = gameObject.AddComponent<HorrorEventManager>();
        horror.Init(this, FindObjectsByType<Light>().Where(l => l.type == LightType.Directional && l.enabled).OrderByDescending(l => l.intensity).FirstOrDefault());
        ambient = gameObject.AddComponent<AudioSource>(); ambient.clip = sounds[0]; ambient.loop = true; ambient.Play();
        chase = gameObject.AddComponent<AudioSource>(); chase.clip = sounds[1]; chase.loop = true; chase.pitch = .58f; chase.Play();
        sfx = gameObject.AddComponent<AudioSource>();
        music = PlayerPrefs.GetFloat("music", .55f); effects = PlayerPrefs.GetFloat("effects", .8f); brightness = PlayerPrefs.GetFloat("light", 1);
        AudioListener.volume = PlayerPrefs.GetFloat("volume", .8f);
    }
    void Play(int i) => sfx.PlayOneShot(sounds[i], effects * .62f);
    void End(string text) { ending = text; page = "Ending"; elapsed = 0; Play(text.Contains("trapped") ? 2 : 3); }
    bool EscapeRun => (chapter == 4 || Finale) && Got("Solved");
    float EscapeLimit => Finale ? 95 : 120;
    void OnDestroy() { if (player) player.MoveAction.Disable(); }
    bool tired;
    void Update()
    {
        float dt = Time.deltaTime;
        elapsed += Time.unscaledDeltaTime;
        if (framing)
        {
            Vector3 desired = originalOffset;
            if (page == "Title") desired += new Vector3(.7f * Mathf.Sin(elapsed * .24f), .42f, 0);
            else if (page == "Ending") desired *= 1 + Mathf.Min(elapsed * .14f, chapter >= 5 ? .12f : .8f);
            else if (page == "Caught" && chapter < 5) desired *= .62f;
            else if (Hidden && chapter < 5) desired *= 1.19f;
            else if (Playing && elapsed < 3 && chapter < 5) desired *= Mathf.Lerp(.66f, 1, elapsed / 3);
            framing.FollowOffset = Vector3.Lerp(framing.FollowOffset, desired, Time.unscaledDeltaTime * 4);
        }
        if (page == "Caught" && elapsed > 2) Load(CurrentCheckpoint());
        if (GetKeyDown(KeyCode.Escape))
        {
            if (Playing) page = "Pause"; else if (page == "Settings") page = back; else if (page == "Pause" || page == "Journal" || page == "Inventory") page = "Play";
        }
        if (GetKeyDown(KeyCode.Tab)) page = Playing ? "Inventory" : page == "Inventory" ? "Play" : page;
        if (GetKeyDown(KeyCode.J)) page = Playing ? "Journal" : page == "Journal" ? "Play" : page;
        Time.timeScale = Playing || page == "Title" || page == "Ending" ? 1 : 0;
        ambient.volume = music * (1 - tension * .65f); chase.volume = music * tension;
        if (!Playing) { feet.Stop(); return; }
        save.seconds += dt; notice -= dt; grace -= dt;
        if (EscapeRun && (save.remaining -= dt) <= 0) { End("Forever trapped"); return; }
        if (GetKeyDown(KeyCode.F) && Has("0.Torch") && !Hidden && save.battery > 0) lamp.enabled = !lamp.enabled;
        if (lamp.enabled) { save.battery = Mathf.Max(0, save.battery - dt * (chapter >= 5 ? .72f : .52f)); if (save.battery == 0) lamp.enabled = false; }
        lamp.intensity = brightness * (9 + Mathf.Sin(Time.time * 22) * .45f);
        float max = 0, near = 100;
        foreach (var w in foes) { max = Mathf.Max(max, w.alert); near = Mathf.Min(near, Vector3.Distance(P, w.transform.position)); }
        tension = Mathf.MoveTowards(tension, max, dt * 2);
        horror.Tick(chapter == 2 && !Got("Solved"), near, effects, brightness);
        focus = closet; float best = 1.85f;
        foreach (var s in sites)
        {
            if (Hidden || !s.root.gameObject.activeSelf) continue;
            var v = s.root.position - P;
            if (v.magnitude < best && (v.magnitude < .62f || Vector3.Dot(player.transform.forward, v.normalized) > .12f) && Clear(P, s.root.position)) { focus = s; best = v.magnitude; }
        }
        if (focus != null && GetKeyDown(KeyCode.E))
        {
            if (Hidden) closet = null;
            else
            {
                var used = focus; used.Use();
                if (!used.reusable && Got(used.item.id)) { used.root.gameObject.SetActive(false); save.checkpoint = used.root.position; Commit(); focus = null; }
            }
        }
        if (visible == Hidden)
        {
            visible = !Hidden;
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = visible;
        }
        if (goal == "") goal = Objective();
    }
    bool visible = true;
    void FixedUpdate()
    {
        if (!Playing) return;
        var input = player.MoveAction.ReadValue<Vector2>();
        Vector3 v = new Vector3(input.x, 0, input.y).normalized;
        if (Hidden) v = Vector3.zero;
        if (stamina < 1) tired = true; else if (stamina > 20) tired = false;
        bool moving = v.sqrMagnitude > .1f, quiet = GetKey(KeyCode.LeftControl), run = moving && !quiet && GetKey(KeyCode.LeftShift) && !tired;
        stamina = Mathf.Clamp(stamina + Time.fixedDeltaTime * (run ? -16 : 10), 0, 100);
        float speed = quiet ? 1.1f : run ? 4.5f : 2.42f;
        Noise = moving ? (quiet ? .48f : run ? 6 : 2.65f) : 0;
        anim.SetBool("IsWalking", moving); anim.speed = moving ? speed * .61f : 1;
        feet.volume = effects * Noise * .14f; feet.pitch = speed * .42f;
        if (moving)
        {
            if (!feet.isPlaying) feet.Play();
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, Quaternion.LookRotation(v), 720 * Time.fixedDeltaTime));
            body.MovePosition(body.position + v * (speed * Time.fixedDeltaTime));
        }
        else feet.Stop();
    }
}
