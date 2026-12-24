using Game;

namespace ExSurvival
{
    // Blocks reuse vanilla textures, so no image files are needed.
    public abstract class ExCube : CubeBlock
    {
        protected ExCube(string name, string craftingId)
        {
            DefaultDisplayName = name;
            DefaultDescription = name + " (ExSurvival)";
            DefaultCategory = "Items";
            CraftingId = craftingId;
        }
        protected abstract string TextureFrom { get; }
        public override void Initialize()
        {
            base.Initialize();
            Block b = Ex.Find(TextureFrom);
            if (b != null) DefaultTextureSlot = b.DefaultTextureSlot;
        }
    }
    public class SieveBlock : ExCube { public static int Index = 880; public SieveBlock() : base("Sieve", "exsieve") { } protected override string TextureFrom => "LadderBlock"; }
    public class WoodBarrelBlock : ExCube { public static int Index = 881; public WoodBarrelBlock() : base("Wooden Barrel", "exbarrel") { } protected override string TextureFrom => "PlanksBlock"; }
    public class StoneBarrelBlock : ExCube { public static int Index = 882; public StoneBarrelBlock() : base("Stone Barrel", "exstonebarrel") { } protected override string TextureFrom => "CobblestoneBlock"; }
    public class CrucibleBlock : ExCube { public static int Index = 883; public CrucibleBlock() : base("Crucible", "excrucible") { } protected override string TextureFrom => "BrickBlock"; }
    public class WoodCrucibleBlock : ExCube { public static int Index = 884; public WoodCrucibleBlock() : base("Wooden Crucible", "exwoodcrucible") { } protected override string TextureFrom => "OakWoodBlock"; }
    public class DustBlock : ExCube { public static int Index = 885; public DustBlock() : base("Dust", "exdust") { } protected override string TextureFrom => "SandBlock"; }

    public class HammerBlock : FlatBlock
    {
        public static int Index = 886;
        public HammerBlock()
        {
            DefaultDisplayName = "Hammer";
            DefaultDescription = "Tap stone with it to crush it.";
            DefaultCategory = "Tools";
            CraftingId = "exhammer";
        }
        public override void Initialize()
        {
            base.Initialize();
            Block b = Ex.Find("StoneAxeBlock") ?? Ex.Find("StickBlock");
            if (b != null) DefaultTextureSlot = b.DefaultTextureSlot;
        }
    }
}
