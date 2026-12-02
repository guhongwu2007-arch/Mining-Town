using System;

namespace MiningTown
{
    public sealed class BuildingDefinition
    {
        public readonly string Id, Name;
        public readonly float X, Z;
        public readonly int WoodCost;
        public readonly bool CanRepair;
        public const float Width = 3f, Depth = 2.7f;
        public float DoorX, DoorZ;
        private float rightX = 1, rightZ, forwardX, forwardZ = 1;
        private float halfWidth = Width / 2f + 0.4f, halfDepth = Depth / 2f + 0.4f;

        public void SetFootprint(float rx, float rz, float fx, float fz, float width, float depth)
        {
            rightX = rx; rightZ = rz; forwardX = fx; forwardZ = fz;
            halfWidth = width / 2 + 0.4f; halfDepth = depth / 2 + 0.4f;
            DoorX = X - fx * (depth / 2 + 1.3f);
            DoorZ = Z - fz * (depth / 2 + 1.3f);
        }

        public bool Blocks(float x, float z)
        {
            float dx = x - X, dz = z - Z;
            return Math.Abs(dx * rightX + dz * rightZ) < halfWidth
                && Math.Abs(dx * forwardX + dz * forwardZ) < halfDepth;
        }

        public BuildingDefinition(string id, string name, float x, float z, int cost, bool canRepair = true)
        { Id = id; Name = name; X = x; Z = z; WoodCost = cost; CanRepair = canRepair; SetFootprint(1, 0, 0, 1, Width, Depth); }
    }

    public struct ResourcePoint
    {
        public readonly float X, Z;
        public ResourcePoint(float x, float z) { X = x; Z = z; }
    }

    // One source of truth for map geometry, collision, resource IDs and save validation.
    public static class WorldLayout
    {
        public static float MinX = -58f, MaxX = 54f, MinZ = -40f, MaxZ = 66f;
        public static float RiverSouth = 18f, RiverNorth = 23f;
        public static float BridgeX = 14f, BridgeHalfWidth = 1.5f, BridgeApproachZ = 16.5f;
        public static float MineX = 14f, MineDoorZ = 28f;
        public const int TownResourceCount = 24;

        private static readonly BuildingDefinition[] originalBuildings =
        {
            new BuildingDefinition("miner", "Old Miner's House", 4f, 2.3f, 5),
            new BuildingDefinition("cottage", "West Cottage", -12f, 3f, 6),
            new BuildingDefinition("workshop", "Workshop House", 12f, -8f, 8),
            new BuildingDefinition("lodge", "South Lodge", -11f, -10f, 9),
            new BuildingDefinition("ruins", "Abandoned Ruins", 12f, 12f, 0, false),
            new BuildingDefinition("store", "General Store", -6f, -25f, 10),
            new BuildingDefinition("forester", "Forester's Cabin", -27f, 7f, 8),
            new BuildingDefinition("depot", "Railway Depot", 39f, -10f, 10),
            new BuildingDefinition("pump", "River Pump House", 42f, 36f, 12),
            new BuildingDefinition("station", "North Power Station", -17f, 54f, 14)
        };

