using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;

namespace Technolithic
{
    public class MovementSpeedOverlay : TileOverlay
    {
        private const int SlowestSpeedPercent = 30;
        private const int NormalSpeedPercent = 100;

        // Marks the lines that the speed is made of.
        private const string LineMarker = "- ";

        private const string PenaltyColor = "#DB4E4E";
        private const string BonusColor = "#1FD655";

        private static readonly Color FastColor = Color.DeepSkyBlue;

        private readonly World world;

        private readonly List<MovementSpeedLine> lines = new List<MovementSpeedLine>();
        private readonly TooltipText tooltipText = new TooltipText("");
        private readonly Tooltip tooltip;

        public MovementSpeedOverlay(World world)
            : base(world,
                  GameOverlayType.MovementSpeed,
                  ResourceManager.MovementSpeedOverlayIcon,
                  Localization.GetLocalizedText("movement_speed_overlay"))
        {
            this.world = world;

            tooltip = new Tooltip().Add(tooltipText);
        }

        protected override bool TryGetTileColor(Tile tile, out Color color)
        {
            color = GetSpeedColor(tile.MovementSpeedPercent, world.FastestMovementSpeedPercent);
            return tile.IsWalkable;
        }

        public override Tooltip GetTileTooltip(Tile tile)
        {
            if (tile.IsWalkable == false)
                return null;

            int speed = tile.ExplainMovementSpeed(lines);
            tooltipText.Text = FormatTooltip(speed, lines, Localization.GetLocalizedText);

            return tooltip;
        }

        // Red when slow, green at the normal speed, blue at the fastest the game has.
        public static Color GetSpeedColor(int movementSpeedPercent, int fastestSpeedPercent)
        {
            Color color;

            if (movementSpeedPercent > NormalSpeedPercent && fastestSpeedPercent > NormalSpeedPercent)
            {
                float fast = MathHelper.Clamp(
                    (movementSpeedPercent - NormalSpeedPercent) / (float)(fastestSpeedPercent - NormalSpeedPercent), 0, 1);

                color = Color.Lerp(Color.Lime, FastColor, fast);
            }
            else
            {
                float speed = MathHelper.Clamp(
                    (movementSpeedPercent - SlowestSpeedPercent) / (float)(NormalSpeedPercent - SlowestSpeedPercent), 0, 1);

                color = speed < 0.5f
                    ? Color.Lerp(Color.Red, Color.Yellow, speed * 2)
                    : Color.Lerp(Color.Yellow, Color.Lime, (speed - 0.5f) * 2);
            }

            return color * 0.5f;
        }

        // The speed first, then what it is made of; the weather red when it slows down, green when it speeds up.
        public static string FormatTooltip(int speed, IReadOnlyList<MovementSpeedLine> lines, Func<string, string> localize)
        {
            StringBuilder text = new StringBuilder();
            text.Append(localize("movement_speed")).Append(": ").Append(speed).Append('%');

            foreach (MovementSpeedLine line in lines)
            {
                text.Append('\n').Append(LineMarker);

                if (line.IsWeather)
                {
                    text.Append("/c[").Append(line.Percent < 0 ? PenaltyColor : BonusColor).Append(']')
                        .Append(localize(MovementSpeed.GetConditionKey(line.Weather))).Append(": ")
                        .Append(line.Percent > 0 ? "+" : "").Append(line.Percent).Append("%/cd");
                }
                else
                {
                    text.Append(line.SourceName).Append(": ").Append(line.Percent).Append('%');
                }
            }

            return text.ToString();
        }
    }
}
