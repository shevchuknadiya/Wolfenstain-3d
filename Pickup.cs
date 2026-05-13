namespace Wolfenstain3DUpdated.GameObjects
{
    public enum PickupType
    {
        Ammo,
        Food,
        Treasure
    }

    public class Pickup : SpriteEntity
    {
        public Pickup(double x, double y, PickupType type) : base(x, y)
        {
            Type = type;
        }

        public PickupType Type { get; }
    }
}
