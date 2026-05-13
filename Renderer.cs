using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using Wolfenstain3DUpdated.GameObjects;

namespace Wolfenstain3DUpdated.Engine
{
    public class Renderer
    {
        private readonly int screenWidth;
        private readonly int screenHeight;
        private readonly Raycaster raycaster;
        private readonly double fieldOfView = Math.PI / 3.0;
        private double[] zBuffer;
        private Bitmap doorTexture;
        private Bitmap wallTexture;

        public Renderer(int screenWidth, int screenHeight, Raycaster raycaster)
        {
            this.screenWidth = screenWidth;
            this.screenHeight = screenHeight;
            this.raycaster = raycaster;
            zBuffer = new double[screenWidth];
            doorTexture = LoadTexture("Assets", "blue_stone_door.png");
            wallTexture = LoadTexture("Assets", "gray_block_wall.png");
        }

        public void Draw(
            Graphics graphics,
            Map map,
            Player player,
            IEnumerable<Enemy> enemies,
            IEnumerable<Pickup> pickups,
            int level,
            string message,
            bool shotFlash)
        {
            graphics.Clear(Color.Black);
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            DrawBackground(graphics);
            DrawWalls(graphics, map, player);
            DrawOpenDoors(graphics, map, player);
            DrawCeilingLamps(graphics);
            DrawSprites(graphics, player, enemies, pickups);
            DrawWeapon(graphics, shotFlash);
            DrawHud(graphics, player, level, message);
            DrawMiniMap(graphics, map, player, enemies, pickups);
        }

        private void DrawBackground(Graphics graphics)
        {
            using (Brush ceiling = new SolidBrush(Color.FromArgb(0, 92, 84)))
            using (Brush floor = new SolidBrush(Color.FromArgb(128, 132, 132)))
            {
                graphics.FillRectangle(ceiling, 0, 0, screenWidth, screenHeight / 2);
                graphics.FillRectangle(floor, 0, screenHeight / 2, screenWidth, screenHeight / 2);
            }
        }

        private void DrawWalls(Graphics graphics, Map map, Player player)
        {
            for (int x = 0; x < screenWidth; x++)
            {
                double cameraX = x / (double)screenWidth;
                double rayAngle = player.Angle - fieldOfView / 2 + cameraX * fieldOfView;
                RayHit hit = raycaster.Cast(map, player, rayAngle);

                double correctedDistance = hit.Distance * Math.Cos(rayAngle - player.Angle);
                zBuffer[x] = correctedDistance;

                int wallHeight = (int)(screenHeight / Math.Max(correctedDistance, 0.01));
                int top = screenHeight / 2 - wallHeight / 2;

                if ((hit.WallType == 5 || hit.WallType == 6) && doorTexture != null)
                {
                    DrawDoorColumn(graphics, x, top, wallHeight, hit.TextureOffset, correctedDistance);
                }
                else
                {
                    if (wallTexture != null)
                    {
                        DrawWallTextureColumn(graphics, x, top, wallHeight, hit.TextureOffset, correctedDistance);
                    }
                    else
                    {
                        using (Pen pen = new Pen(GetWallColor(hit.WallType, correctedDistance, x)))
                        {
                            graphics.DrawLine(pen, x, top, x, top + wallHeight);
                        }

                        DrawWallPixelPattern(graphics, x, top, wallHeight, hit.WallType);
                    }
                }
            }
        }

        private void DrawWallTextureColumn(Graphics graphics, int x, int top, int wallHeight, double textureOffset, double distance)
        {
            int textureX = Math.Max(0, Math.Min(wallTexture.Width - 1, (int)(textureOffset * wallTexture.Width)));
            Rectangle source = new Rectangle(textureX, 0, 1, wallTexture.Height);
            Rectangle destination = new Rectangle(x, top, 1, wallHeight);
            graphics.DrawImage(wallTexture, destination, source, GraphicsUnit.Pixel);

            int shade = Math.Max(0, Math.Min(130, (int)(distance * 10)));
            if (shade > 0)
            {
                using (Brush shadow = new SolidBrush(Color.FromArgb(shade, 0, 0, 0)))
                {
                    graphics.FillRectangle(shadow, destination);
                }
            }
        }

