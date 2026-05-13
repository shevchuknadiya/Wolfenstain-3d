namespace Wolfenstain3DUpdated.Engine
{
    public class Map
    {
        private int[,] cells;

        public Map()
        {
            LoadLevel(1);
        }

        public int CurrentLevel { get; private set; }
        public double StartX { get; private set; }
        public double StartY { get; private set; }
        public double StartAngle { get; private set; }

        public int Width => cells.GetLength(1);
        public int Height => cells.GetLength(0);

        public void LoadLevel(int level)
        {
            CurrentLevel = level;
            string[] template = level == 1 ? LevelOne : LevelTwo;
            cells = new int[template.Length, template[0].Length];

            for (int y = 0; y < template.Length; y++)
            {
                for (int x = 0; x < template[y].Length; x++)
                {
                    char symbol = template[y][x];
                    if (symbol == 'P')
                    {
                        StartX = x + 0.5;
                        StartY = y + 0.5;
                        StartAngle = 0;
                        cells[y, x] = 0;
                    }
                    else
                    {
                        cells[y, x] = ParseCell(symbol);
                    }
                }
            }
        }

        public int GetCell(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
            {
                return 1;
            }

            return cells[y, x];
        }

        public bool IsWall(double x, double y)
        {
            int cell = GetCell((int)x, (int)y);
            return cell > 0 && cell != 7;
        }

        public bool IsExit(int x, int y)
        {
            return GetCell(x, y) == 6;
        }

        public bool TryOpenDoor(int x, int y)
        {
            if (GetCell(x, y) == 5)
            {
                cells[y, x] = 7;
                return true;
            }

            return false;
        }

        public void CloseOpenDoorsExcept(int playerX, int playerY)
        {
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (cells[y, x] == 7 && (x != playerX || y != playerY))
                    {
                        cells[y, x] = 5;
                    }
                }
            }
        }

        public bool TryOpenSecret(int x, int y)
        {
            if (GetCell(x, y) != 4)
            {
                return false;
            }

            cells[y, x] = 0;
            return true;
        }

        private int ParseCell(char symbol)
        {
            switch (symbol)
            {
                case '#':
                    return 1;
                case 'B':
                    return 2;
                case 'S':
                    return 3;
                case '?':
                    return 4;
                case 'D':
                    return 5;
                case 'L':
                    return 6;
                default:
                    return 0;
            }
        }

        private static readonly string[] LevelOne =
        {
            "#####################",
            "#P.....#.....#......#",
            "#......#.....#..A...#",
            "#......D.....D......#",
            "#......#.....#......#",
            "####D###########D####",
            "#......#.....#......#",
            "#..F...#..T..#..M...#",
            "#......D.....D......#",
            "#......#.....#......#",
            "####D###########D####",
            "#......#.....#......#",
            "#..M...#..A..#..T...#",
            "#......D.....D......#",
            "#......#.....#.....L#",
            "#####################"
        };

        private static readonly string[] LevelTwo =
        {
            "#######################",
            "#P.....#......#.......#",
            "#......#..M...#..A....#",
            "#......D......D.......#",
            "#......#......#.......#",
            "####D#############D####",
            "#......#......#.......#",
            "#..F...#..T...#..M....#",
            "#......D......D.......#",
            "#......#......#.......#",
            "####D#############D####",
            "#......#......#.......#",
            "#..M...#..A...#..T....#",
            "#......D......D.......#",
            "#......#......#......L#",
            "#######################"
        };
    }
}
