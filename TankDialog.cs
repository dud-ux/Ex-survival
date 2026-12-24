using Engine;
using Game;

namespace ExSurvival
{
    // Top slot: tap to use the item you are holding. Right: the tank. Bottom slot: tap to take the full bucket.
    public class TankDialog : Dialog
    {
        const float TankHeight = 240;
        readonly ComponentMiner miner;
        readonly SubsystemTerrain terrain;
        readonly int x, y, z, contents;
        readonly CanvasWidget panel;
        readonly BlockIconWidget inputIcon, outputIcon;
        readonly ClickableWidget input, output;
        readonly RectangleWidget liquid;
        readonly LabelWidget status;
        readonly BevelledButtonWidget close;

        public TankDialog(ComponentMiner miner, SubsystemTerrain terrain, int x, int y, int z)
        {
            this.miner = miner;
            this.terrain = terrain;
            this.x = x; this.y = y; this.z = z;
            contents = Terrain.ExtractContents(terrain.Terrain.GetCellValue(x, y, z));

            panel = new CanvasWidget
            {
                Size = new Vector2(360, 400),
                HorizontalAlignment = WidgetAlignment.Center,
                VerticalAlignment = WidgetAlignment.Center
            };
            Children.Add(panel);
            panel.Children.Add(new RectangleWidget { Size = new Vector2(360, 400), FillColor = new Color(40, 40, 40, 235), OutlineColor = Color.White });

            (inputIcon, input) = AddSlot(new Vector2(50, 30));
            Add(new LabelWidget { Text = "v" }, new Vector2(92, 140));
            (outputIcon, output) = AddSlot(new Vector2(50, 174));

            Add(new RectangleWidget { Size = new Vector2(64, TankHeight), FillColor = Color.White, OutlineColor = Color.Black }, new Vector2(250, 30));
            liquid = new RectangleWidget { OutlineColor = Color.Black };
            panel.Children.Add(liquid);

            status = new LabelWidget();
            Add(status, new Vector2(20, 290));
            close = new BevelledButtonWidget { Text = "Close", Size = new Vector2(160, 60) };
            Add(close, new Vector2(100, 325));
        }

        void Add(Widget widget, Vector2 position)
        {
            panel.Children.Add(widget);
            panel.SetWidgetPosition(widget, position);
        }

        (BlockIconWidget, ClickableWidget) AddSlot(Vector2 position)
        {
            var slot = new CanvasWidget { Size = new Vector2(100, 100) };
            var icon = new BlockIconWidget { Size = new Vector2(100, 100) };
            var click = new ClickableWidget();
            slot.Children.Add(new RectangleWidget { Size = new Vector2(100, 100), FillColor = new Color(120, 120, 120), OutlineColor = Color.White });
            slot.Children.Add(icon);
            slot.Children.Add(click);
            Add(slot, position);
            return (icon, click);
        }

        public override void Update()
        {
            // Close if the block was broken or the player pressed back.
            if (close.IsClicked || Input.Cancel || Terrain.ExtractContents(terrain.Terrain.GetCellValue(x, y, z)) != contents)
            {
                DialogsManager.HideDialog(this);
                return;
            }
            if (input.IsClicked) Ex.Insert(miner, terrain, x, y, z);
            if (output.IsClicked) Ex.TakeOutput(miner, terrain, x, y, z);
            Ex.Heat(terrain, x, y, z);

            var inv = miner.Inventory;
            int slot = inv.ActiveSlotIndex;
            bool holding = inv.GetSlotCount(slot) > 0;
            inputIcon.IsVisible = holding;
            if (holding) inputIcon.Value = inv.GetSlotValue(slot);

            var fill = (Fill)Terrain.ExtractData(terrain.Terrain.GetCellValue(x, y, z));
            outputIcon.IsVisible = fill is Fill.WaterOut or Fill.LavaOut;
            if (outputIcon.IsVisible) outputIcon.Value = Ex.ValueOf(fill == Fill.WaterOut ? "WaterBucketBlock" : "MagmaBucketBlock");

            int level = (int)fill;
            float amount = level is >= 1 and <= 8 ? level / 8f : fill is Fill.Water or Fill.Witch or Fill.Lava or Fill.Cobble ? 1 : 0;
            liquid.IsVisible = amount > 0;
            liquid.Size = new Vector2(64, TankHeight * amount);
            liquid.FillColor =
                fill == Fill.Water ? new Color(50, 100, 220) :
                fill == Fill.Witch ? new Color(130, 50, 170) :
                fill == Fill.Lava ? new Color(230, 100, 20) :
                fill == Fill.Cobble ? new Color(130, 130, 130) : new Color(110, 80, 40);
            panel.SetWidgetPosition(liquid, new Vector2(250, 30 + TankHeight * (1 - amount)));

            status.Text =
                fill is Fill.WaterOut or Fill.LavaOut ? "Tap the bottom slot to take the bucket" :
                level == 8 ? "Compost ready: tap the top slot" :
                level >= 1 && level <= 7 ? $"Compost {level}/8" :
                fill == Fill.Cobble ? "Needs heat underneath" :
                fill == Fill.Empty ? "Empty: tap the top slot to add" : $"{fill}: tap with a bucket";
        }
    }
}
