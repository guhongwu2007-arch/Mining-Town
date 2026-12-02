using System;
using System.Collections.Generic;

namespace MiningTown
{
    public sealed class ValleySite
    {
        public readonly string Id, Name, Story;
        public readonly float X, Z;
        public ValleySite(string id, string name, float x, float z, string story)
        { Id = id; Name = name; X = x; Z = z; Story = story; }
    }

    // Unity-independent progression. Rewards are one-time and saved with the town.
    public static class ExpansionRules
    {
        public const int TrailCost = 6, PowerCost = 8;
        public const float TrailX = -30f, TrailZ = -1f;
        public static readonly ValleySite[] Supplies =
        {
            new ValleySite("tools", "Forester's tool chest", -51, 8,
                "A usable tool kit! Take it to the Railway Depot on the eastern road."),
            new ValleySite("west_coil", "Western copper coil", -45, 49,
                "Copper coil recovered from the old logging rail. Two generations used this line."),
            new ValleySite("north_fuse", "Northern fuse box", 3, 60,
                "The spare fuses are still dry. The power station can use them."),
            new ValleySite("east_switch", "Eastern switch gear", 44, 57,
                "Switch gear recovered. These parts can reconnect the town's circuit.")
        };
        public static readonly ValleySite[] Landmarks =
        {
            new ValleySite("garden", "The last family garden", 18, -34,
                "Someone still tends these rows. The town was never completely abandoned. +5 Honor."),
            new ValleySite("rail", "Old railway ledger", 47, -5,
                "The depot ledger lists timber, groceries and letters alongside ore. +5 Honor."),
            new ValleySite("overlook", "Valley overlook", -46, 61,
                "From the ridge, the houses look like a town again. There is still a future here. +5 Honor.")
        };

        public static bool Repaired(SaveData s, string id) { return s.repairedBuildingIds.Contains(id); }
        public static bool Has(SaveData s, string id) { return s.recoveredSupplyIds != null && s.recoveredSupplyIds.Contains(id); }
        public static int Parts(SaveData s)
        {
            int count = 0;
            for (int i = 1; i < Supplies.Length; i++) if (Has(s, Supplies[i].Id)) count++;
            return count;
        }
        public static bool Complete(SaveData s)
        { return s.powerRestored && s.repairedBuildingIds.Count == GameRules.RepairableHouseCount; }

        public static bool CanRepair(SaveData s, string id, out string message)
        {
            message = "";
            if (id == "depot" && (!Has(s, "tools") || !Repaired(s, "store")))
                message = "Reopen the General Store and recover the tool chest in the western forest first.";
            else if ((id == "pump" || id == "station") && !Repaired(s, "depot"))
                message = "Repair the eastern Railway Depot first so its tools can be used here.";
            return message.Length == 0;
        }

        public static bool TryClearTrail(SaveData s, out string message)
        {
            if (s.forestTrailCleared) { message = "The western forest trail is open."; return false; }
            if (!Repaired(s, "forester"))
            { message = "Repair the Forester's Cabin just north of this trail first."; return false; }
            if (s.wood < TrailCost) { message = "You need 6 wood to shore up the western trail."; return false; }
            s.wood -= TrailCost; s.forestTrailCleared = true; s.honor += 10;
            message = "Forest trail cleared! +10 Honor. Recover the tool chest in the deep woods.";
            return true;
        }

        public static bool TryRecover(SaveData s, string id, out string message)
        {
            ValleySite site = Array.Find(Supplies, item => item.Id == id);
            if (site == null) { message = "Unknown supply cache."; return false; }
            if (Has(s, id)) { message = "You already recovered these supplies."; return false; }
            if (id == "tools" && !s.forestTrailCleared)
            { message = "Clear the western forest trail first."; return false; }
            if (id != "tools" && (!s.bridgeRepaired || s.minecartRounds < 1 || !Repaired(s, "depot")))
            { message = "Repair the Railway Depot, then finish one Lucky Minecart round for the miner's supply map."; return false; }
            s.recoveredSupplyIds.Add(id);
            message = site.Story;
            return true;
        }

