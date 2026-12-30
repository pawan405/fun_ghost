using UnityEngine;
using UnityEngine.AI;
using System.Linq;
public class Watcher : MonoBehaviour
{
    public enum State { Idle, Patrol, Suspicious, Investigate, Chase, Search, ReturnToPatrol }
    public State state;
    public float detection = 0.78f, alert;
    public bool statue, hunter;
    MidnightGame game;
    NavMeshAgent agent;
    Light glow;
    Transform apparition;
    Vector3 baseline;
    Vector3 a, b, last;
    float next, deadline, rest, patrolPauseUntil;
    bool going, witness;
    public void Setup(MidnightGame g, int model, Vector3 end)
    {
        game = g; a = transform.position; b = end; statue = model == 5; hunter = model == 3;
        detection = .60f + .065f * g.chapter + (g.chapter >= 5 ? .12f : 0);
        apparition = g.Display(model, transform, hunter ? 2 : 1.48f).transform;
        baseline = apparition.localPosition;
        if (!statue)
        {
            agent = gameObject.AddComponent<NavMeshAgent>(); agent.radius = .32f; agent.height = 1.4f; agent.angularSpeed = 390; agent.acceleration = 12; agent.stoppingDistance = .32f; agent.Warp(a);
        }
        glow = new GameObject("Cold light").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = Vector3.up * .95f;
        glow.color = hunter ? Color.red : Color.cyan;
        glow.range = 2.8f;
        glow.intensity = .7f;
        var hum = gameObject.AddComponent<AudioSource>(); hum.clip = g.sounds[1]; hum.spatialBlend = 1; hum.maxDistance = 7; hum.minDistance = .6f; hum.loop = true; hum.volume = .32f; hum.Play();
        next = Time.time + Random.value * .16f;
    }
    public void Hear(Vector3 point)
    {
        if (statue || state == State.Chase) return;
        state = State.Investigate; last = point; alert = Mathf.Max(alert, .42f); deadline = Time.time + 6;
    }

    internal bool HearsFootsteps(float distance, float noise)
    {
        float radius = noise * (hunter ? 1.45f : 1);
        if (game.TighterPatrols && noise > 5) radius += 1.25f;
        return distance < radius;
    }
    void Update()
    {
        float t = Time.time;
        if (!statue) apparition.localPosition = baseline + Vector3.up * (.12f + .09f * Mathf.Sin(2.4f*t + a.x));
        glow.color = Color.Lerp(hunter ? Color.magenta : Color.cyan, Color.red, alert);
        glow.intensity = .7f + 2 * alert;
        if (!game.Playing || t < next) return;
        next = t + .14f;
        Vector3 delta = game.P - transform.position;
        float d = delta.magnitude;
        bool harder = game.TighterPatrols;
        bool clear = !game.Safe && d < (harder ? 10 : 9) && game.Clear(transform.position, game.P);
        if (!game.Hidden) witness = false;
        bool sneaking = !game.Lit && game.Noise > 0 && game.Noise < 1;
        float range = game.Lit ? (harder ? 8.65f : 8f) : sneaking && state != State.Chase ? 4f : 6f;
        bool sight = clear && ((game.Hidden && witness) || (!game.Hidden && d < range && (d < 1.45f || Vector3.Dot(transform.forward, delta.normalized) > .52f)));
        if (sight && !game.Hidden) witness = true;
        if (game.Hidden && clear && d < 2 && hunter) sight = true;
        if (t < rest) sight = false;
        if (sight)
        {
            last = game.P;
            float visibility = game.Noise > 5 ? (harder ? 1.34f : 1.22f) : sneaking ? .72f : 1f;
            alert = Mathf.Min(1, alert + .14f * detection * (hunter ? 1.4f : 1) * visibility);
            if (state != State.Chase)
            {
                state = State.Suspicious;
                if (alert >= 1)
                {
                    state = State.Chase; deadline = t + (hunter ? 7 : 12); game.Alarm(this);
                }
            }
            if (state == State.Chase && !statue && d < 1.12f) { game.Caught(); return; }
        }
        else
        {
            alert = Mathf.Max(0, alert - .052f);
            if (state == State.Suspicious) Hear(last);
            if (clear && !game.Hidden && HearsFootsteps(d, game.Noise)) Hear(game.P);
        }
        if (state == State.Chase && t > deadline) { rest = t + 3; alert = 0; state = State.ReturnToPatrol; }
        if (statue) { transform.rotation = Quaternion.Euler(0, Quaternion.LookRotation(b - a).eulerAngles.y + 65 * Mathf.Sin(t * .66f), 0); return; }
        if (!agent.isOnNavMesh) return;
        agent.speed = Mathf.Min(4.15f,
            (state == State.Chase ? 2.7f + .12f * game.chapter : state == State.Patrol ? 1.05f + .11f * game.chapter : 1.85f) *
            (hunter ? 1.16f : 1));
        agent.isStopped = state == State.Suspicious || harder && state == State.Patrol && t < patrolPauseUntil;
        if (state == State.Suspicious) return;
        if (state == State.Chase || state == State.Investigate)
        {
            if (!sight && (Vector3.Distance(last, transform.position) < .95f || t > deadline))
            {
                state = State.Search; deadline = t + 3;
                agent.ResetPath();
            }
            else if (NavMesh.SamplePosition(last, out var h, 2, -1)) agent.SetDestination(h.position);
        }
        else if (state == State.Search)
        {
            transform.Rotate(0, 19, 0);
            if (t > deadline) state = State.ReturnToPatrol;
        }
        else
        {
            var dest = going ? a : b;
            if (harder && t < patrolPauseUntil)
            {
                transform.Rotate(0, 17, 0);
                return;
            }
            if (Vector3.Distance(dest, transform.position) < .8f)
            {
                going = !going;
                if (harder)
                {
                    patrolPauseUntil = t + .75f;
                    agent.isStopped = true;
                    state = State.Patrol;
                    return;
                }
            }
            agent.SetDestination(going ? a : b); state = State.Patrol;
        }
    }
}
public partial class MidnightGame
{
    static readonly int[] GhostModels = { 0, 1, 2, 0, 3, 1 };
    static readonly (Vector2 start, Vector2 end)[][] EstatePatrols =
    {
        new[] { Route(-7,-8,-2,-7), Route(-7,1,-2,-1), Route(-8,8,0,8), Route(8,-8,2,-6), Route(8,1,2,2), Route(8,8,1,9) },
        new[] { Route(-11,1,-7,5), Route(-9,7,-3,3), Route(0,7,0,-5), Route(10,-7,3,-6), Route(12,0,4,1), Route(6,7,11,8) },
        new[] { Route(-8,-8,-8,-4), Route(-8,1,-6,4), Route(-8,8,-5,6), Route(8,2,8,-3), Route(9,7,5,8), Route(-4,1,4,1) },
        new[] { Route(-9,-5,-9,6), Route(-9,8,-3,9), Route(-3,-3,4,2), Route(10,-8,6,-7), Route(10,1,10,5), Route(8,8,12,9) },
        new[] { Route(-8,-6,-8,-1), Route(1,-5,0,-.5f), Route(-8,2,-2,2), Route(9,1,4,2), Route(-2,8,2,10), Route(9,8,7,5) }
    };

