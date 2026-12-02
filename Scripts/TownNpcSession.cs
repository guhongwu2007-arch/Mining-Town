using System;

namespace MiningTown
{
    public enum NpcMode { Exploring, OutdoorDialogue, InsideStore, CounterDialogue, PlayingMinecart }

    // This state machine owns input focus. Only durable town changes go in the save.
    public sealed class TownNpcSession
    {
        public NpcMode Mode { get; private set; }
        public Townsperson Speaker { get; private set; }
        public string PageKey { get; private set; }
        private bool noraMetAtHouse;

        public bool InStore { get { return Mode == NpcMode.InsideStore || Mode == NpcMode.CounterDialogue; } }
        public bool Talking { get { return Mode == NpcMode.OutdoorDialogue || Mode == NpcMode.CounterDialogue; } }
        public bool NoraStillAtHouse { get { return Talking && Speaker == Townsperson.Nora && noraMetAtHouse; } }
        public DialoguePage Page { get { return TownDialogue.Profile(Speaker).Pages[PageKey]; } }

        public void Reset()
        {
            Mode = NpcMode.Exploring;
            noraMetAtHouse = false;
            PageKey = null;
        }

        public bool StartTalking(Townsperson person, SaveData s)
        {
            bool atCounter = Mode == NpcMode.InsideStore && person == Townsperson.Mara;
            if (!atCounter && Mode != NpcMode.Exploring) return false;
            if (person == Townsperson.Eli && !s.bridgeRepaired) return false;
            if (person == Townsperson.Mara && atCounter != ExpansionRules.Repaired(s, "store")) return false;
            Speaker = person;
            noraMetAtHouse = person == Townsperson.Nora && !s.gardenPromised;
            Mode = atCounter ? NpcMode.CounterDialogue : NpcMode.OutdoorDialogue;
            PageKey = TownNpcRules.Greeting(person, s, atCounter);
            return true;
        }

        public bool EnterStore(SaveData s)
        {
            if (Mode != NpcMode.Exploring && !(Mode == NpcMode.OutdoorDialogue && Speaker == Townsperson.Mara))
                return false;
            if (!ExpansionRules.Repaired(s, "store")) return false;
            Mode = NpcMode.InsideStore;
            PageKey = null;
            return true;
        }

        public void BackOut(SaveData s)
        {
            switch (Mode)
            {
                case NpcMode.PlayingMinecart:
                    Mode = NpcMode.OutdoorDialogue;
                    PageKey = s.minecartRounds > 0 ? "mapped" : "paused";
                    break;
                case NpcMode.CounterDialogue:
                    Mode = NpcMode.InsideStore;
                    PageKey = null;
                    break;
                default:
                    Reset();
                    break;
            }
        }

        // Dispatch only a choice offered on the current page; check again before paying a cost.
        public bool Choose(int index, SaveData s, Func<TownAction, bool> changeTown)
        {
            if (!Talking || index < 0 || index >= Page.Choices.Length) return false;
            DialogueChoice choice = Page.Choices[index];
            string reason;
            if (!TownNpcRules.CanChoose(choice.Action, s, out reason)) return false;
            switch (choice.Action)
            {
                case TownAction.Leave:
                    BackOut(s);
                    return true;
                case TownAction.EnterStore:
                    return EnterStore(s);
                case TownAction.PlayMinecart:
                    Mode = NpcMode.PlayingMinecart;
                    PageKey = null;
                    return true;
                case TownAction.Read:
                    break;
                default:
                    if (!changeTown(choice.Action)) return false;
                    break;
            }

            PageKey = choice.Next;
            if (PageKey == "@greeting")
                PageKey = NoraStillAtHouse && s.gardenPromised ? "accepted" : TownNpcRules.Greeting(Speaker, s, InStore);
            if (Speaker == Townsperson.Nora && PageKey == "vote" && s.electedMayor) PageKey = "elected";
            return true;
        }
    }
}
