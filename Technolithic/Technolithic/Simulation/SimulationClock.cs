using System;
using System.Diagnostics;

namespace Technolithic
{
    // Runs the simulation in fixed ticks of 1/60 game second. The game speed is the number of ticks per frame, pause is none.
    // Ticks that don't fit into the frame budget are dropped: a slow computer plays slower instead of stuttering.
    public class SimulationClock
    {
        public const int TicksPerSecond = 60;
        public const float TickSeconds = 1f / TicksPerSecond;

        public const double FrameMilliseconds = 1000.0 / TicksPerSecond;
        // Left free in every frame, so that presenting it doesn't miss the screen refresh.
        public const double FrameReserveMilliseconds = 2;
        public const double TurboBudgetMilliseconds = 100;

        private readonly Func<double> getMilliseconds;

        // Autotests only: as many ticks as fit into the turbo budget, the game draws a few frames per second.
        public bool Turbo { get; set; }

        // Ticks don't run past this one, so an autotest stops exactly at the tick it waits for.
        public long? TickLimit { get; set; }

        // How long a frame may get at x2 and faster: down to 30 FPS the game keeps more of its speed on a slow computer.
        public double FastFrameMilliseconds { get; set; } = 1000.0 / 30;

        public long TotalTicks { get; private set; }
        public double TotalTickMilliseconds { get; private set; }
        public double AverageTickMilliseconds { get; private set; }

        public int RequestedTicks { get; private set; }
        public int RunTicks { get; private set; }

        public float FrameSeconds => RunTicks * TickSeconds;

        public SimulationClock() : this(CreateStopwatchTime())
        {
        }

        public SimulationClock(Func<double> getMilliseconds)
        {
            this.getMilliseconds = getMilliseconds;
        }

        // otherWorkMilliseconds: the frame's work besides the ticks, done before them and expected after them (the draw).
        // The first tick always runs. runTick returns false to end the frame after that tick.
        public void RunFrame(int gameSpeed, double otherWorkMilliseconds, Func<bool> runTick)
        {
            RequestedTicks = GetRequestedTicks(gameSpeed);
            RunTicks = 0;

            double frame = gameSpeed > 1 ? FastFrameMilliseconds : FrameMilliseconds;
            double budget = Turbo ? TurboBudgetMilliseconds : frame - FrameReserveMilliseconds - otherWorkMilliseconds;
            double frameStart = getMilliseconds();
            double lastTick = 0;

            while (RunTicks < RequestedTicks)
            {
                if (RunTicks > 0 && getMilliseconds() - frameStart + lastTick > budget)
                    break;

                double tickStart = getMilliseconds();
                bool keepRunning = runTick();
                lastTick = getMilliseconds() - tickStart;

                RunTicks++;
                TotalTicks++;
                TotalTickMilliseconds += lastTick;
                AverageTickMilliseconds = TotalTicks == 1 ? lastTick : AverageTickMilliseconds * 0.95 + lastTick * 0.05;

                if (keepRunning == false)
                    break;
            }
        }

        private int GetRequestedTicks(int gameSpeed)
        {
            if (gameSpeed <= 0)
                return 0;

            long ticks = Turbo ? int.MaxValue : gameSpeed;

            if (TickLimit is long limit)
                ticks = Math.Clamp(limit - TotalTicks, 0, ticks);

            return (int)ticks;
        }

        private static Func<double> CreateStopwatchTime()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            return () => stopwatch.Elapsed.TotalMilliseconds;
        }
    }
}
