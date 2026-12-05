using System;

namespace Technolithic
{
    // A sprite, or a horizontal strip of equal frames played in a loop
    public class TooltipPicture : TooltipBlock
    {
        public MyTexture Texture { get; }
        public int FrameCount { get; }
        public float FramesPerSecond { get; }

        public int FrameWidth => Texture.Width / FrameCount;
        public int FrameHeight => Texture.Height;

        private MyTexture[] frames;

        public TooltipPicture(MyTexture texture, int frameCount = 1, float framesPerSecond = 0)
        {
            if (frameCount < 1)
                throw new ArgumentOutOfRangeException(nameof(frameCount), frameCount, "A picture has at least one frame");

            Texture = texture ?? throw new ArgumentNullException(nameof(texture));
            FrameCount = frameCount;
            FramesPerSecond = framesPerSecond;
        }

        public MyTexture GetFrame(double shownSeconds)
        {
            if (FrameCount == 1)
                return Texture;

            if (frames == null)
            {
                frames = new MyTexture[FrameCount];

                for (int i = 0; i < FrameCount; i++)
                    frames[i] = Texture.GetSubtexture(i * FrameWidth, 0, FrameWidth, FrameHeight);
            }

            return frames[GetFrameIndex(FrameCount, FramesPerSecond, shownSeconds)];
        }

        public static int GetFrameIndex(int frameCount, float framesPerSecond, double shownSeconds)
        {
            if (frameCount <= 1 || framesPerSecond <= 0 || shownSeconds <= 0)
                return 0;

            return (int)(shownSeconds * framesPerSecond) % frameCount;
        }
    }
}