        public static bool TryInspect(SaveData s, string id, out string message)
        {
            ValleySite site = Array.Find(Landmarks, item => item.Id == id);
            if (site == null) { message = "Unknown landmark."; return false; }
            if (s.inspectedLandmarkIds.Contains(id)) { message = site.Name + " is recorded in your journal."; return false; }
            if (site.Z > WorldLayout.RiverNorth && !s.bridgeRepaired)
            { message = "Repair the bridge first."; return false; }
            s.inspectedLandmarkIds.Add(id); s.honor += 5; message = site.Story; return true;
        }

        public static bool CanRestorePower(SaveData s, out string message)
        {
            if (s.powerRestored) { message = "The town's lamps are already on."; return false; }
            if (!Repaired(s, "station") || !Repaired(s, "pump") || !Repaired(s, "workshop"))
            { message = "Repair the North Power Station, River Pump House and original Workshop House first."; return false; }
            if (Parts(s) != 3) { message = "Recover all 3 electrical parts marked on the northern map."; return false; }
            if (s.wood < PowerCost) { message = "Bring 8 wood to finish the circuit supports."; return false; }
            message = "";
            return true;
        }

        public static bool TryRestorePower(SaveData s, out string message)
        {
            if (!CanRestorePower(s, out message)) return false;
            s.wood -= PowerCost; s.powerRestored = true; s.honor += 40;
            message = "POWER RESTORED! +40 Honor. Warm lamps light the valley. Finish the remaining homes to complete Chapter One.";
            return true;
        }

        public static int ExtraHonor(SaveData s)
        { return (s.forestTrailCleared ? 10 : 0) + (s.powerRestored ? 40 : 0) + (s.inspectedLandmarkIds == null ? 0 : s.inspectedLandmarkIds.Count * 5); }

        public static bool Validate(SaveData s, out string error)
        {
            error = null;
            if (s.recoveredSupplyIds == null || s.inspectedLandmarkIds == null)
                error = "Expansion progress is missing.";
            else if (s.minecartRounds < 0 || s.minecartBestScore < 0 || s.minecartBestScore > 6
                || s.minecartBestStreak < 0 || s.minecartBestStreak > s.minecartRounds
                || (s.minecartRounds == 0 && s.minecartBestScore != 0)
                || (s.minecartRounds > 0 && !s.bridgeRepaired)
                || !WorldLayout.Finite(s.activePlaySeconds) || s.activePlaySeconds < 0)
                error = "Invalid minigame record or play time.";
            else
            {
                var unique = new HashSet<string>();
                foreach (string id in s.recoveredSupplyIds)
                {
                    if (!unique.Add(id) || Array.Find(Supplies, item => item.Id == id) == null)
                    { error = "Invalid or repeated supply ID."; return false; }
                    if (id == "tools" ? !s.forestTrailCleared : (!s.bridgeRepaired || s.minecartRounds < 1 || !Repaired(s, "depot")))
                    { error = "Supply prerequisites are missing."; return false; }
                }
                unique.Clear();
                foreach (string id in s.inspectedLandmarkIds)
                {
                    ValleySite site = Array.Find(Landmarks, item => item.Id == id);
                    if (site == null || !unique.Add(id) || (site.Z > WorldLayout.RiverNorth && !s.bridgeRepaired))
                    { error = "Invalid landmark progress."; return false; }
                }
                foreach (string id in s.repairedBuildingIds)
                    if (!CanRepair(s, id, out error)) return false;
                error = null;
                if (s.forestTrailCleared && !Repaired(s, "forester")) error = "The forest trail requires the cabin repair.";
                if (!s.forestTrailCleared)
                    foreach (int id in s.collectedWoodIds)
                        if (WorldLayout.Resources[id].X < -32f && WorldLayout.Resources[id].Z < WorldLayout.RiverSouth)
                            error = "Western supplies require the cleared trail.";
                if (s.powerRestored && (Parts(s) != 3 || !Repaired(s, "station") || !Repaired(s, "pump") || !Repaired(s, "workshop")))
                    error = "Power restoration prerequisites are missing.";
            }
            return error == null;
        }
    }
}
