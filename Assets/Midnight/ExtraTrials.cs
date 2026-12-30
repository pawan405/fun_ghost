using UnityEngine;

public partial class MidnightGame
{
    sealed class Trial
    {
        public readonly string Goal, Clue, Order;
        public readonly string[] Labels;
        public readonly Vector3 Seal, Exit;
        public readonly int Relays;

        public Trial(string goal, string clue, string order, string[] labels, int relays, Vector3 seal, Vector3 exit)
        {
            Goal = goal;
            Clue = clue;
            Order = order;
            Labels = labels;
            Relays = relays;
            Seal = seal;
            Exit = exit;
        }
    }

    static readonly Trial[] Trials =
    {
        new Trial("Put the toys back", "Collect the two relay tokens. Then place: Drum, Doll, Horse, Train.", "2031",
            new[] { "Doll", "Train", "Drum", "Horse" }, 2, new Vector3(-8, 0, 7), new Vector3(11, 0, 6)),
        new Trial("File the books oldest first", "Collect two relay tokens. File the dated books in ascending year order.", "30241",
            new[] { "Maps  1840", "Sea  1904", "Stars  1862", "Ash  1801", "Night  1887" }, 2, new Vector3(10, 0, -8), new Vector3(-11, 0, 8)),
        new Trial("Ground the flooded circuit", "Collect all three relay tokens. Route Earth, Source, Coil, Relay, Lamp.", "13042",
            new[] { "Coil", "Earth", "Lamp", "Source", "Relay" }, 3, new Vector3(-10, 0, -5), new Vector3(11, 0, 9)),
        new Trial("Answer the echoes", "Collect three relay tokens. Repeat: Bell, Knock, Whisper, Footstep, Hush.", "42031",
            new[] { "Whisper", "Hush", "Knock", "Footstep", "Bell" }, 3, new Vector3(10, 0, 9), new Vector3(-11, 0, -8)),
        new Trial("Count down to dawn", "Collect three relay tokens. Work from the highest numeral to the lowest. Then take Dawn and reach the exit.", "14302",
            new[] { "II", "V", "I", "III", "IV" }, 3, new Vector3(10, 0, -8), new Vector3(-10, 0, 8))
    };

    Trial ExtraTrial => Trials[chapter - 5];

    void BuildExtraTrial()
    {
        var trial = ExtraTrial;
        var relayLocations = new[] { At(-12, -8), At(12, 6), At(-10, 11) };
        var dialLocations = new[] { At(-9, 2), At(8, -6), At(-4, 9), At(9, 9), At(2, -10) };
        for (int index = 0; index < trial.Relays; index++)
        {
            string id = "Relay" + index;
            Add(id, "Collect relay token", 17, relayLocations[(index + chapter) % relayLocations.Length],
                () => Take(id, "Relay recovered"));
        }
        for (int index = 0; index < trial.Labels.Length; index++)
        {
            int dial = index;
            string label = trial.Labels[dial];
            Add("Dial" + dial, label, 10 + dial % 4, dialLocations[(dial + chapter) % dialLocations.Length],
                () => UseDial(dial, label), true);
        }
    }
}
