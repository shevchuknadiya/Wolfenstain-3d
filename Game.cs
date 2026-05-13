using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Wolfenstain3DUpdated.GameObjects;

namespace Wolfenstain3DUpdated.Engine
{
    public class Game
    {
        private readonly Renderer renderer;
        private readonly Map map;
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Pickup> pickups = new List<Pickup>();
        private string message = "Move through the rooms. Space opens doors. Ctrl or F shoots.";
        private int messageTimer = 180;
        private int shotFlashTimer;

        public Game(int screenWidth, int screenHeight)
        {
            Input = new InputController();
            map = new Map();
            Player = new Player(map.StartX, map.StartY, map.StartAngle);
            renderer = new Renderer(screenWidth, screenHeight, new Raycaster());
            LoadActorsForLevel();
        }

        public InputController Input { get; }
        public Player Player { get; }
        public IEnumerable<Enemy> Enemies => enemies;
        public IEnumerable<Pickup> Pickups => pickups;
        public int CurrentLevel => map.CurrentLevel;
        public string Message => messageTimer > 0 ? message : string.Empty;
        public bool ShotFlash => shotFlashTimer > 0;

        public void Update()
        {
            if (Player.IsDead)
            {
                message = "You died. Restart the program to try again.";
                messageTimer = 999999;
                return;
            }

            Player.Update(Input, map);
            map.CloseOpenDoorsExcept((int)Player.X, (int)Player.Y);
            UpdateEnemies();
            CollectPickups();
            HandleActions();
            HandleExit();

            if (messageTimer > 0)
            {
                messageTimer--;
            }

            if (shotFlashTimer > 0)
            {
                shotFlashTimer--;
            }
        }

        public void Draw(Graphics graphics)
        {
            renderer.Draw(graphics, map, Player, enemies, pickups, CurrentLevel, Message, ShotFlash);
        }

        private void UpdateEnemies()
        {
            foreach (Enemy enemy in enemies)
            {
                enemy.Update(map, Player);
            }
        }

        private void CollectPickups()
        {
            foreach (Pickup pickup in pickups)
            {
                if (!pickup.IsActive || pickup.DistanceTo(Player) > 0.55)
                {
                    continue;
                }

                switch (pickup.Type)
                {
                    case PickupType.Ammo:
                        Player.AddAmmo(10);
                        ShowMessage("Ammo +10");
                        break;
                    case PickupType.Food:
                        Player.Heal(20);
                        ShowMessage("Food +20 health");
                        break;
                    case PickupType.Treasure:
                        Player.AddScore(500);
                        ShowMessage("Treasure +500");
                        break;
                }

                pickup.Remove();
            }
        }

        private void HandleActions()
        {
            if (Input.ConsumePress(Keys.ControlKey) || Input.ConsumePress(Keys.F))
            {
                Shoot();
            }

            if (Input.ConsumePress(Keys.Space))
            {
                TryInteract();
            }
        }

        private void Shoot()
        {
            if (!Player.TrySpendAmmo())
            {
                ShowMessage("No ammo");
                return;
            }

            shotFlashTimer = 5;
            Enemy target = null;
            double bestDistance = 5.5;

            foreach (Enemy enemy in enemies)
            {
                if (!enemy.IsActive)
                {
                    continue;
                }

                double dx = enemy.X - Player.X;
                double dy = enemy.Y - Player.Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                double angleToEnemy = Math.Atan2(dy, dx);
                double angleDelta = NormalizeAngle(angleToEnemy - Player.Angle);

                if (Math.Abs(angleDelta) < 0.16 && distance < bestDistance && HasLineOfSight(enemy.X, enemy.Y))
                {
                    target = enemy;
                    bestDistance = distance;
                }
            }

            if (target == null)
            {
                ShowMessage("Miss");
                return;
            }

            target.TakeDamage(35);
            if (!target.IsActive)
            {
                Player.AddScore(target.ScoreValue);
                ShowMessage("Soldier defeated +" + target.ScoreValue);
            }
            else
            {
                ShowMessage("Hit");
            }
        }

        private void TryInteract()
        {
            int targetX = (int)(Player.X + Math.Cos(Player.Angle) * 0.9);
            int targetY = (int)(Player.Y + Math.Sin(Player.Angle) * 0.9);

            if (map.TryOpenSecret(targetX, targetY))
            {
                ShowMessage("Hidden wall slides open");
                return;
            }

            if (map.TryOpenDoor(targetX, targetY))
            {
                ShowMessage("Door opened");
                return;
            }

            if (map.IsExit(targetX, targetY))
            {
                GoToNextLevel();
                return;
            }

            ShowMessage("Nothing here");
        }

        private void HandleExit()
        {
            int x = (int)Player.X;
            int y = (int)Player.Y;
            if (map.IsExit(x, y))
            {
                GoToNextLevel();
            }
        }

        private void GoToNextLevel()
        {
            int nextLevel = map.CurrentLevel == 1 ? 2 : 1;
            map.LoadLevel(nextLevel);
            Player.Reset(map.StartX, map.StartY, map.StartAngle);
            LoadActorsForLevel();
            ShowMessage(nextLevel == 1 ? "Back to floor 1" : "Floor 2");
        }

        private void LoadActorsForLevel()
        {
            enemies.Clear();
            pickups.Clear();

            if (map.CurrentLevel == 1)
            {
                enemies.Add(new Enemy(17.5, 7.5));
                enemies.Add(new Enemy(3.5, 12.5));
                enemies.Add(new Enemy(10.5, 12.5));
                pickups.Add(new Pickup(16.5, 2.5, PickupType.Ammo));
                pickups.Add(new Pickup(3.5, 7.5, PickupType.Food));
                pickups.Add(new Pickup(10.5, 7.5, PickupType.Treasure));
                pickups.Add(new Pickup(17.5, 12.5, PickupType.Treasure));
            }
            else
            {
                enemies.Add(new Enemy(10.5, 2.5));
                enemies.Add(new Enemy(17.5, 7.5));
                enemies.Add(new Enemy(3.5, 12.5));
                enemies.Add(new Enemy(10.5, 12.5));
                pickups.Add(new Pickup(17.5, 2.5, PickupType.Ammo));
                pickups.Add(new Pickup(3.5, 7.5, PickupType.Food));
                pickups.Add(new Pickup(10.5, 7.5, PickupType.Treasure));
                pickups.Add(new Pickup(17.5, 12.5, PickupType.Treasure));
            }
        }

        private bool HasLineOfSight(double targetX, double targetY)
        {
            double dx = targetX - Player.X;
            double dy = targetY - Player.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            double steps = distance / 0.08;

            for (int i = 1; i < steps; i++)
            {
                double t = i / steps;
                double x = Player.X + dx * t;
                double y = Player.Y + dy * t;
                if (map.IsWall(x, y))
                {
                    return false;
                }
            }

            return true;
        }

        private double NormalizeAngle(double angle)
        {
            while (angle > Math.PI)
            {
                angle -= Math.PI * 2;
            }

            while (angle < -Math.PI)
            {
                angle += Math.PI * 2;
            }

            return angle;
        }

        private void ShowMessage(string text)
        {
            message = text;
            messageTimer = 130;
        }
    }
}
