using System;
using System.Linq;
using Engine;
using Game;
using HarmonyLib;

namespace ExSurvival
{
    public class ExLoader : ModLoader
    {
        public override void __ModInitialize() => new Harmony("exsurvival").PatchAll(typeof(ExLoader).Assembly);
    }

    [HarmonyPatch(typeof(ComponentMiner), nameof(ComponentMiner.Interact), new[] { typeof(TerrainRaycastResult) })]
    public static class InteractPatch
    {
        static bool Prefix(ComponentMiner __instance, TerrainRaycastResult __0, ref bool __result)
        {
            if (!Ex.Use(__instance, __0)) return true;
            __result = true;
            return false;
        }
    }

    // Barrel/crucible contents live in the block's data, so they save with the world.
    public enum Fill { Empty = 0, Compost = 1, /* 1..8 = compost level */ Water = 9, Witch = 10, Lava = 11, Cobble = 12 }

    public static class Ex
    {
        static readonly System.Random R = new System.Random();

        public static Block Find(string type) =>
            BlocksManager.Blocks.FirstOrDefault(b => b != null && b.GetType().Name == type);

        static string Name(int value) => BlocksManager.Blocks[Terrain.ExtractContents(value)].GetType().Name;

        static int Value(string type)
        {
            Block b = Find(type);
            return b == null ? 0 : Terrain.MakeBlockValue(b.BlockIndex);
        }

        public static bool Use(ComponentMiner miner, TerrainRaycastResult hit)
        {
            var terrain = miner.Project.FindSubsystem<SubsystemTerrain>(true);
            var inv = miner.Inventory;
            if (inv == null) return false;
            int x = hit.CellFace.X, y = hit.CellFace.Y, z = hit.CellFace.Z;
            int cell = terrain.Terrain.GetCellValue(x, y, z);
            string target = Name(cell);
            int slot = inv.ActiveSlotIndex;
            string held = inv.GetSlotCount(slot) > 0 ? Name(inv.GetSlotValue(slot)) : "";

            if (held == "HammerBlock")
            {
                string next =
                    target is "GraniteBlock" or "BasaltBlock" or "LimestoneBlock" or "SandstoneBlock" ? "CobblestoneBlock" :
                    target == "CobblestoneBlock" ? "GravelBlock" :
                    target == "GravelBlock" ? "SandBlock" :
                    target == "SandBlock" ? "DustBlock" : null;
                if (next == null) return false;
                terrain.ChangeCell(x, y, z, Value(next));
                return true;
            }
            if (target == "SieveBlock") return Sieve(miner, held, new Vector3(x + 0.5f, y + 1.2f, z + 0.5f));
            if (target is "WoodBarrelBlock" or "StoneBarrelBlock") return Barrel(miner, terrain, x, y, z, cell, held);
            if (target is "CrucibleBlock" or "WoodCrucibleBlock") return Crucible(miner, terrain, x, y, z, cell, held);
            return false;
        }

        static void Drop(ComponentMiner miner, Vector3 p, string type, float chance)
        {
            int v = Value(type);
            if (v != 0 && R.NextDouble() < chance)
                miner.Project.FindSubsystem<SubsystemPickables>(true).AddPickable(v, 1, p, null, null);
        }

        static bool Sieve(ComponentMiner miner, string held, Vector3 p)
        {
            switch (held)
            {
                case "GravelBlock":
                    Drop(miner, p, "IronOreChunkBlock", 0.12f);
                    Drop(miner, p, "CopperOreChunkBlock", 0.12f);
                    Drop(miner, p, "CoalChunkBlock", 0.15f);
                    Drop(miner, p, "GermaniumOreChunkBlock", 0.06f);
                    Drop(miner, p, "DiamondChunkBlock", 0.01f);
                    break;
                case "SandBlock":
                    Drop(miner, p, "SaltpeterChunkBlock", 0.10f);
                    Drop(miner, p, "CactusBlock", 0.03f);
                    break;
                case "DirtBlock":
                    Drop(miner, p, "SeedsBlock", 0.20f);
                    Drop(miner, p, "SaplingBlock", 0.08f);
                    Drop(miner, p, "StoneChunkBlock", 0.40f);
                    break;
                case "DustBlock":
                    Drop(miner, p, "SulphurChunkBlock", 0.10f);
                    Drop(miner, p, "SaltpeterChunkBlock", 0.10f);
                    break;
                default: return false;
            }
            miner.Inventory.RemoveSlotItems(miner.Inventory.ActiveSlotIndex, 1);
            return true;
        }

        // Swaps one held item for another (e.g. empty bucket -> full bucket).
        static void Swap(ComponentMiner miner, string type)
        {
            var inv = miner.Inventory;
            int slot = inv.ActiveSlotIndex;
            inv.RemoveSlotItems(slot, 1);
            if (inv.GetSlotCount(slot) == 0) inv.AddSlotItems(slot, Value(type), 1);
            else miner.Project.FindSubsystem<SubsystemPickables>(true)
                .AddPickable(Value(type), 1, miner.ComponentCreature.ComponentBody.Position + Vector3.UnitY, null, null);
        }

