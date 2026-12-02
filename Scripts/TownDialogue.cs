using System;
using System.Collections.Generic;

namespace MiningTown
{
    public enum Townsperson { Cal, Mara, Eli, Nora, Inez }
    public enum TownAction
    {
        Read, Leave, RepairBridge, ReopenStore, EnterStore, BuySeeds, AcceptGarden,
        PlantSeeds, PlayMinecart, RestorePower, HoldVote
    }

    public sealed class DialogueChoice
    {
        public readonly string Label, Next;
        public readonly TownAction Action;

        public DialogueChoice(string label, TownAction action, string next = null)
        {
            Label = label;
            Action = action;
            Next = next;
        }
    }

    public sealed class DialoguePage
    {
        public readonly string Key, Speech;
        public readonly DialogueChoice[] Choices;

        public DialoguePage(string key, string speech, params DialogueChoice[] choices)
        {
            Key = key;
            Speech = speech;
            Choices = choices;
        }
    }

    public sealed class TownspersonProfile
    {
        public readonly Townsperson Id;
        public readonly string Name, Role;
        public readonly Dictionary<string, DialoguePage> Pages = new Dictionary<string, DialoguePage>();

        public TownspersonProfile(Townsperson id, string name, string role, params DialoguePage[] pages)
        {
            Id = id;
            Name = name;
            Role = role;
            foreach (DialoguePage page in pages) Pages.Add(page.Key, page);
        }
    }

    // Each choice names either a page on the same tree or a gameplay action.
    // Costs and checklist tokens in speech are filled from the current save and rules.
    public static class TownDialogue
    {
        private static DialogueChoice Ask(string label, string page)
        {
            return new DialogueChoice(label, TownAction.Read, page);
        }

        private static DialogueChoice Do(string label, TownAction action, string page = null)
        {
            return new DialogueChoice(label, action, page);
        }

        private static readonly DialogueChoice Back = Ask("Back", "@greeting");
        private static readonly DialogueChoice Bye = Do("Leave conversation", TownAction.Leave);

