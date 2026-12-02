using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private readonly List<GameObject> supplyViews = new List<GameObject>();
        private readonly List<GameObject> landmarkViews = new List<GameObject>();
        private readonly List<GameObject> valleyLamps = new List<GameObject>();
        private GameObject forestBarrier, circuitOn;
        private float recentActionAt = -100f;
        private Vector3 previousTimingPosition;
        private SaveData observedSession;
        private struct ValleyObjective
        {
            public string Text;
            public float X, Z;
            public ValleyObjective(string text, float x, float z) { Text = text; X = x; Z = z; }
        }

        private static void ExpandValleyBounds()
        {
            WorldLayout.MinX = Mathf.Min(WorldLayout.MinX, -58);
            WorldLayout.MaxX = Mathf.Max(WorldLayout.MaxX, 54);
            WorldLayout.MinZ = Mathf.Min(WorldLayout.MinZ, -40);
            WorldLayout.MaxZ = Mathf.Max(WorldLayout.MaxZ, 66);
        }

        private void BuildValleyExpansion()
        {
            ExpandValleyBounds();
            // Baked/editable scenes do not serialize the runtime material references.
            if (timber == null)
            {
                timber = Colored(new Color(0.43f, 0.27f, 0.16f));
                slate = Colored(new Color(0.24f, 0.31f, 0.34f));
                gold = Colored(new Color(0.96f, 0.71f, 0.28f));
                cream = Colored(new Color(0.94f, 0.88f, 0.71f));
                foliage = Colored(new Color(0.21f, 0.35f, 0.29f));
                stone = Colored(new Color(0.38f, 0.41f, 0.39f));
                damagedWall = Colored(new Color(0.43f, 0.45f, 0.40f));
            }
            if (roadMaterial == null) roadMaterial = Colored(new Color(0.61f, 0.53f, 0.39f));
            ground.position = new Vector3((WorldLayout.MinX + WorldLayout.MaxX) / 2f, ground.position.y,
                (WorldLayout.MinZ + WorldLayout.MaxZ) / 2f);
            ground.localScale = new Vector3(WorldLayout.MaxX - WorldLayout.MinX + 2, ground.localScale.y,
                WorldLayout.MaxZ - WorldLayout.MinZ + 2);
            river.position = new Vector3(ground.position.x, river.position.y, river.position.z);
            river.localScale = new Vector3(ground.localScale.x, river.localScale.y, river.localScale.z);
            Transform oldBoundary = transform.Find("Boundary Trees");
            if (oldBoundary != null) oldBoundary.gameObject.SetActive(false);

            foreach (BuildingDefinition definition in WorldLayout.Buildings)
                if (!houses.Exists(house => house.Id == definition.Id)) BuildHouse(definition, houses.Count);
            BuildResources(); // Appends missing bundles to existing editable scenes as well.

            ValleyRoad("Western road", -16, -1, 29, 2.4f);
            ValleyRoad("Forest path", -44, -1, 26, 2.0f);
            ValleyRoad("Forester approach", -27, 1, 2, 9);
            ValleyRoad("Forest spur", -51, 3, 2, 10);
            ValleyRoad("South road", 0, -24, 2.5f, 29);
            ValleyRoad("Store lane", -4, -28, 10, 2);
            ValleyRoad("Garden lane", 17, -30, 34, 2);
            ValleyRoad("Eastern road", 35, -1, 36, 2.5f);
            ValleyRoad("Depot approach", 39, -7, 2, 12);
            ValleyRoad("North bank road", -2, 26, 102, 2.5f);
            ValleyRoad("Ridge road", -30, 45, 2.2f, 37);
            ValleyRoad("Northern rail path", 2, 48, 89, 2.5f);
            ValleyRoad("Power approach", -17, 50, 2, 5);
            ValleyRoad("Pump approach", 42, 30, 2.2f, 9);
            ValleyRoad("Eastern ridge path", 44, 46, 2.2f, 40);
            ValleyRoad("Fuse path", 3, 55, 2, 14);

            // Earth-tone patches, gardens and abandoned industrial routes.
            Material forestFloor = Colored(new Color(0.25f, 0.34f, 0.26f));
            Material soil = Colored(new Color(0.37f, 0.29f, 0.21f));
            Shape("Western forest floor", PrimitiveType.Cube, new Vector3(-45, -0.04f, -8), new Vector3(25, 0.01f, 50), forestFloor);
            Shape("Old freight yard", PrimitiveType.Cube, new Vector3(40, -0.04f, -7), new Vector3(19, 0.01f, 14), soil);
            Shape("Ridge gravel", PrimitiveType.Cube, new Vector3(-15, -0.04f, 55), new Vector3(17, 0.01f, 17), stone);
            for (int row = 0; row < 5; row++)
            {
                Shape("Garden bed", PrimitiveType.Cube, new Vector3(18, 0.015f, -35 + row * 1.1f), new Vector3(9, 0.08f, 0.5f), soil);
                for (int plant = 0; plant < 7; plant++)
                    Shape("Vegetables", PrimitiveType.Cube, new Vector3(14.5f + plant * 1.2f, 0.16f, -35 + row * 1.1f), new Vector3(0.24f, 0.27f, 0.24f), foliage);
            }
            for (int z = -15; z < 17; z += 2) RailSleeper(35, z);
            for (int z = 25; z < 45; z += 2) RailSleeper(25, z);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Freight rail", PrimitiveType.Cube, new Vector3(35 + side * 0.65f, 0.16f, 0), new Vector3(0.09f, 0.12f, 32), slate);
                Shape("Mine rail", PrimitiveType.Cube, new Vector3(25 + side * 0.65f, 0.16f, 35), new Vector3(0.09f, 0.12f, 20), slate);
            }
            for (int i = 0; i < 5; i++)
            {
                Shape("Freight crate", PrimitiveType.Cube, new Vector3(45 + (i % 2) * 1.2f, 0.45f, -9 + i * 1.1f), new Vector3(0.9f, 0.9f, 0.9f), timber);
                Shape("Old rail cart", PrimitiveType.Cube, new Vector3(25, 0.6f, 33 + i * 2.1f), new Vector3(1.3f, 0.8f, 1.5f), slate);
            }

            forestBarrier = Group("Fallen timber blocking the western trail");
            for (float z = WorldLayout.MinZ; z < WorldLayout.RiverSouth; z += 2.0f)
            {
                GameObject fallen = Shape("Fallen timber", PrimitiveType.Cylinder, new Vector3(-32, 0.55f, z),
                    new Vector3(0.9f, 1.15f, 0.9f), timber, forestBarrier.transform);
                fallen.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            Shape("Trail work sign", PrimitiveType.Cube, new Vector3(-30, 0.7f, -2.4f), new Vector3(1.1f, 0.8f, 0.15f), gold);
            for (int x = -56; x < 54; x += 4) { BuildTree(x, -41); BuildTree(x, 68); }
            for (int z = -36; z < 67; z += 5)
            {
                if (z > WorldLayout.RiverSouth - 2 && z < WorldLayout.RiverNorth + 2) continue;
                BuildTree(-60, z); BuildTree(56, z);
            }
            // Decorations avoid the walking lanes and resource/cache positions.
            for (int x = -55; x < -33; x += 6)
                for (int z = -31; z < 16; z += 9)
                    if (FarFromValleyTargets(x, z)) BuildTree(x, z);
            for (int x = -48; x < 50; x += 12)
                if (FarFromValleyTargets(x, 63)) BuildTree(x, 63);

            Material blue = Colored(new Color(0.35f, 0.73f, 0.75f));
            foreach (ValleySite site in ExpansionRules.Supplies)
            {
                GameObject root = Group(site.Name); root.transform.position = new Vector3(site.X, 0, site.Z);
                Shape("Supply marker", PrimitiveType.Cylinder, new Vector3(0, 0.06f, 0), new Vector3(2, 0.05f, 2), blue, root.transform);
                Shape("Supply crate", PrimitiveType.Cube, new Vector3(0, 0.5f, 0), new Vector3(1.1f, 0.8f, 0.8f), timber, root.transform);
                Shape("Metal crate band", PrimitiveType.Cube, new Vector3(0, 0.5f, -0.42f), new Vector3(0.23f, 0.8f, 0.08f), cream, root.transform);
                supplyViews.Add(root);
            }
            foreach (ValleySite site in ExpansionRules.Landmarks)
            {
                GameObject root = Group(site.Name); root.transform.position = new Vector3(site.X, 0, site.Z);
                Shape("Memory post", PrimitiveType.Cube, new Vector3(0, 0.7f, 0), new Vector3(0.16f, 1.4f, 0.16f), timber, root.transform);
                Shape("Memory plaque", PrimitiveType.Cube, new Vector3(0, 1.2f, 0), new Vector3(1.0f, 0.6f, 0.14f), cream, root.transform);
                landmarkViews.Add(root);
            }
            foreach (HouseView house in houses)
            {
                if (house.Definition == null) house.Definition = WorldLayout.FindBuilding(house.Id);
                BuildLamp(house.Definition.DoorX + 1.8f, house.Definition.DoorZ);
            }
            foreach (float x in new float[] { -26, -12, 2, 16, 30, 46 }) BuildLamp(x, -2.7f);
            BuildLamp(WorldLayout.BridgeX - 2.5f, WorldLayout.BridgeApproachZ);
            BuildLamp(14, 25); BuildLamp(-30, 48); BuildLamp(44, 48);
            BuildingDefinition power = WorldLayout.FindBuilding("station");
            Shape("Unpowered circuit panel", PrimitiveType.Cube, new Vector3(power.X + 2.3f, 1, power.DoorZ), new Vector3(0.7f, 1.6f, 0.45f), slate);
            circuitOn = Shape("Powered circuit indicator", PrimitiveType.Cube, new Vector3(power.X + 2.3f, 1.25f, power.DoorZ - 0.25f), new Vector3(0.5f, 0.3f, 0.08f), gold);
            // The cabin's original trail hint remains available on a posted note.
            HouseView cabin = houses.Find(h => h.Id == "forester");
            Shape("Forester's trail note", PrimitiveType.Cube, new Vector3(-2.4f,.87f,-2.4f),
                new Vector3(.8f,.65f,.12f), cream, cabin.Restored.transform);
        }

        private void ValleyRoad(string name, float x, float z, float width, float length)
        { Shape("Valley trail - " + name, PrimitiveType.Cube, new Vector3(x, -0.02f, z), new Vector3(width, 0.07f, length), roadMaterial); }

        private void RailSleeper(float x, float z)
        { Shape("Rail sleeper", PrimitiveType.Cube, new Vector3(x, 0.08f, z), new Vector3(1.9f, 0.1f, 0.3f), timber); }

        private bool FarFromValleyTargets(float x, float z)
        {
            foreach (ResourcePoint point in WorldLayout.Resources)
                if (Mathf.Abs(x - point.X) < 2.7f && Mathf.Abs(z - point.Z) < 3.8f) return false;
            foreach (ValleySite site in ExpansionRules.Supplies)
                if (Mathf.Abs(x - site.X) < 3 && Mathf.Abs(z - site.Z) < 4) return false;
            foreach (ValleySite site in ExpansionRules.Landmarks)
                if (Mathf.Abs(x - site.X) < 3 && Mathf.Abs(z - site.Z) < 4) return false;
            return true;
        }

        private void BuildLamp(float x, float z)
        {
            Shape("Street lamp post", PrimitiveType.Cube, new Vector3(x, 1.15f, z), new Vector3(0.14f, 2.3f, 0.14f), timber);
            Shape("Lamp shade", PrimitiveType.Cube, new Vector3(x, 2.45f, z), new Vector3(0.65f, 0.12f, 0.65f), slate);
            GameObject glow = Group("Warm light after power restoration");
            Shape("Amber lamp", PrimitiveType.Cube, new Vector3(x, 2.22f, z), new Vector3(0.33f, 0.34f, 0.33f), gold, glow.transform);
            valleyLamps.Add(glow);
        }

        private void RefreshValleyExpansion()
        {
            SaveData s = saves.State;
            if (observedSession != s)
            {
                observedSession = s; recentActionAt = -100f; previousTimingPosition = StatePosition();
                mapOpen = false;
            }
            if (forestBarrier != null) forestBarrier.SetActive(!s.forestTrailCleared);
            for (int i = 0; i < supplyViews.Count; i++) supplyViews[i].SetActive(!ExpansionRules.Has(s, ExpansionRules.Supplies[i].Id));
            foreach (GameObject lamp in valleyLamps) lamp.SetActive(s.powerRestored);
            if (circuitOn != null) circuitOn.SetActive(s.powerRestored);
        }

        private void ConsiderValleyTargets(ref Target target, ref float best)
        {
            if (!saves.State.forestTrailCleared)
                PickValleyTarget(ref target, ref best, ExpansionRules.TrailX, ExpansionRules.TrailZ,
                    "trail", "", "[E] Clear forest trail (" + saves.State.wood + " / 6 wood; cabin required)");
            foreach (ValleySite site in ExpansionRules.Supplies)
                if (!ExpansionRules.Has(saves.State, site.Id))
                    PickValleyTarget(ref target, ref best, site.X, site.Z, "supply", site.Id, "[E] Recover " + site.Name);
            foreach (ValleySite site in ExpansionRules.Landmarks)
                if (!saves.State.inspectedLandmarkIds.Contains(site.Id))
                    PickValleyTarget(ref target, ref best, site.X, site.Z, "landmark", site.Id, "[E] Explore " + site.Name + " (+5 Honor)");
            BuildingDefinition power = WorldLayout.FindBuilding("station");
            PickValleyTarget(ref target, ref best, power.X + 2.3f, power.DoorZ, "power", "",
                saves.State.powerRestored ? "Town electricity restored." : "[E] Connect circuit (3 parts + 8 wood; station/pump/workshop repaired)");
            if (ExpansionRules.Repaired(saves.State, "forester"))
            {
                BuildingDefinition cabin = WorldLayout.FindBuilding("forester");
                PickValleyTarget(ref target, ref best, cabin.X - 2.4f, cabin.Z - 2.4f,
                    "trailNote", "", "[E] Read the forester's trail note");
            }
        }

        private void PickValleyTarget(ref Target target, ref float best, float x, float z, string kind, string id, string prompt)
        {
            float distance = Distance(x, z);
            if (distance >= best) return;
            best = distance; target = new Target { Kind = kind, Id = id, Prompt = prompt };
        }

        private ValleyObjective NeedWood(string task, float x, float z, int cost)
        {
            if (saves.State.wood >= cost) return new ValleyObjective(task + "  |  " + cost + " wood", x, z);
            float nearest = float.MaxValue; ResourcePoint chosen = new ResourcePoint(x, z);
            foreach (int id in RemainingWood())
            {
                ResourcePoint p = WorldLayout.Resources[id];
                if ((!saves.State.bridgeRepaired && p.Z > WorldLayout.RiverNorth)
                    || !WorldLayout.IsWalkable(p.X, p.Z, saves.State)) continue;
                float d = Distance(p.X, p.Z);
                if (d < nearest) { nearest = d; chosen = p; }
            }
            return new ValleyObjective("Gather wood: " + task + "  (" + saves.State.wood + "/" + cost + ")", chosen.X, chosen.Z);
        }

        private IEnumerable<int> RemainingWood()
        {
            for (int i = 0; i < WorldLayout.Resources.Length; i++)
                if (!saves.State.collectedWoodIds.Contains(i)) yield return i;
        }

        private ValleyObjective RepairGoal(string id)
        {
            BuildingDefinition h = WorldLayout.FindBuilding(id);
            return NeedWood("Repair " + h.Name, h.DoorX, h.DoorZ, h.WoodCost);
        }

        private ValleyObjective CurrentValleyObjective()
        {
            SaveData s = saves.State;
            if (!ExpansionRules.Repaired(s, "miner")) return RepairGoal("miner");
            if (!ExpansionRules.Repaired(s, "store")) return RepairGoal("store");
            if (!ExpansionRules.Repaired(s, "forester")) return RepairGoal("forester");
            if (!s.forestTrailCleared) return NeedWood("Clear the western forest trail", ExpansionRules.TrailX, ExpansionRules.TrailZ, 6);
            if (!ExpansionRules.Has(s, "tools")) return new ValleyObjective("Recover the tool chest in the western forest", -51, 8);
            if (!ExpansionRules.Repaired(s, "depot")) return RepairGoal("depot");
            if (!s.bridgeRepaired) return NeedWood("Repair the northeast bridge", WorldLayout.BridgeX, WorldLayout.BridgeApproachZ, GameRules.BridgeWoodCost);
            if (s.minecartRounds < 1) return new ValleyObjective("Meet the miner: finish one Lucky Minecart round for his supply map", WorldLayout.MineX, WorldLayout.MineDoorZ);
            if (!ExpansionRules.Repaired(s, "pump")) return RepairGoal("pump");
            if (ExpansionRules.Parts(s) < 3)
            {
                ValleySite next = null; float nearest = float.MaxValue;
                for (int i = 1; i < ExpansionRules.Supplies.Length; i++)
                {
                    ValleySite site = ExpansionRules.Supplies[i];
                    float distance = Distance(site.X, site.Z);
                    if (!ExpansionRules.Has(s, site.Id) && distance < nearest) { nearest = distance; next = site; }
                }
                return new ValleyObjective("Recover electrical parts (" + ExpansionRules.Parts(s) + "/3): " + next.Name, next.X, next.Z);
            }
            if (!ExpansionRules.Repaired(s, "station")) return RepairGoal("station");
            if (!ExpansionRules.Repaired(s, "workshop")) return RepairGoal("workshop");
            BuildingDefinition station = WorldLayout.FindBuilding("station");
            if (!s.powerRestored) return NeedWood("Connect the circuit beside the North Power Station", station.X + 2.3f, station.DoorZ, 8);
            foreach (BuildingDefinition h in WorldLayout.Buildings)
                if (h.CanRepair && !ExpansionRules.Repaired(s, h.Id)) return RepairGoal(h.Id);
            return new ValleyObjective("CHAPTER ONE RESTORED! Explore 3 town memories or replay Lucky Minecart.", 0, -1);
        }

        private string ValleyRegion()
        {
            float x = saves.State.playerX, z = saves.State.playerZ;
            if (z > 40) return "NORTH RIDGE";
            if (z > WorldLayout.RiverNorth) return "OLD MINE / NORTH BANK";
            if (x < -32) return "WESTERN FOREST";
            if (x < -23) return "FORESTER'S TRAIL";
            if (z < -20) return "SOUTH HOMES / GARDENS";
            if (x > 25) return "EAST RAILWAY YARD";
            return "MAIN STREET";
        }

        private void UpdateActivePlayTime()
        {
            if (saves == null) return;
            Vector3 currentPosition = StatePosition();
            float moved = Vector3.Distance(currentPosition, previousTimingPosition);
            previousTimingPosition = currentPosition;
            if (openingActive || menuOpen || mapOpen || pendingAction != null) return;
            bool moving = !minecartOpen && moved > 0.0001f && moved < 1f;
            // Count meaningful movement and brief action time. Menus, intro and prolonged idle time are excluded.
            if (moving || Time.unscaledTime - recentActionAt < 1.5f) saves.RecordActiveTime(Time.unscaledDeltaTime);
        }

        private string PlayTime()
        {
            int seconds = Mathf.FloorToInt(saves.State.activePlaySeconds);
            return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        private void DrawValleyHud()
        {
            Panel(new Rect(20, 140, 330, 86), new Color(0.07f, 0.13f, 0.15f, 0.90f));
            GUI.Label(new Rect(36, 147, 300, 25), ValleyRegion(), headingStyle);
            GUI.Label(new Rect(36, 176, 300, 44), "Parts " + ExpansionRules.Parts(saves.State) + "/3  |  Power "
                + (saves.State.powerRestored ? "ON" : "OFF") + "\nActive play " + PlayTime() + "   |   Tasks / map: N", smallStyle);
        }

        private void DrawValleyLabels()
        {
            if (!saves.State.forestTrailCleared) WorldLabel(new Vector3(-30, 2, -1), "WESTERN TRAIL / 6 WOOD");
            foreach (ValleySite site in ExpansionRules.Supplies)
                if (!ExpansionRules.Has(saves.State, site.Id)) WorldLabel(new Vector3(site.X, 1.8f, site.Z), site.Name);
            foreach (ValleySite site in ExpansionRules.Landmarks)
                if (!saves.State.inspectedLandmarkIds.Contains(site.Id)) WorldLabel(new Vector3(site.X, 2, site.Z), "MEMORY: " + site.Name);
            BuildingDefinition h = WorldLayout.FindBuilding("station");
            WorldLabel(new Vector3(h.X + 2.3f, 2, h.DoorZ), saves.State.powerRestored ? "CIRCUIT ON" : "CIRCUIT PANEL");
        }

        private void DrawValleyMapSites(Rect map, bool expanded)
        {
            foreach (ValleySite site in ExpansionRules.Supplies)
            {
                if (ExpansionRules.Has(saves.State, site.Id)) continue;
                Vector2 p = MiniPoint(map, site.X, site.Z);
                Panel(new Rect(p.x - 3, p.y - 3, 6, 6), new Color(0.35f, 0.80f, 0.95f));
            }
            if (expanded)
            {
                foreach (ValleySite site in ExpansionRules.Landmarks)
                {
                    if (saves.State.inspectedLandmarkIds.Contains(site.Id)) continue;
                    Vector2 p = MiniPoint(map, site.X, site.Z);
                    Panel(new Rect(p.x - 2, p.y - 2, 4, 4), Color.white);
                }
                string[] labels = { "Forest", "Main St.", "Gardens", "Rail yard", "North ridge" };
                float[] xs = { -49, -7, 8, 32, -8 }, zs = { -19, -5, -37, 7, 63 };
                for (int i = 0; i < labels.Length; i++)
                {
                    Vector2 p = MiniPoint(map, xs[i], zs[i]);
                    GUI.Label(new Rect(p.x - 22, p.y - 12, 95, 25), labels[i], smallStyle);
                }
            }
        }

        private void DrawValleyJournal()
        {
            SaveData s = saves.State;
            Panel(new Rect(25, 47, 340, 590), new Color(0.07f, 0.13f, 0.15f, 0.98f));
            GUI.Label(new Rect(43, 63, 300, 34), "RESTORE THE VALLEY", headingStyle);
            string[] labels = { "Old Miner's House", "General Store", "Forester's Cabin", "Clear western trail", "Recover forester's tools", "Railway Depot", "Repair the bridge", "Miner's map / one cart round", "River Pump House", "Recover 3 electrical parts", "North Power Station", "Workshop House", "Restore town electricity", "All 9 buildings restored" };
            bool[] done = { ExpansionRules.Repaired(s,"miner"), ExpansionRules.Repaired(s,"store"), ExpansionRules.Repaired(s,"forester"), s.forestTrailCleared, ExpansionRules.Has(s,"tools"), ExpansionRules.Repaired(s,"depot"), s.bridgeRepaired, s.minecartRounds > 0, ExpansionRules.Repaired(s,"pump"), ExpansionRules.Parts(s) == 3, ExpansionRules.Repaired(s,"station"), ExpansionRules.Repaired(s,"workshop"), s.powerRestored, s.repairedBuildingIds.Count == GameRules.RepairableHouseCount };
            for (int i = 0; i < labels.Length; i++)
                GUI.Label(new Rect(43, 108 + i * 29, 305, 28), (done[i] ? "[x] " : "[  ] ") + labels[i], textStyle);
            GUI.Label(new Rect(43, 536, 300, 84), "Optional town memories: " + s.inspectedLandmarkIds.Count + "/3\nActive play: " + PlayTime() + "\nProgress can be saved from Menu [M].", smallStyle);
            Panel(new Rect(915, 47, 340, 326), new Color(0.07f, 0.13f, 0.15f, 0.98f));
            GUI.Label(new Rect(933, 63, 300, 30), "NEXT OBJECTIVE", headingStyle);
            GUI.Label(new Rect(933, 109, 300, 116), CurrentValleyObjective().Text, textStyle);
            DrawResidentDirectory();
            GUI.Label(new Rect(933, 231, 300, 126), "Teal outline: next destination\nGold dots: uncollected wood\nBlue squares: tools / parts\nOrange: damaged buildings\nGreen: repaired buildings\nWhite square: your position", smallStyle);
        }
    }
}