    static (Vector2 start, Vector2 end) Route(float startX, float startZ, float endX, float endZ) =>
        (new Vector2(startX, startZ), new Vector2(endX, endZ));

    int GhostCount => chapter < 5 ? 5 : 6;
    internal bool TighterPatrols => chapter >= 6;
    float nextReinforcement;

    void PopulateGhosts()
    {
        if (chapter >= 5)
        {
            var routes = EstatePatrols[chapter - 5];
            for (int slot = 0; slot < routes.Length; slot++)
                Spawn(GhostModels[slot], At(routes[slot].start.x, routes[slot].start.y),
                    At(routes[slot].end.x, routes[slot].end.y), slot);
            return;
        }

        var anchors = new[] { At(11, -8), At(-11, -8), At(-11, 9), At(10, 10), At(0, 7), At(4, -5) };
        for (int slot = 0; slot < GhostCount; slot++)
        {
            int lane = (slot + chapter) % anchors.Length;
            var corner = anchors[lane];
            var endpoint = Vector3.Lerp(corner, anchors[(lane + (chapter % 2 == 0 ? 1 : 5)) % anchors.Length], .40f);
            Spawn(GhostModels[slot], corner, endpoint, slot);
        }
        if (chapter == 1) Spawn(5, At(3, 6), At(0, 1), GhostCount);
    }

    void Spawn(int model, Vector3 from, Vector3 to, int slot)
    {
        var candidates = reachablePoints.Where(point => Vector3.Distance(point, spawn) > 4.5f &&
            foes.All(enemy => Vector3.Distance(point, enemy.transform.position) > 2.2f))
            .OrderBy(point => (point - from).sqrMagnitude);
        var path = new NavMeshPath();
        foreach (var start in candidates)
        {
            if (!NavMesh.SamplePosition(start, out var origin, .75f, NavMesh.AllAreas)) continue;
            var destinations = reachablePoints.Where(point => Vector3.Distance(point, origin.position) > 2.25f)
                .OrderBy(point => (point - to).sqrMagnitude);
            foreach (var destination in destinations)
            {
                if (!NavMesh.SamplePosition(destination, out var end, .75f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(origin.position, end.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                var ghost = new GameObject(model == 5 ? "Alarm statue" : "Ghost " + (slot + 1)).AddComponent<Watcher>();
                ghost.transform.position = origin.position;
                ghost.transform.rotation = Quaternion.LookRotation(end.position - origin.position);
                ghost.Setup(this, model, end.position);
                foes.Add(ghost);
                return;
            }
        }
        Debug.LogError("No reachable patrol route for ghost slot " + slot, this);
    }
    readonly RaycastHit[] hits = new RaycastHit[16];
    public bool Clear(Vector3 a, Vector3 b)
    {
        Vector3 v = b - a;
        int n = Physics.RaycastNonAlloc(a + Vector3.up * .85f, v.normalized, hits, v.magnitude, -1, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (!hits[i].transform.IsChildOf(player.transform)) return false;
        return true;
    }
    public void Alarm(Watcher source)
    {
        Play(4);
        if (source.statue) foreach (var enemy in foes) if (Vector3.Distance(enemy.transform.position, source.transform.position) < 10) enemy.Hear(P);
        if (!TighterPatrols || source.statue || Time.time < nextReinforcement) return;

        var position = source.transform.position;
        var backup = foes.Where(enemy => enemy != source && !enemy.statue &&
                (enemy.state == Watcher.State.Idle || enemy.state == Watcher.State.Patrol || enemy.state == Watcher.State.ReturnToPatrol) &&
                (enemy.transform.position - position).sqrMagnitude < 36)
            .OrderBy(enemy => (enemy.transform.position - position).sqrMagnitude)
            .FirstOrDefault(enemy => Clear(position, enemy.transform.position));
        if (!backup) return;
        nextReinforcement = Time.time + 8;
        backup.Hear(P);
    }
    public void Caught() { page = "Caught"; Play(2); elapsed = 0; }
}