        static void Set(SubsystemTerrain t, int x, int y, int z, int cell, Fill f) =>
            t.ChangeCell(x, y, z, Terrain.ReplaceData(cell, (int)f));

        static void Say(ComponentMiner miner, string text) =>
            miner.ComponentPlayer?.ComponentGui.DisplaySmallMessage(text, Color.White, false, false);

        static bool Compostable(string n) =>
            new[] { "Leaves", "Sapling", "Flower", "TallGrass", "Seeds", "Rotten", "Pumpkin", "Cactus", "Ivy" }
                .Any(k => n.Contains(k));

        static bool SnowAround(SubsystemTerrain t, int x, int y, int z)
        {
            bool Snow(int dx, int dz) => Name(t.Terrain.GetCellValue(x + dx, y, z + dz)).Contains("Snow");
            return Snow(1, 0) && Snow(-1, 0) && Snow(0, 1) && Snow(0, -1);
        }

        static bool Barrel(ComponentMiner miner, SubsystemTerrain t, int x, int y, int z, int cell, string held)
        {
            var f = (Fill)Terrain.ExtractData(cell);
            var above = new Vector3(x + 0.5f, y + 1.2f, z + 0.5f);
            bool stone = Name(cell) == "StoneBarrelBlock";
            int level = (int)f;

            if (level < 8 && Compostable(held))
            {
                miner.Inventory.RemoveSlotItems(miner.Inventory.ActiveSlotIndex, 1);
                Set(t, x, y, z, cell, (Fill)(level + 1));
                Say(miner, $"Compost {level + 1}/8");
            }
            else if (level == 8) { Drop(miner, above, "DirtBlock", 1); Set(t, x, y, z, cell, Fill.Empty); }
            else if (f == Fill.Empty && held == "WaterBucketBlock") { Swap(miner, "EmptyBucketBlock"); Set(t, x, y, z, cell, Fill.Water); }
            else if (f == Fill.Empty && held == "MagmaBucketBlock" && stone) { Swap(miner, "EmptyBucketBlock"); Set(t, x, y, z, cell, Fill.Lava); }
            else if (f == Fill.Water && held == "MagmaBucketBlock") { Swap(miner, "EmptyBucketBlock"); Drop(miner, above, "ObsidianBlock", 1); Set(t, x, y, z, cell, Fill.Empty); }
            else if (f == Fill.Lava && held == "WaterBucketBlock") { Swap(miner, "EmptyBucketBlock"); Drop(miner, above, "CobblestoneBlock", 1); Set(t, x, y, z, cell, Fill.Empty); }
            else if (f == Fill.Water && held == "EmptyBucketBlock") { Swap(miner, "WaterBucketBlock"); Set(t, x, y, z, cell, Fill.Empty); }
            else if (f == Fill.Lava && held == "EmptyBucketBlock") { Swap(miner, "MagmaBucketBlock"); Set(t, x, y, z, cell, Fill.Empty); }
            else if (f == Fill.Water && SnowAround(t, x, y, z)) { Set(t, x, y, z, cell, Fill.Witch); Say(miner, "The water turned into Witch Water"); }
            else if (f == Fill.Witch && held == "SandBlock")
            {   // Ex Nihilo style: witch water changes things dipped in it
                miner.Inventory.RemoveSlotItems(miner.Inventory.ActiveSlotIndex, 1);
                Drop(miner, above, "DirtBlock", 1); Set(t, x, y, z, cell, Fill.Empty);
            }
            else Say(miner, level is >= 1 and <= 7 ? $"Compost {level}/8" : f.ToString());
            return true;
        }

        static bool Crucible(ComponentMiner miner, SubsystemTerrain t, int x, int y, int z, int cell, string held)
        {
            var f = (Fill)Terrain.ExtractData(cell);
            bool wood = Name(cell) == "WoodCrucibleBlock";

            if (f == Fill.Empty && wood && (held.Contains("Leaves") || held.Contains("Sapling")))
            {
                miner.Inventory.RemoveSlotItems(miner.Inventory.ActiveSlotIndex, 1);
                Set(t, x, y, z, cell, Fill.Water);
            }
            else if (f == Fill.Empty && !wood && held == "CobblestoneBlock")
            {
                miner.Inventory.RemoveSlotItems(miner.Inventory.ActiveSlotIndex, 1);
                Set(t, x, y, z, cell, Fill.Cobble);
            }
            else if (f == Fill.Cobble)
            {
                string below = Name(t.Terrain.GetCellValue(x, y - 1, z));
                if (below is "FireBlock" or "MagmaBlock" or "CampfireBlock" or "TorchBlock") Set(t, x, y, z, cell, Fill.Lava);
                else Say(miner, "Needs heat underneath (fire, campfire, torch or magma)");
            }
            else if (f == Fill.Water && held == "EmptyBucketBlock") { Swap(miner, "WaterBucketBlock"); Set(t, x, y, z, cell, Fill.Empty); }
            else if (f == Fill.Lava && held == "EmptyBucketBlock") { Swap(miner, "MagmaBucketBlock"); Set(t, x, y, z, cell, Fill.Empty); }
            else Say(miner, f.ToString());
            return true;
        }
    }
}
