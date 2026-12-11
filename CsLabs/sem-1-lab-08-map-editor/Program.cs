using System;
using System.IO;

namespace sem_1_lab_08_map_editor
{
    public struct Position
    {
        public int X;
        public int Y;

        public Position(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public struct Cell
    {
        public char Type;
    }

    public struct Player
    {
        public Position Position;

        public void MoveTo(Position position)
        {
            Position = position;
        }
    }

    public class Map
    {
        private readonly Cell[,] cells;
        private Player player;
        private bool hasPlayer;

        public int Width { get; }
        public int Height { get; }

        public Map(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException("Размеры карты должны быть положительными.");
            }

            Width = width;
            Height = height;
            cells = new Cell[height, width];

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    cells[y, x].Type = '.';
                }
            }
        }

        public bool Contains(Position position)
        {
            return position.X >= 0 && position.X < Width &&
                   position.Y >= 0 && position.Y < Height;
        }

        public bool SetCell(Position position, char type)
        {
            if (!Contains(position) || (type != '.' && type != '#' && type != 'W' && type != '^'))
            {
                return false;
            }

            cells[position.Y, position.X].Type = type;
            return true;
        }

        public bool PlacePlayer(Position position)
        {
            if (!Contains(position))
            {
                return false;
            }

            player.MoveTo(position);
            hasPlayer = true;
            return true;
        }

        public bool MovePlayer(Position position)
        {
            if (!hasPlayer || !Contains(position))
            {
                return false;
            }

            player.MoveTo(position);
            return true;
        }

        public string GetRow(int y)
        {
            char[] row = new char[Width];
            for (int x = 0; x < Width; x++)
            {
                row[x] = cells[y, x].Type;
            }

            if (hasPlayer && player.Position.Y == y)
            {
                row[player.Position.X] = 'P';
            }

            return new string(row);
        }

        public Map Copy()
        {
            Map copy = new Map(Width, Height);
            Array.Copy(cells, copy.cells, cells.Length);
            copy.player = player;
            copy.hasPlayer = hasPlayer;
            return copy;
        }

        public static Map Load(string path)
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length == 0)
            {
                throw new FormatException("Файл карты пуст.");
            }

            string[] sizes = lines[0].Split('|');
            if (sizes.Length != 2 || !int.TryParse(sizes[0], out int width) ||
                !int.TryParse(sizes[1], out int height) || width <= 0 || height <= 0)
            {
                throw new FormatException("В первой строке должны быть ширина и высота в формате 10|6.");
            }

            if (lines.Length - 1 != height)
            {
                throw new FormatException("Число строк карты не совпадает с высотой.");
            }

            for (int y = 0; y < height; y++)
            {
                if (lines[y + 1].Length != width)
                {
                    throw new FormatException("Неверная длина строки карты: " + (y + 2));
                }
            }

            Map map = new Map(width, height);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Position position = new Position(x, y);
                    char symbol = lines[y + 1][x];
                    if (symbol == 'P')
                    {
                        if (map.hasPlayer)
                        {
                            throw new FormatException("В файле указан второй игрок.");
                        }
                        map.PlacePlayer(position);
                    }
                    else if (!map.SetCell(position, symbol))
                    {
                        throw new FormatException($"Неизвестный символ '{symbol}' в клетке ({x}, {y}).");
                    }
                }
            }
            return map;
        }
    }

    internal static class Menu
    {
        private static string ReadText(string prompt)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (input == null)
            {
                throw new EndOfStreamException();
            }
            return input.Trim();
        }

        private static int ReadNumber(string prompt)
        {
            while (true)
            {
                if (int.TryParse(ReadText(prompt), out int number))
                {
                    return number;
                }
                Console.WriteLine("Введите целое число.");
            }
        }

        private static Map CreateMap()
        {
            while (true)
            {
                int width = ReadNumber("Ширина: ");
                int height = ReadNumber("Высота: ");
                if (width > 0 && height > 0)
                {
                    return new Map(width, height);
                }
                Console.WriteLine("Оба размера должны быть больше нуля.");
            }
        }

        private static Position ReadPosition()
        {
            int x = ReadNumber("X (столбец, начиная с 0): ");
            int y = ReadNumber("Y (строка, начиная с 0): ");
            return new Position(x, y);
        }

        private static void PrintMap(Map map)
        {
            for (int y = 0; y < map.Height; y++)
            {
                Console.WriteLine(map.GetRow(y));
            }
        }

        private static void EditCell(Map map)
        {
            Position position = ReadPosition();
            string input = ReadText("Тип клетки (. земля, # стена, W вода, ^ лава): ");
            if (input.Length != 1 || !map.SetCell(position, input[0]))
            {
                Console.WriteLine("Проверьте тип клетки и границы карты.");
            }
        }

        private static Map OpenMap()
        {
            const string path = "map.txt";
            if (File.Exists(path))
            {
                try
                {
                    return Map.Load(path);
                }
                catch (FormatException error)
                {
                    Console.WriteLine(error.Message);
                }
                catch (IOException error)
                {
                    Console.WriteLine("Ошибка чтения карты: " + error.Message);
                }
                catch (UnauthorizedAccessException)
                {
                    Console.WriteLine("Нет доступа к файлу карты.");
                }
            }
            else
            {
                Console.WriteLine("Файл map.txt не найден.");
            }

            Console.WriteLine("Создание новой карты.");
            return CreateMap();
        }

        public static void Run()
        {
            Map map = OpenMap();
            Map? snapshot = null;
            PrintMap(map);

            while (true)
            {
                Console.WriteLine("1 — Показать карту       2 — Изменить клетку");
                Console.WriteLine("3 — Переместить игрока   4 — Создать снимок");
                Console.WriteLine("5 — Восстановить снимок  6 — Создать новую карту");
                Console.WriteLine("7 — Разместить игрока    0 — Выход");

                switch (ReadText("Команда: "))
                {
                    case "0":
                        return;
                    case "1":
                        PrintMap(map);
                        break;
                    case "2":
                        EditCell(map);
                        break;
                    case "3":
                        if (!map.MovePlayer(ReadPosition()))
                        {
                            Console.WriteLine("Проверьте, размещён ли игрок и попадает ли клетка в границы карты.");
                        }
                        break;
                    case "4":
                        snapshot = map.Copy();
                        Console.WriteLine("Снимок создан.");
                        break;
                    case "5":
                        if (snapshot == null)
                        {
                            Console.WriteLine("Сначала создайте снимок.");
                            break;
                        }
                        map = snapshot.Copy();
                        PrintMap(map);
                        break;
                    case "6":
                        map = CreateMap();
                        PrintMap(map);
                        break;
                    case "7":
                        if (!map.PlacePlayer(ReadPosition()))
                        {
                            Console.WriteLine("Клетка за пределами карты.");
                        }
                        break;
                    default:
                        Console.WriteLine("Неизвестная команда.");
                        break;
                }
            }
        }
    }
    internal static class Program
    {
        private static void Main()
        {
            try
            {
                Menu.Run();
            }
            catch (EndOfStreamException)
            {
                return;
            }
        }
    }
}