        private void DrawDoorColumn(Graphics graphics, int x, int top, int wallHeight, double textureOffset, double distance)
        {
            int textureX = Math.Max(0, Math.Min(doorTexture.Width - 1, (int)(textureOffset * doorTexture.Width)));
            Rectangle source = new Rectangle(textureX, 0, 1, doorTexture.Height);
            Rectangle destination = new Rectangle(x, top, 1, wallHeight);
            graphics.DrawImage(doorTexture, destination, source, GraphicsUnit.Pixel);

            int shade = Math.Max(0, Math.Min(155, (int)(distance * 12)));
            if (shade > 0)
            {
                using (Brush shadow = new SolidBrush(Color.FromArgb(shade, 0, 0, 0)))
                {
                    graphics.FillRectangle(shadow, destination);
                }
            }
        }

        private void DrawOpenDoors(Graphics graphics, Map map, Player player)
        {
            if (doorTexture == null)
            {
                return;
            }

            List<OpenDoorRender> doors = new List<OpenDoorRender>();
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.GetCell(x, y) != 7)
                    {
                        continue;
                    }

                    double centerX = x + 0.5;
                    double centerY = y + 0.5;
                    double dx = centerX - player.X;
                    double dy = centerY - player.Y;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    double angleDelta = NormalizeAngle(Math.Atan2(dy, dx) - player.Angle);

                    if (Math.Abs(angleDelta) > fieldOfView / 2 + 0.25 || distance < 0.25)
                    {
                        continue;
                    }