        // The first five IDs and positions are preserved from v1.
        private static readonly ResourcePoint[] originalResources =
        {
            new ResourcePoint(-5, -3), new ResourcePoint(-7, 0), new ResourcePoint(-4, 3),
            new ResourcePoint(0, 4.7f), new ResourcePoint(7, -3),
            new ResourcePoint(-18, -14), new ResourcePoint(-18, -6), new ResourcePoint(-20, 2),
            new ResourcePoint(-19, 10), new ResourcePoint(-15, 13), new ResourcePoint(-9, 12),
            new ResourcePoint(-4, 12), new ResourcePoint(1, 11), new ResourcePoint(6, 10),
            new ResourcePoint(17, 6), new ResourcePoint(20, 12), new ResourcePoint(19, -1),
            new ResourcePoint(19, -10), new ResourcePoint(15, -15), new ResourcePoint(7, -14),
            new ResourcePoint(1, -12), new ResourcePoint(-4, -16), new ResourcePoint(-6, -7),
            new ResourcePoint(8, 16),
            new ResourcePoint(-17, 28), new ResourcePoint(-10, 32), new ResourcePoint(-3, 28),
            new ResourcePoint(4, 32), new ResourcePoint(20, 29), new ResourcePoint(8, 26),
            // Append only: IDs 0..29 remain compatible with existing saves.
            new ResourcePoint(-25, -9), new ResourcePoint(-29, -18), new ResourcePoint(-25, 12),
            new ResourcePoint(-29, -3), new ResourcePoint(-38, -4), new ResourcePoint(-45, -10),
            new ResourcePoint(-52, -4), new ResourcePoint(-47, 5), new ResourcePoint(-54, 12),
            new ResourcePoint(-40, 12), new ResourcePoint(-36, -14), new ResourcePoint(-52, -17),
            new ResourcePoint(-20, -25), new ResourcePoint(-13, -30), new ResourcePoint(-4, -33),
            new ResourcePoint(5, -25), new ResourcePoint(12, -31), new ResourcePoint(22, -34),
            new ResourcePoint(28, -23), new ResourcePoint(35, -30), new ResourcePoint(44, -24),
            new ResourcePoint(48, -13), new ResourcePoint(33, -14), new ResourcePoint(29, -5),
            new ResourcePoint(41, 1), new ResourcePoint(48, 10), new ResourcePoint(33, 12),
            new ResourcePoint(-29, 28), new ResourcePoint(-40, 31), new ResourcePoint(-51, 28),
            new ResourcePoint(-48, 40), new ResourcePoint(-35, 47), new ResourcePoint(-25, 40),
            new ResourcePoint(-28, 58), new ResourcePoint(-11, 45), new ResourcePoint(-5, 57),
            new ResourcePoint(6, 48), new ResourcePoint(13, 60), new ResourcePoint(25, 55),
            new ResourcePoint(34, 47), new ResourcePoint(48, 54), new ResourcePoint(45, 62),
            new ResourcePoint(47, 29), new ResourcePoint(30, 31), new ResourcePoint(22, 39),
            new ResourcePoint(-43, 60), new ResourcePoint(29, 64), new ResourcePoint(52, 40)
        };

        public static BuildingDefinition[] Buildings = (BuildingDefinition[])originalBuildings.Clone();
        public static ResourcePoint[] Resources = (ResourcePoint[])originalResources.Clone();
        public static float SpawnX, SpawnZ = -4f;
        public static float MineHalfWidth = 3.7f, MineBack = 36.6f, MineFront = 29.4f;

        public static void ResetLayout()
        {
            Buildings = (BuildingDefinition[])originalBuildings.Clone();
            Resources = (ResourcePoint[])originalResources.Clone();
            MinX = -58; MaxX = 54; MinZ = -40; MaxZ = 66;
            RiverSouth = 18; RiverNorth = 23; BridgeX = 14; BridgeHalfWidth = 1.5f;
            BridgeApproachZ = 16.5f; MineX = 14; MineDoorZ = 28;
            MineHalfWidth = 3.7f; MineBack = 36.6f; MineFront = 29.4f;
            SpawnX = 0; SpawnZ = -4;
        }

        public static BuildingDefinition FindBuilding(string id)
        {
            foreach (BuildingDefinition building in Buildings)
                if (building.Id == id) return building;
            return null;
        }

        public static bool IsWalkable(float x, float z, bool bridgeRepaired)
        {
            if (!Finite(x) || !Finite(z) || x < MinX || x > MaxX || z < MinZ || z > MaxZ)
                return false;
            // The river spans the entire map. The repaired deck is the only crossing.
            if (z >= RiverSouth && z <= RiverNorth
                && (!bridgeRepaired || Math.Abs(x - BridgeX) > BridgeHalfWidth)) return false;
            foreach (BuildingDefinition building in Buildings)
                if (building.Blocks(x, z)) return false;
            // Solid cliff and sealed mine: the repaired bridge does not unlock the entrance.
            if (Math.Abs(x - MineX) < MineHalfWidth && z > MineFront && z < MineBack) return false;
            return true;
        }

        // The deep western forest is opened by clearing the fallen-timber trail.
        public static bool IsWalkable(float x, float z, SaveData state)
        {
            if (x < -32f && z < RiverSouth && !state.forestTrailCleared) return false;
            return IsWalkable(x, z, state.bridgeRepaired);
        }

        public static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }
}
