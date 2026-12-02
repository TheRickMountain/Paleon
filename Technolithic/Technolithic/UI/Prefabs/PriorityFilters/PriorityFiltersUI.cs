using Microsoft.Xna.Framework;
using System;

namespace Technolithic
{
    // What the urgency frame changes: piles, buildings or both
    public class PriorityFiltersUI : MyPanelUI
    {
        public const int Padding = 8;
        public const int TitleHeight = 32;
        public const int RowHeight = 32;
        public const int RowSpacing = 5;

        public PriorityFiltersUI(Scene scene) : base(scene, Localization.GetLocalizedText("urgency"), Color.White)
        {
            string pilesName = Localization.GetLocalizedText("urgency_piles");
            string buildingsName = Localization.GetLocalizedText("urgency_buildings");
            int nameX = MToggleUI.WIDTH + 5;

            Width = Math.Max(Width, nameX + Math.Max(MeasureText(scene, pilesName), MeasureText(scene, buildingsName)) + Padding * 3);

            MNode piles = CreateRow(scene, "Piles", pilesName, PriorityTool.ChangesPiles, 0, nameX);
            MNode buildings = CreateRow(scene, "Buildings", buildingsName, PriorityTool.ChangesBuildings, 1, nameX);

            AddChildNode(piles);
            AddChildNode(buildings);

            Height = Padding + TitleHeight + RowHeight * 2 + RowSpacing + Padding;

            AddComponent(new PriorityFiltersUIScript());
        }

        private static int MeasureText(Scene scene, string text)
        {
            MyText measure = new MyText(scene);
            measure.Text = text;
            return measure.TextWidth;
        }

        private MNode CreateRow(Scene scene, string name, string text, bool isOn, int index, int nameX)
        {
            MNode row = new MNode(scene);
            row.Name = name;
            row.X = Padding;
            row.Y = Padding + TitleHeight + index * (RowHeight + RowSpacing);
            row.Width = Width - Padding * 2;
            row.Height = RowHeight;

            MToggleUI toggle = new MToggleUI(scene, isOn);
            toggle.Name = "Toggle";

            MyText label = new MyText(scene);
            label.Text = text;
            label.X = nameX;
            label.Width = row.Width - nameX;
            label.Height = RowHeight;

            row.AddChildNode(toggle);
            row.AddChildNode(label);

            return row;
        }
    }
}