                    doors.Add(new OpenDoorRender(centerX, centerY, distance, angleDelta));
                }
            }

            doors.Sort((left, right) => right.Distance.CompareTo(left.Distance));

            foreach (OpenDoorRender door in doors)
            {
                DrawOpenDoor(graphics, door);
            }
        }

        private void DrawOpenDoor(Graphics graphics, OpenDoorRender door)
        {
            int centerX = (int)(screenWidth / 2.0 + door.AngleDelta / (fieldOfView / 2.0) * (screenWidth / 2.0));
            int height = (int)(screenHeight / Math.Max(door.Distance, 0.01));
            int width = Math.Max(4, height / 3);
            int left = centerX - width / 2;
            int top = screenHeight / 2 - height / 2;

            int zIndex = Math.Max(0, Math.Min(screenWidth - 1, centerX));
            if (door.Distance > zBuffer[zIndex] + 0.2)
            {
                return;
            }

            Rectangle destination = new Rectangle(left, top, width, height);
            graphics.DrawImage(doorTexture, destination);

            int shade = Math.Max(0, Math.Min(150, (int)(door.Distance * 11)));
            if (shade > 0)
            {
                using (Brush shadow = new SolidBrush(Color.FromArgb(shade, 0, 0, 0)))
                {
                    graphics.FillRectangle(shadow, destination);
                }
            }
        }

        private void DrawWallPixelPattern(Graphics graphics, int x, int top, int wallHeight, int wallType)
        {
            if (wallType == 5)
            {
                if (x % 18 == 0)
                {
                    using (Pen edge = new Pen(Color.FromArgb(25, 115, 125)))
                    {
                        graphics.DrawLine(edge, x, top, x, top + wallHeight);
                    }
                }
                return;
            }

            if (x % 9 == 0)
            {
                using (Pen mortar = new Pen(Color.FromArgb(30, 30, 30)))
                {
                    graphics.DrawLine(mortar, x, top, x, top + wallHeight);
                }
            }

            int brickHeight = Math.Max(5, wallHeight / 8);
            using (Pen mortar = new Pen(Color.FromArgb(38, 38, 38)))
            {
                for (int y = top; y < top + wallHeight; y += brickHeight)
                {
                    graphics.DrawLine(mortar, x, y, x, y);
                }
            }
        }

        private void DrawCeilingLamps(Graphics graphics)
        {
            int lampY = 22;
            int[] lampX = { 78, 160, 242 };

            foreach (int x in lampX)
            {
                using (Brush glow = new SolidBrush(Color.FromArgb(90, 0, 255, 70)))
                using (Brush lamp = new SolidBrush(Color.FromArgb(80, 255, 55)))
                using (Brush white = new SolidBrush(Color.White))
                using (Pen dark = new Pen(Color.FromArgb(0, 80, 20)))
                {
                    graphics.FillEllipse(glow, x - 17, lampY - 4, 34, 13);
                    graphics.FillPie(lamp, x - 12, lampY - 1, 24, 10, 180, 180);
                    graphics.FillRectangle(white, x - 6, lampY + 3, 12, 2);
                    graphics.DrawArc(dark, x - 12, lampY - 1, 24, 10, 180, 180);
                }
            }
        }

        private void DrawSprites(Graphics graphics, Player player, IEnumerable<Enemy> enemies, IEnumerable<Pickup> pickups)
        {
            List<SpriteEntity> sprites = new List<SpriteEntity>();
            foreach (Enemy enemy in enemies)
            {
                if (enemy.IsActive)
                {
                    sprites.Add(enemy);
                }
            }

            foreach (Pickup pickup in pickups)
            {
                if (pickup.IsActive)
                {
                    sprites.Add(pickup);
                }
            }

            sprites.Sort((left, right) => right.DistanceTo(player).CompareTo(left.DistanceTo(player)));

            foreach (SpriteEntity sprite in sprites)
            {
                DrawSprite(graphics, player, sprite);
            }
        }

        private void DrawSprite(Graphics graphics, Player player, SpriteEntity sprite)
        {
            double dx = sprite.X - player.X;
            double dy = sprite.Y - player.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            double angleToSprite = Math.Atan2(dy, dx);
            double angleDelta = NormalizeAngle(angleToSprite - player.Angle);

            if (Math.Abs(angleDelta) > fieldOfView / 2 + 0.25 || distance < 0.2)
            {
                return;
            }

            int spriteCenterX = (int)(screenWidth / 2.0 + angleDelta / (fieldOfView / 2.0) * (screenWidth / 2.0));
            int spriteSize = (int)(screenHeight / distance * 0.75);
            int left = spriteCenterX - spriteSize / 2;
            int top = screenHeight / 2 - spriteSize / 2;

            int zIndex = Math.Max(0, Math.Min(screenWidth - 1, spriteCenterX));
            if (distance > zBuffer[zIndex] + 0.2)
            {
                return;
            }

            if (sprite is Enemy)
            {
                DrawEnemy(graphics, (Enemy)sprite, left, top, spriteSize);
            }
            else
            {
                DrawPickup(graphics, (Pickup)sprite, left, top, spriteSize);
            }
        }

        private void DrawEnemy(Graphics graphics, Enemy enemy, int left, int top, int size)
        {
            int head = Math.Max(5, size / 5);
            int bodyTop = top + head;
            int bodyHeight = size - head;

            using (Brush skin = new SolidBrush(Color.FromArgb(235, 184, 130)))
            using (Brush uniform = new SolidBrush(Color.FromArgb(0, 78, 190)))
            using (Brush dark = new SolidBrush(Color.FromArgb(10, 10, 70)))
            using (Brush weapon = new SolidBrush(Color.FromArgb(80, 80, 80)))
            {
                graphics.FillEllipse(skin, left + size / 3, top, size / 3, head);
                graphics.FillRectangle(uniform, left + size / 4, bodyTop, size / 2, bodyHeight);
                graphics.FillRectangle(dark, left + size / 4, bodyTop + bodyHeight / 3, size / 2, Math.Max(2, size / 12));
                graphics.FillRectangle(dark, left + size / 3, bodyTop + bodyHeight - size / 8, size / 8, size / 8);
                graphics.FillRectangle(dark, left + size / 2, bodyTop + bodyHeight - size / 8, size / 8, size / 8);
                graphics.FillRectangle(weapon, left + size / 8, bodyTop + bodyHeight / 2, size / 3, Math.Max(2, size / 13));
            }
        }

        private void DrawPickup(Graphics graphics, Pickup pickup, int left, int top, int size)
        {
            int drawSize = Math.Max(8, size / 2);
            int x = left + size / 4;
            int y = top + size / 2;

            if (pickup.Type == PickupType.Ammo)
            {
                using (Brush brush = new SolidBrush(Color.FromArgb(235, 218, 50)))
                {
                    graphics.FillRectangle(brush, x, y, drawSize, drawSize / 2);
                }
            }
            else if (pickup.Type == PickupType.Food)
            {
                using (Brush plate = new SolidBrush(Color.WhiteSmoke))
                using (Brush food = new SolidBrush(Color.FromArgb(190, 95, 45)))
                {
                    graphics.FillEllipse(plate, x, y, drawSize, drawSize / 2);
                    graphics.FillEllipse(food, x + drawSize / 4, y - drawSize / 5, drawSize / 2, drawSize / 2);
                }
            }
            else
            if (pickup.Type == PickupType.Treasure)
            {
                using (Brush gold = new SolidBrush(Color.FromArgb(245, 200, 55)))
                using (Pen outline = new Pen(Color.FromArgb(90, 60, 10)))
                {
                    graphics.FillRectangle(gold, x, y, drawSize, drawSize);
                    graphics.DrawRectangle(outline, x, y, drawSize, drawSize);
                }
            }
            else
            {
                using (Brush paper = new SolidBrush(Color.FromArgb(210, 205, 170)))
                using (Pen ink = new Pen(Color.FromArgb(45, 35, 25)))
                {
                    graphics.FillRectangle(paper, x, y, drawSize, drawSize);
                    graphics.DrawLine(ink, x + 3, y + drawSize / 3, x + drawSize - 3, y + drawSize / 3);
                    graphics.DrawLine(ink, x + 3, y + drawSize / 2, x + drawSize - 5, y + drawSize / 2);
                }
            }
        }

        private void DrawWeapon(Graphics graphics, bool shotFlash)
        {
            int centerX = screenWidth / 2;
            int bottom = screenHeight - 30;

            using (Brush weapon = new SolidBrush(Color.FromArgb(165, 165, 165)))
            using (Brush dark = new SolidBrush(Color.FromArgb(55, 55, 55)))
            using (Brush light = new SolidBrush(Color.WhiteSmoke))
            {
                graphics.FillRectangle(dark, centerX - 9, bottom - 48, 18, 48);
                graphics.FillRectangle(weapon, centerX - 6, bottom - 70, 12, 35);
                graphics.FillRectangle(light, centerX - 3, bottom - 67, 6, 20);
                graphics.FillRectangle(weapon, centerX - 14, bottom - 20, 28, 20);
            }

            if (shotFlash)
            {
                using (Brush flash = new SolidBrush(Color.FromArgb(255, 225, 80)))
                {
                    Point[] points =
                    {
                        new Point(centerX, bottom - 112),
                        new Point(centerX - 17, bottom - 82),
                        new Point(centerX + 17, bottom - 82)
                    };
                    graphics.FillPolygon(flash, points);
                }
            }
        }

        private void DrawHud(Graphics graphics, Player player, int level, string message)
        {
            int hudTop = screenHeight - 30;
            using (Brush panel = new SolidBrush(Color.FromArgb(0, 0, 180)))
            using (Brush box = new SolidBrush(Color.FromArgb(0, 0, 130)))
            using (Brush textBrush = new SolidBrush(Color.White))
            using (Brush dangerBrush = new SolidBrush(Color.FromArgb(255, 70, 70)))
            using (Brush face = new SolidBrush(Color.FromArgb(235, 184, 130)))
            using (Brush hair = new SolidBrush(Color.FromArgb(130, 55, 25)))
            using (Font font = new Font("Consolas", 9, FontStyle.Bold))
            {
                graphics.FillRectangle(panel, 0, hudTop, screenWidth, 30);
                graphics.FillRectangle(box, 4, hudTop + 4, 48, 22);
                graphics.FillRectangle(box, 56, hudTop + 4, 58, 22);
                graphics.FillRectangle(box, 118, hudTop + 4, 38, 22);
                graphics.FillRectangle(box, 160, hudTop + 4, 52, 22);
                graphics.FillRectangle(box, 216, hudTop + 4, 42, 22);
                graphics.FillRectangle(box, 262, hudTop + 4, 54, 22);

                graphics.DrawString("FLOOR " + level, font, textBrush, 7, hudTop + 6);
                graphics.DrawString("SCORE", font, textBrush, 59, hudTop + 2);
                graphics.DrawString(player.Score.ToString(), font, textBrush, 76, hudTop + 13);
                graphics.DrawString("LIVES", font, textBrush, 120, hudTop + 2);
                graphics.DrawString("3", font, textBrush, 133, hudTop + 13);

                graphics.FillEllipse(face, 170, hudTop + 5, 22, 22);
                graphics.FillRectangle(hair, 172, hudTop + 4, 18, 6);
                graphics.FillRectangle(dangerBrush, 178, hudTop + 17, 7, 2);

                graphics.DrawString("HEALTH", font, textBrush, 195, hudTop + 2);
                graphics.DrawString(player.Health + "%", font, player.Health < 30 ? dangerBrush : textBrush, 201, hudTop + 13);
                graphics.DrawString("AMMO", font, textBrush, 229, hudTop + 2);
                graphics.DrawString(player.Ammo.ToString(), font, textBrush, 236, hudTop + 13);

                using (Brush gun = new SolidBrush(Color.Black))
                {
                    graphics.FillRectangle(gun, 278, hudTop + 14, 24, 5);
                    graphics.FillRectangle(gun, 296, hudTop + 11, 7, 3);
                }

                if (!string.IsNullOrEmpty(message))
                {
                    graphics.DrawString(message, font, textBrush, 62, 5);
                }
            }
        }

        private Color GetWallColor(int wallType, double distance, int column)
        {
            Color baseColor;
            switch (wallType)
            {
                case 2:
                    baseColor = Color.FromArgb(0, 0, 205);
                    break;
                case 3:
                    baseColor = Color.FromArgb(150, 150, 150);
                    break;
                case 4:
                    baseColor = Color.FromArgb(180, 0, 0);
                    break;
                case 5:
                case 6:
                    baseColor = Color.FromArgb(0, 185, 190);
                    break;
                default:
                    baseColor = Color.FromArgb(190, 0, 0);
                    break;
            }

            double brick = column % 18 < 2 ? 0.55 : 1.0;
            double shade = Math.Max(0.35, 1.08 - distance / 11.0) * brick;
            return Color.FromArgb(
                ClampColor(baseColor.R * shade),
                ClampColor(baseColor.G * shade),
                ClampColor(baseColor.B * shade));
        }

        private int ClampColor(double value)
        {
            return Math.Max(0, Math.Min(255, (int)value));
        }

        private void DrawMiniMap(Graphics graphics, Map map, Player player, IEnumerable<Enemy> enemies, IEnumerable<Pickup> pickups)
        {
            const int cellSize = 4;
            const int offset = 5;

            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    int cell = map.GetCell(x, y);
                    Color color = cell == 0 ? Color.FromArgb(25, 25, 25) : GetMapColor(cell);
                    using (Brush brush = new SolidBrush(color))
                    {
                        graphics.FillRectangle(brush, offset + x * cellSize, offset + y * cellSize, cellSize - 1, cellSize - 1);
                    }
                }
            }

            foreach (Pickup pickup in pickups)
            {
                if (pickup.IsActive)
                {
                    using (Brush brush = new SolidBrush(Color.Gold))
                    {
                        graphics.FillRectangle(brush, offset + (int)(pickup.X * cellSize), offset + (int)(pickup.Y * cellSize), 2, 2);
                    }
                }
            }

            foreach (Enemy enemy in enemies)
            {
                if (enemy.IsActive)
                {
                    using (Brush brush = new SolidBrush(Color.FromArgb(0, 78, 190)))
                    {
                        graphics.FillRectangle(brush, offset + (int)(enemy.X * cellSize), offset + (int)(enemy.Y * cellSize), 2, 2);
                    }
                }
            }

            using (Brush playerBrush = new SolidBrush(Color.Red))
            {
                graphics.FillEllipse(playerBrush, offset + (float)player.X * cellSize - 2, offset + (float)player.Y * cellSize - 2, 4, 4);
            }
        }

        private Color GetMapColor(int cell)
        {
            switch (cell)
            {
                case 4:
                    return Color.FromArgb(90, 90, 120);
                case 5:
                case 6:
                    return Color.FromArgb(0, 150, 156);
                case 7:
                    return Color.FromArgb(0, 95, 100);
                default:
                    return Color.FromArgb(180, 180, 180);
            }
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

        private Bitmap LoadTexture(params string[] pathParts)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine(pathParts));
            if (!File.Exists(path))
            {
                return null;
            }

            using (Bitmap original = new Bitmap(path))
            {
                return new Bitmap(original);
            }
        }

        private struct OpenDoorRender
        {
            public OpenDoorRender(double x, double y, double distance, double angleDelta)
            {
                X = x;
                Y = y;
                Distance = distance;
                AngleDelta = angleDelta;
            }

            public double X;
            public double Y;
            public double Distance;
            public double AngleDelta;
        }
    }
}
