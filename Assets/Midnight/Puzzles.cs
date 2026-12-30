using UnityEngine;
using System.Linq;
public partial class MidnightGame
{
    string Target()
    {
        if (chapter == 0) foreach (var id in new[] { "Torch", "Letter", "Key" }) if (!Got(id)) return id;
        if (chapter == 2) for (int i = 0; i < 3; i++) if (!Got("Fuse" + i)) return "Fuse" + i;
        if (chapter >= 5)
            for (int index = 0; index < ExtraTrial.Relays; index++)
                if (!Got("Relay" + index)) return "Relay" + index;
        if (chapter == 4 && !Got("Seal")) return "Seal";
        if (chapter > 0 && !Got("Solved")) return "Dial" + Order[step];
        if (!Got("Seal")) return "Seal";
        return "Exit";
    }
    int step;
    static readonly string[] OriginalOrders = { "", "201", "102", "1302", "02413" };
    string Order => chapter >= 5 ? ExtraTrial.Order : OriginalOrders[chapter];
    int RelayCount => save.bag.Count(key => key.StartsWith(chapter + ".Relay", System.StringComparison.Ordinal));
    bool PuzzleReady => chapter == 2 ? CountFuses() == 3 : chapter == 4 ? Got("Seal") : chapter < 5 || RelayCount == ExtraTrial.Relays;
    string Objective()
    {
        if (chapter == 2 && CountFuses() < 3) return "Find the missing fuses    " + CountFuses() + " / 3";
        if (chapter >= 5 && !Got("Solved"))
            return !PuzzleReady
                ? "Find the relay tokens    " + RelayCount + " / " + ExtraTrial.Relays
                : ExtraTrial.Goal + "    " + step + " / " + Order.Length + "    [J]";
        if (chapter > 0 && !Got("Solved") && (chapter != 4 || Got("Seal"))) return new[] { "", "Pull books by year", "Connect the terminals", "Arrange the portraits", "Offer the five seals" }[chapter] + "    " + step + " / " + Order.Length + "    [J]";
        return sites.First(s => s.item.id == Target()).item.description;
    }
    int CountFuses() => save.bag.Count(k => k.StartsWith("2.Fuse"));
    string Clue() => chapter >= 5 ? ExtraTrial.Clue : new[]{
 Got("Letter")?"Find the brass key in the east. Turn it in the clock.":"I woke up alone. A lamp was left near my bed.",
 "Read the spines from oldest to newest. The stone eyes call the dead.",
 "Three fuses first. Follow the line from the source through the coil to the lamp.",
 "Hang the family in birth order, eldest first. The skeleton checks nearby wardrobes.",
 "Ash feeds Thorn. Thorn reaches Star. Then Tide washes Bone. Five lost pages unlock the bell."
 }[chapter];
    void Later()
    {
        if (chapter >= 5)
        {
            BuildExtraTrial();
            return;
        }
        if (chapter == 2) for (int j = 0; j < 3; j++)
            {
                string id = "Fuse" + j;
                Add(id, "Take fuse", 17, At(j == 0 ? -7 : 7, j == 1 ? -6 : 5), () => Take(id, "Fuse fitted to the circuit"));
            }
        string[] labels = chapter == 1 ? new[] { "Moon   1872", "Rose   1901", "Raven   1844" } :
        chapter == 2 ? new[] { "Coil", "Source", "Lamp" } :
        chapter == 3 ? new[] { "Ada   1878", "Silas   1812", "Eve   1899", "Edith   1847" } : seals.Take(OriginalOrders[chapter].Length).ToArray();
        var locations = new[] { At(-6, 3), At(5, -4), At(2, 6), At(-1, -4), At(7, 1) };
        if (chapter == 3) locations = new[] { At(-11, 6), At(11, -5), At(1, 11), At(-9, -11) };
        if (chapter == 4) locations = new[] { At(11, -6), At(-11, 0), At(-6, 6), At(0, 12), At(7, 1) };
        for (int j = 0; j < labels.Length; j++)
        {
            int i = j;
            Add("Dial" + i, labels[i], chapter == 1 ? 14 : chapter == 2 ? 16 : chapter == 3 ? 10 + i : 9, locations[i], () =>
            {
                UseDial(i, labels[i]);
            }, true);
        }
        if (chapter == 4) Add("Release", "Ring the bell", 16, At(0, 2), () =>
        {
            if (save.bag.Count(k => k.EndsWith(".Memory")) == 5 && Got("Solved")) Take("Release", "Five names echo in the dark.");
            else Message("Bring five lost pages and complete the rite.");
        });
    }

    void UseDial(int index, string label)
    {
        if (Got("Solved")) { Message("The seal has broken."); return; }
        if (!PuzzleReady) { Message(Objective()); return; }
        if (Order[step] - '0' != index)
        {
            step = save.sequenceStep = 0;
            Commit();
            Message("The sequence broke. Check the journal.");
            Play(4);
            foreach (var ghost in foes)
                if (chapter >= 5 || Vector3.Distance(ghost.transform.position, P) < 10) ghost.Hear(P);
            return;
        }

        save.sequenceLevel = chapter;
        save.sequenceStep = ++step;
        save.checkpoint = sites.First(site => site.item.id == "Dial" + index).root.position;
        if (step == Order.Length)
        {
            Take("Solved", EscapeRun || chapter == 4 ? "Run for the exit!" : "The lock opens. Recover the seal.");
            Play(3);
            if (EscapeRun) foreach (var ghost in foes) ghost.Hear(P);
        }
        else { Commit(); Message(label + "   •   " + step + " of " + Order.Length); Play(5); }
    }
}