        public static readonly TownspersonProfile[] People =
        {
            new TownspersonProfile(Townsperson.Cal, "Cal", "Bridge keeper",
                new DialoguePage("broken", "See the white flood line on that post? We lost the middle span that night. I've got the bolts. Bring me {bridge} wood and we'll have a footbridge by supper.",
                    Do("Rebuild the span  /  {bridge} wood", TownAction.RepairBridge, "open"),
                    Ask("Who needs the bridge?", "crossing"), Ask("Where can I find wood?", "timber"), Bye),
                new DialoguePage("crossing", "Eli still walks down from the mine with his lunch tin. Some mornings we wave at each other across the water. I'd like to ask how he's doing without shouting.",
                    Back, Bye),
                new DialoguePage("timber", "Look for gold bundles along Main Street and the south lanes. Each bundle has two usable boards. Leave the loose planks on the riverbank; they're soaked through.",
                    Back, Bye),
                new DialoguePage("open", "Hear that? No creak. Go straight over, then follow the path to the boarded mine. Eli's the one in the lamp hat. Ask him what he kept when the company pulled out.",
                    Ask("Is the old mine open?", "mine"), Bye),
                new DialoguePage("mine", "Those boards stay put. The carts Eli saved are outside the entrance. He'd rather teach you his game than let anyone set foot in that shaft.",
                    Back, Bye)),

            new TownspersonProfile(Townsperson.Mara, "Mara", "General Store owner",
                new DialoguePage("shut", "I still have my mother's till key. What I don't have is a front that keeps the rain out. {store} wood would do the frame and the shutters.",
                    Do("Reopen the store  /  {store} wood", TownAction.ReopenStore, "opening"),
                    Ask("What's left to sell?", "shelves"), Bye),
                new DialoguePage("shelves", "One jar of runner-bean seed. Nora's family saved a handful every autumn. If that garden comes back, I'll have something local to put in this window again.",
                    Back, Bye),
                new DialoguePage("opening", "There. That door hasn't swung cleanly in years. Come inside and meet me at the counter.",
                    Do("Step inside", TownAction.EnterStore), Bye),
                new DialoguePage("counter", "Mind the loose floorboard. I can trade you one packet of valley beans for {seed} wood. Nora knows where the old seed rows are.",
                    Do("Buy bean seeds  /  {seed} wood", TownAction.BuySeeds, "sold"),
                    Ask("What was this counter used for?", "counterStory"), Bye),
                new DialoguePage("sold", "That's the last packet. Find Nora and ask about the south garden. She'll show you which row to plant.",
                    Ask("What was this counter used for?", "counterStory"), Bye),
                new DialoguePage("growing", "Nora sent word the beans are in. I'm leaving the front shelf empty for the first basket.",
                    Ask("What was this counter used for?", "counterStory"), Bye),
                new DialoguePage("counterStory", "On payday the mine kept its books on one side of this counter. My mother kept credit for families on the other. I kept her book.",
                    Back, Bye)),

            new TownspersonProfile(Townsperson.Eli, "Eli", "Retired miner",
                new DialoguePage("hello", "Cal fixed the span, did he? Pull up a crate. We used these little carts to pass a wet lunch break. Play one round and I'll show you where we hid the spare electrical parts.",
                    Do("Play Lucky Minecart", TownAction.PlayMinecart), Ask("Teach me the rules", "rules"),
                    Ask("Why is the mine boarded?", "shaft"), Bye),
                new DialoguePage("rules", "Pick one of three carts. Keep its 1, 2 or 3 points, or open one of two sacks. One doubles the prize; the other is empty. Finish a round either way to earn my marked map.",
                    Do("Let's play", TownAction.PlayMinecart), Back, Bye),
                new DialoguePage("shaft", "We nailed it shut ourselves after the last shift. The parts are in caches above ground. You can light this town again without sending anyone back down.",
                    Back, Bye),
                new DialoguePage("mapped", "Here, the pencil marks are mine. The coil is northwest, the fuse box up on the ridge, and the switch gear northeast. Get the railway depot working so you can haul them.",
                    Do("Play another round", TownAction.PlayMinecart), Ask("Remind me of the rules", "rules"), Bye),
                new DialoguePage("paused", "We never counted a round until someone opened a sack or kept the prize. Want me to lay out the carts again?",
                    Do("Play a round", TownAction.PlayMinecart), Ask("Rules", "rules"), Bye)),

            new TownspersonProfile(Townsperson.Nora, "Nora", "Gardener & town clerk",
                new DialoguePage("ask", "My dad left a garden fork by the last family plot. I've kept the weeds down, but I haven't a single bean to sow. Could you get the old seed packet from Mara?",
                    Do("I'll get the seeds", TownAction.AcceptGarden, "accepted"),
                    Ask("Where is Mara's store?", "directions"), Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("accepted", "I'll meet you at the south garden. Look for the empty bean poles beside the rows. Bring me Mara's packet and we'll put the first crop in together.",
                    Ask("Where is the store?", "directions"), Bye),
                new DialoguePage("waiting", "The poles are in. Have you got Mara's seed packet? If the shop's still boarded up, help her fix the shutters first.",
                    Do("Plant the packet together", TownAction.PlantSeeds, "planted"),
                    Ask("Where is the store?", "directions"), Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("directions", "Take the road south from Main Street. The General Store is just west of it. Once it's repaired, go in the front door and speak to Mara at the counter.",
                    Back, Bye),
                new DialoguePage("planted", "There, two beans to a pole. In September the children can pick the bottom ones and I'll bring a stool for the rest. That's a harvest worth staying for.",
                    Ask("Ask about the town vote", "vote"), Bye),
                new DialoguePage("vote", "The town charter is still in my ledger. With {vote} Honor, the residents will back a new mayor. If you want the job, I'll call the vote here.",
                    Do("Stand for mayor", TownAction.HoldVote, "elected"), Back, Bye),
                new DialoguePage("elected", "Five hands went up before I finished reading your name. It's in the ledger now, Mayor. When the company writes again, they'll have to address this town by name.",
                    Back, Bye)),

            new TownspersonProfile(Townsperson.Inez, "Inez", "Town electrician",
                new DialoguePage("dark", "I used to kill this circuit at the end of every shift. Today we get to do the opposite. Help me check the parts and the buildings, then we'll close the switch together.",
                    Ask("Read the work order", "work"), Do("Reconnect the town", TownAction.RestorePower, "lit"),
                    Ask("Who owns the line?", "line"), Bye),
                new DialoguePage("work", "{workOrder}",
                    Do("Close the switch  /  {power} wood", TownAction.RestorePower, "lit"), Back, Bye),
                new DialoguePage("line", "See the brass tags? Every house has a name stamped on it. The company only bothered to number the shafts. I kept the names when I redrew the circuit.",
                    Back, Bye),
                new DialoguePage("lit", "Look down the hill. Kitchen windows, all the way to the bridge. I've waited years to see those lamps without a shift whistle blowing.",
                    Ask("What's in that envelope?", "letter"), Bye),
                new DialoguePage("letter", "Postmarked yesterday. The old company wants us to mark out its right of way. I put it in Nora's town ledger. This time everybody gets to read the fine print.",
                    Back, Bye))
        };

        public static TownspersonProfile Profile(Townsperson id) { return People[(int)id]; }
    }
}
