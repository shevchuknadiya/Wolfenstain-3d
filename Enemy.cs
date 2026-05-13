using Wolfenstain3DUpdated.Engine;

namespace Wolfenstain3DUpdated.GameObjects
{
    public class Enemy : SpriteEntity
    {
        private const int AttackDelay = 65;
        private const double MoveSpeed = 0.018;
        private int attackTimer;

        public Enemy(double x, double y) : base(x, y)
        {
            Health = 60;
        }

        public int Health { get; private set; }
        public int ScoreValue => 100;

        public void Update(Map map, Player player)
        {
            if (!IsActive)
            {
                return;
            }

            double distance = DistanceTo(player);
            if (distance > 7.0)
            {
                return;
            }

            if (distance > 0.9)
            {
                double dx = (player.X - X) / distance;
                double dy = (player.Y - Y) / distance;
                double nextX = X + dx * MoveSpeed;
                double nextY = Y + dy * MoveSpeed;

                if (!map.IsWall(nextX, Y))
                {
                    X = nextX;
                }

                if (!map.IsWall(X, nextY))
                {
                    Y = nextY;
                }
            }
            else
            {
                attackTimer++;
                if (attackTimer >= AttackDelay)
                {
                    player.TakeDamage(8);
                    attackTimer = 0;
                }
            }
        }

        public void TakeDamage(int damage)
        {
            Health -= damage;
            if (Health <= 0)
            {
                Remove();
            }
        }
    }
}
