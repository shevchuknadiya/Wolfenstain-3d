namespace Wolfenstain3DUpdated.GameObjects
{
    public abstract class SpriteEntity
    {
        protected SpriteEntity(double x, double y)
        {
            X = x;
            Y = y;
            IsActive = true;
        }

        public double X { get; protected set; }
        public double Y { get; protected set; }
        public bool IsActive { get; protected set; }

        public double DistanceTo(Player player)
        {
            double dx = X - player.X;
            double dy = Y - player.Y;
            return System.Math.Sqrt(dx * dx + dy * dy);
        }

        public void Remove()
        {
            IsActive = false;
        }
    }
}
