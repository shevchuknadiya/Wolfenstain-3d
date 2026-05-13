using System;
using Wolfenstain3DUpdated.GameObjects;

namespace Wolfenstain3DUpdated.Engine
{
    public class Raycaster
    {
        private const double StepSize = 0.02;
        private const double MaxDistance = 20.0;

        public RayHit Cast(Map map, Player player, double rayAngle)
        {
            double sin = Math.Sin(rayAngle);
            double cos = Math.Cos(rayAngle);
            double distance = 0;

            while (distance < MaxDistance)
            {
                double testX = player.X + cos * distance;
                double testY = player.Y + sin * distance;

                int wallType = map.GetCell((int)testX, (int)testY);
                if (wallType > 0 && wallType != 7)
                {
                    double textureOffset = GetTextureOffset(testX, testY);
                    return new RayHit(distance, wallType, textureOffset);
                }

                distance += StepSize;
            }

            return new RayHit(MaxDistance, 0, 0);
        }

        private double GetTextureOffset(double x, double y)
        {
            double xFraction = x - Math.Floor(x);
            double yFraction = y - Math.Floor(y);
            bool verticalSide = xFraction < StepSize * 2 || xFraction > 1 - StepSize * 2;
            return verticalSide ? yFraction : xFraction;
        }
    }

    public class RayHit
    {
        public RayHit(double distance, int wallType, double textureOffset)
        {
            Distance = distance;
            WallType = wallType;
            TextureOffset = textureOffset;
        }

        public double Distance { get; }
        public int WallType { get; }
        public double TextureOffset { get; }
    }
}
