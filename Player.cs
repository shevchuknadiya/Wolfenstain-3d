using System;
using System.Windows.Forms;
using Wolfenstain3DUpdated.Engine;

namespace Wolfenstain3DUpdated.GameObjects
{
    public class Player
    {
        private const double MoveSpeed = 0.06;
        private const double RotationSpeed = 0.045;

        public Player(double x, double y, double angle)
        {
            X = x;
            Y = y;
            Angle = angle;
            Health = 100;
            Ammo = 24;
            Score = 0;
        }

        public double X { get; private set; }
        public double Y { get; private set; }
        public double Angle { get; private set; }
        public int Health { get; private set; }
        public int Ammo { get; private set; }
        public int Score { get; private set; }
        public bool IsDead => Health <= 0;

        public void Update(InputController input, Map map)
        {
            if (IsDead)
            {
                return;
            }

            if (input.IsPressed(Keys.A))
            {
                Angle -= RotationSpeed;
            }

            if (input.IsPressed(Keys.D))
            {
                Angle += RotationSpeed;
            }

            double moveX = 0;
            double moveY = 0;

            if (input.IsPressed(Keys.W))
            {
                moveX += Math.Cos(Angle) * MoveSpeed;
                moveY += Math.Sin(Angle) * MoveSpeed;
            }

            if (input.IsPressed(Keys.S))
            {
                moveX -= Math.Cos(Angle) * MoveSpeed;
                moveY -= Math.Sin(Angle) * MoveSpeed;
            }

            if (input.IsPressed(Keys.Q))
            {
                moveX += Math.Sin(Angle) * MoveSpeed;
                moveY -= Math.Cos(Angle) * MoveSpeed;
            }

            if (input.IsPressed(Keys.E))
            {
                moveX -= Math.Sin(Angle) * MoveSpeed;
                moveY += Math.Cos(Angle) * MoveSpeed;
            }

            TryMove(map, X + moveX, Y + moveY);
        }

        public void Reset(double x, double y, double angle)
        {
            X = x;
            Y = y;
            Angle = angle;
        }

        public bool TrySpendAmmo()
        {
            if (Ammo <= 0)
            {
                return false;
            }

            Ammo--;
            return true;
        }

        public void AddAmmo(int amount)
        {
            Ammo += amount;
            if (Ammo > 99)
            {
                Ammo = 99;
            }
        }

        public void Heal(int amount)
        {
            Health += amount;
            if (Health > 100)
            {
                Health = 100;
            }
        }

        public void AddScore(int amount)
        {
            Score += amount;
        }

        public void TakeDamage(int amount)
        {
            Health -= amount;
            if (Health < 0)
            {
                Health = 0;
            }
        }

        private void TryMove(Map map, double nextX, double nextY)
        {
            if (!map.IsWall(nextX, Y))
            {
                X = nextX;
            }

            if (!map.IsWall(X, nextY))
            {
                Y = nextY;
            }
        }
    }
}
