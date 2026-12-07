using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private readonly TownNpcSession conversation = new TownNpcSession();
        private readonly SpriteRenderer[] townspeople = new SpriteRenderer[TownDialogue.People.Length];
        private readonly Sprite[,] residentFrames = new Sprite[TownDialogue.People.Length, 2];
        private Texture2D residentsAtlas;
        private GameObject shopInterior, shopSeedPacket, gardenGrowth;
        private Vector3 shopCenter;
        private Vector2 shopWalk;
        private static readonly Color ResidentInk = new Color(0.08f, 0.14f, 0.15f);
        private static readonly Color ResidentPin = new Color(0.90f, 0.60f, 0.93f);
        private static readonly Color[] ResidentColors =
        {
            new Color(.47f,.81f,.84f), new Color(.94f,.63f,.49f), new Color(.93f,.77f,.45f),
            new Color(.68f,.84f,.54f), new Color(.69f,.67f,.91f)
        };

        private void BuildTownspeople()
        {
            BuildStoreInterior();
            BuildBeanRow();
            residentsAtlas = Resources.Load<Texture2D>("MiningTownNPC/Townspeople");
            Transform group = Group("Townspeople").transform;
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                int column = (int)person.Id;
                GameObject actor = Group(person.Name + " - " + person.Role, group);
                SpriteRenderer sprite = actor.AddComponent<SpriteRenderer>();
                townspeople[column] = sprite;
                if (residentsAtlas == null)
                {
                    Shape("Coat", PrimitiveType.Capsule, new Vector3(0,.7f,0), new Vector3(.55f,.56f,.55f),
                        Colored(ResidentColors[column]), actor.transform);
                    Shape("Head", PrimitiveType.Sphere, new Vector3(0,1.43f,0), Vector3.one * .46f, cream, actor.transform);
                    continue;
                }
                actor.transform.rotation = sceneCamera.transform.rotation;
                for (int frame = 0; frame < 2; frame++)
                {
                    // UV coordinates start at the bottom. The top atlas row is the open-eyed pose.
                    residentFrames[column, frame] = Sprite.Create(residentsAtlas,
                        new Rect(column * 32, (1 - frame) * 32, 32, 32), new Vector2(.5f, .035f),
                        18f, 0, SpriteMeshType.FullRect);
                }
                sprite.sprite = residentFrames[column, 0];
            }
        }

        private void BuildStoreInterior()
        {
            // Keep indoor movement local. The saved position always stays at the outdoor entrance.
            shopCenter = new Vector3(WorldLayout.MaxX + 48, 0, WorldLayout.MinZ - 32);
            shopInterior = Group("General Store - interior");
            Transform room = shopInterior.transform;
            room.position = shopCenter;
            Material boards = Colored(new Color(.42f,.27f,.20f));
            Material lightBoards = Colored(new Color(.53f,.35f,.25f));
            for (int i = 0; i < 11; i++)
                Shape("Floorboard", PrimitiveType.Cube, new Vector3(-4f + i * .8f, -.08f, 0),
                    new Vector3(.79f,.16f,7.2f), i % 3 == 0 ? boards : lightBoards, room);
            Shape("Back wall", PrimitiveType.Cube, new Vector3(0,1.1f,3.55f), new Vector3(8.8f,2.2f,.22f), timber, room);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Side wall", PrimitiveType.Cube, new Vector3(side * 4.34f,.48f,0), new Vector3(.18f,.96f,7.2f), boards, room);
                Shape("Shelf", PrimitiveType.Cube, new Vector3(side * 2.65f,1.22f,3.08f), new Vector3(2.4f,.16f,.65f), lightBoards, room);
                for (int i = 0; i < 4; i++)
                    Shape("Seed jar", PrimitiveType.Cylinder, new Vector3(side * 2.65f - .7f + i * .45f,1.52f,3.0f),
                        new Vector3(.25f,.24f,.25f), i % 2 == 0 ? cream : foliage, room);
            }
            Shape("Shop counter", PrimitiveType.Cube, new Vector3(0,.48f,1.35f), new Vector3(7.3f,.96f,.7f), boards, room);
            Shape("Countertop", PrimitiveType.Cube, new Vector3(0,1.01f,1.35f), new Vector3(7.5f,.12f,.88f), lightBoards, room);
            Shape("Mara's ledger", PrimitiveType.Cube, new Vector3(-1.7f,1.10f,1.23f), new Vector3(.6f,.08f,.39f), cream, room);
            shopSeedPacket = Group("Last packet of runner beans", room);
            shopSeedPacket.transform.localPosition = new Vector3(1.52f,1.11f,1.15f);
            Shape("Folded seed envelope", PrimitiveType.Cube, Vector3.zero, new Vector3(.49f,.08f,.36f), cream, shopSeedPacket.transform);
            Shape("Green paper band", PrimitiveType.Cube, new Vector3(0,.048f,0), new Vector3(.14f,.025f,.36f), foliage, shopSeedPacket.transform);
            Shape("Door mat", PrimitiveType.Cube, new Vector3(0,.04f,-2.9f), new Vector3(1.95f,.08f,.84f), foliage, room);
            shopInterior.SetActive(false);
        }

        private void BuildBeanRow()
        {
            Transform plot = Group("Community bean row").transform;
            plot.position = new Vector3(12.5f,0,-33);
            Material soil = Colored(new Color(.30f,.22f,.16f));
            Shape("Prepared soil", PrimitiveType.Cube, new Vector3(0,.06f,0), new Vector3(2.1f,.1f,4), soil, plot);
            gardenGrowth = Group("Planted bean vines", plot);
            Material leaf = Colored(new Color(.42f,.65f,.31f));
            for (int i = 0; i < 4; i++)
            {
                float z = -1.45f + i * .94f;
                Shape("Bean pole", PrimitiveType.Cube, new Vector3(0,.50f,z), new Vector3(.09f,1,.09f), timber, plot);
                Shape("Young vine", PrimitiveType.Cylinder, new Vector3(.08f,.32f,z), new Vector3(.12f,.30f,.12f), foliage, gardenGrowth.transform);
                Shape("Bean leaves", PrimitiveType.Sphere, new Vector3(.1f,.51f,z), new Vector3(.63f,.24f,.35f), leaf, gardenGrowth.transform);
            }
        }

        private static Vector3 BesideDoor(string id, float right, float outward)
        {
            BuildingDefinition h = WorldLayout.FindBuilding(id);
            Vector2 normal = new Vector2(h.DoorX - h.X, h.DoorZ - h.Z).normalized;
            return new Vector3(h.DoorX - normal.y * right + normal.x * outward, .08f,
                h.DoorZ + normal.x * right + normal.y * outward);
        }

        private Vector3 OutdoorSpot(Townsperson person)
        {
            switch (person)
            {
                case Townsperson.Cal: return new Vector3(WorldLayout.BridgeX + 2.25f, .08f, WorldLayout.BridgeApproachZ - 1);
                case Townsperson.Mara: return BesideDoor("store", -2.3f, .6f);
                case Townsperson.Eli: return new Vector3(WorldLayout.MineX - 2, .08f, WorldLayout.MineDoorZ - .4f);
                case Townsperson.Nora:
                    if (saves.State.gardenPromised && !conversation.NoraStillAtHouse) return new Vector3(13.3f,.08f,-30);
                    return BesideDoor("miner", -2.4f, 1.65f);
                default: return BesideDoor("station", -2.6f, 1.2f);
            }
        }

        private bool MaraIsInside { get { return ExpansionRules.Repaired(saves.State, "store"); } }
        private void RefreshTownspeople()
        {
            if (gardenGrowth == null) return;
            gardenGrowth.SetActive(saves.State.beansPlanted);
            shopInterior.SetActive(conversation.InStore);
            shopSeedPacket.SetActive(!saves.State.beanSeedsPurchased);
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                bool atCounter = person.Id == Townsperson.Mara && MaraIsInside;
                var actor = townspeople[(int)person.Id];
                actor.transform.position = atCounter ? shopCenter + new Vector3(0,.08f,2.47f) : OutdoorSpot(person.Id);
                actor.gameObject.SetActive(atCounter ? conversation.InStore : !conversation.InStore);
            }
        }

        private void AnimateTownspeople()
        {
            if (residentsAtlas == null) return;
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                int col = (int)person.Id;
                int frame = (Time.unscaledTime + col * .53f) % 3.7f < .17f ? 1 : 0;
                townspeople[col].sprite = residentFrames[col, frame];
            }
        }

        private void ConsiderTownspeople(ref Target target, ref float best)
        {
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                if (person.Id == Townsperson.Mara && MaraIsInside) continue;
                if (person.Id == Townsperson.Eli && !saves.State.bridgeRepaired) continue;
                Vector3 spot = OutdoorSpot(person.Id);
                float distance = Distance(spot.x, spot.z);
                if (distance >= best) continue;
                best = distance;
                target = new Target { Kind = "npc", Person = person.Id, Prompt = "[E] Talk to " + person.Name + "  /  " + person.Role };
            }
        }

        private void TalkTo(Townsperson id)
        {
            if (conversation.StartTalking(id, saves.State)) recentActionAt = Time.unscaledTime;
        }

        private bool ApplyNpcAction(TownAction action)
        {
            switch (action)
            {
                case TownAction.RepairBridge: return RepairBridgeWithCue();
                case TownAction.ReopenStore: return RepairBuildingWithCue("store");
                case TownAction.RestorePower: return RestorePowerWithCue();
                default: return saves.ChangeTown(action);
            }
        }

        private void SelectReply(int index)
        {
            bool wasInside = conversation.InStore;
            if (!conversation.Choose(index, saves.State, ApplyNpcAction)) return;
            recentActionAt = Time.unscaledTime;
            if (conversation.Mode == NpcMode.PlayingMinecart) OpenMinecart();
            ApplyNpcLocation(wasInside);
        }

        private void ApplyNpcLocation(bool wasInside)
        {
            if (conversation.InStore != wasInside)
            {
                if (conversation.InStore)
                {
                    shopWalk = new Vector2(0, -1.9f);
                    player.position = shopCenter + new Vector3(shopWalk.x, 1, shopWalk.y);
                    sceneCamera.orthographicSize = 5.25f;
                    sceneCamera.transform.position = shopCenter + CameraOffset;
                }
                else
                {
                    player.position = StatePosition();
                    sceneCamera.orthographicSize = gameplayCameraSize;
                    SnapCamera();
                }
            }
            RefreshTownspeople();
        }

        private void BackFromNpc()
        {
            bool wasInside = conversation.InStore;
            conversation.BackOut(saves.State);
            ApplyNpcLocation(wasInside);
        }

        private bool NearCounter { get { return shopWalk.y >= -.1f && Mathf.Abs(shopWalk.x) < 2.2f; } }
        private bool NearShopDoor { get { return shopWalk.y <= -1.85f && Mathf.Abs(shopWalk.x) < 1.35f; } }

        private void UseStore()
        {
            if (NearCounter) TalkTo(Townsperson.Mara);
            else if (NearShopDoor) BackFromNpc();
        }

        private bool HandleNpcInput()
        {
            if (conversation.Mode == NpcMode.Exploring) return false;
            if (PrototypeInput.SkipCutscenePressed()) { BackFromNpc(); return true; }
            if (conversation.Talking)
            {
                int choice = PrototypeInput.ReplyPressed();
                if (choice >= 0) SelectReply(choice);
            }
            else if (conversation.Mode == NpcMode.InsideStore)
            {
                Vector2 move = PrototypeInput.Movement();
                float step = 4.2f * Mathf.Min(Time.deltaTime, .05f);
                shopWalk.x = Mathf.Clamp(shopWalk.x + move.x * step, -3.8f, 3.8f);
                shopWalk.y = Mathf.Clamp(shopWalk.y + move.y * step, -2.95f, .55f);
                player.position = shopCenter + new Vector3(shopWalk.x, 1, shopWalk.y);
                if (move.sqrMagnitude > 0) recentActionAt = Time.unscaledTime;
                if (PrototypeInput.InteractPressed()) UseStore();
            }
            return true;
        }

        private void DrawNpcDialogue()
        {
            TownspersonProfile person = TownDialogue.Profile(conversation.Speaker);
            DialoguePage page = conversation.Page;
            Color accent = ResidentColors[(int)person.Id];
            Panel(new Rect(24,355,1232,346), ResidentInk);
            Panel(new Rect(24,355,1232,4), accent);
            Panel(new Rect(48,391,146,157), new Color(.14f,.23f,.23f));
            if (residentsAtlas != null)
            {
                float width = 1f / TownDialogue.People.Length;
                GUI.DrawTextureWithTexCoords(new Rect(55,399,132,142), residentsAtlas,
                    new Rect((int)person.Id * width, .5f, width, .5f));
            }
            GUI.Label(new Rect(216,389,485,27), person.Role.ToUpperInvariant(), smallStyle);
            GUI.Label(new Rect(216,420,485,45), person.Name, titleStyle);
            GUI.Label(new Rect(216,477,495,150), TownNpcRules.Format(page.Speech, saves.State), textStyle);
            string reasonLine = "";
            for (int i = 0; i < page.Choices.Length; i++)
            {
                DialogueChoice choice = page.Choices[i];
                string reason;
                GUI.enabled = TownNpcRules.CanChoose(choice.Action, saves.State, out reason);
                if (!GUI.enabled && reasonLine.Length == 0) reasonLine = reason;
                bool clicked = Button(new Rect(751,389 + i * 49,476,42),
                    (i + 1) + "   " + TownNpcRules.Format(choice.Label, saves.State));
                GUI.enabled = true;
                if (clicked) { SelectReply(i); return; }
            }
            GUI.Label(new Rect(751,591,476,54), reasonLine, smallStyle);
            string bag = saves.State.beanSeedsPurchased && !saves.State.beansPlanted ? "    Bean seeds x1" : "";
            GUI.Label(new Rect(48,648,678,30), "BAG    Wood " + saves.State.wood + bag + "       Honor " + saves.State.honor, smallStyle);
            GUI.Label(new Rect(751,648,476,30), "Click a reply or press its number.    Esc to leave.", smallStyle);
        }

        private void DrawStore()
        {
            Panel(new Rect(32,28,370,82), ResidentInk);
            GUI.Label(new Rect(50,39,345,35), "Mara's General Store", titleStyle);
            GUI.Label(new Rect(50,78,342,23), "South district     /     Wood " + saves.State.wood, smallStyle);
            WorldLabel(townspeople[(int)Townsperson.Mara].transform.position + sceneCamera.transform.up * 1.95f, "MARA  /  COUNTER");
            Panel(new Rect(32,616,1216,74), ResidentInk);
            string prompt = NearCounter ? "[E] Talk to Mara at the counter" : NearShopDoor
                ? "[E] Step outside" : "Walk up to the counter to speak to Mara.";
            GUI.Label(new Rect(53,633,655,42), prompt, headingStyle);
            if (NearCounter || NearShopDoor)
                if (Button(new Rect(739,631,205,42), "Interact [E]")) { UseStore(); return; }
            if (Button(new Rect(969,631,255,42), "Back outside [Esc]")) BackFromNpc();
        }

        private void DrawResidentPins(Rect map, bool expanded)
        {
            foreach (TownspersonProfile person in TownDialogue.People)
            {
                Vector3 spot = OutdoorSpot(person.Id);
                if (person.Id == Townsperson.Mara && MaraIsInside) spot = BesideDoor("store",0,0);
                Vector2 p = MiniPoint(map, spot.x, spot.z);
                float size = expanded ? 8 : 5;
                Panel(new Rect(p.x - size / 2, p.y - size / 2, size, size), ResidentPin);
                if (expanded) GUI.Label(new Rect(p.x + 5,p.y - 11,42,25), person.Name.Substring(0,1), smallStyle);
            }
        }

        private void DrawResidentDirectory()
        {
            Panel(new Rect(915,386,340,251), ResidentInk);
            GUI.Label(new Rect(933,396,306,30), "TOWNSPEOPLE", headingStyle);
            string nora = saves.State.gardenPromised ? "south garden" : "old miner's house";
            string mara = MaraIsInside ? "inside the General Store" : "storefront";
            GUI.Label(new Rect(933,432,310,113), "C   Cal  /  south bridge approach\nM   Mara  /  " + mara
                + "\nE   Eli  /  boarded mine\nN   Nora  /  " + nora + "\nI   Inez  /  North Power Station", textStyle);
            GUI.Label(new Rect(933,550,305,78), "Garden: " + TownNpcRules.GardenTask(saves.State)
                + "\nTown vote: " + (saves.State.electedMayor ? "elected mayor" : saves.State.honor + " / " + TownNpcRules.ElectionHonor + " Honor"), smallStyle);
        }
    }
}
