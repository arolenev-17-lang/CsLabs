namespace sem_1_lab_12_game_world
{
    using System;
    using System.IO;
    using System.Text;
    using GameReplay;

    public class Player
    {
        public const int MaxHealth = 30;
        public int Health { get; private set; } = MaxHealth;

        public void TakeDamage(int damage)
        {
            if (damage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage));
            }
            Health -= Math.Min(damage, Health);
        }

        public void Heal(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }
            int missingHealth = MaxHealth - Health;
            Health += Math.Min(amount, missingHealth);
        }
    }

    public abstract class GameObject
    {
        public int X { get; }
        public int Y { get; }
        public abstract char MapSymbol { get; }

        protected GameObject(int x, int y)
        {
            X = x;
            Y = y;
        }

        public abstract string Interact(Player player);
    }

    public class Monster : GameObject
    {
        private const int Damage = 10;
        public override char MapSymbol => 'M';

        public Monster(int x, int y) : base(x, y)
        {
        }

        public override string Interact(Player player)
        {
            player.TakeDamage(Damage);
            if (player.Health == 0)
            {
                return "Монстр атаковал. Здоровье: 0.";
            }
            return $"Монстр нанёс {Damage} урона. Здоровье: {player.Health}.";
        }
    }

    public class Campfire : GameObject
    {
        private const int Healing = 5;
        public override char MapSymbol => 'F';

        public Campfire(int x, int y) : base(x, y)
        {
        }

        public override string Interact(Player player)
        {
            int previousHealth = player.Health;
            player.Heal(Healing);
            int restored = player.Health - previousHealth;
            if (restored == 0)
            {
                return "У игрока уже полное здоровье.";
            }
            return $"Костёр восстановил {restored} здоровья. Здоровье: {player.Health}.";
        }
    }

    public class Chest : GameObject
    {
        private bool isOpen;
        public override char MapSymbol => isOpen ? 'c' : 'C';

        public Chest(int x, int y) : base(x, y)
        {
        }

        public override string Interact(Player player)
        {
            if (isOpen)
            {
                return "Сундук уже открыт.";
            }
            isOpen = true;
            return "Сундук открыт.";
        }
    }

    public class World
    {
        private readonly char[,] cells;
        private readonly GameObject?[,] objects;
        public Player Player { get; }

        private World(int width, int height)
        {
            cells = new char[height, width];
            objects = new GameObject?[height, width];
            Player = new Player();
        }

        public static World Load(string path)
        {
            string[] lines = File.ReadAllLines(path);
            string[] sizes = lines[0].Split('|');
            int width = int.Parse(sizes[0]);
            int height = int.Parse(sizes[1]);
            World world = new World(width, height);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    char symbol = lines[y + 1][x];
                    world.cells[y, x] = symbol;
                    switch (symbol)
                    {
                        case 'M':
                            world.objects[y, x] = new Monster(x, y);
                            break;
                        case 'F':
                            world.objects[y, x] = new Campfire(x, y);
                            break;
                        case 'C':
                            world.objects[y, x] = new Chest(x, y);
                            break;
                    }
                }
            }
            return world;
        }

        public GameObject? FindAt(int x, int y)
        {
            if (x < 0 || x >= cells.GetLength(1) || y < 0 || y >= cells.GetLength(0))
            {
                return null;
            }
            return objects[y, x];
        }

        public string[] GetRows()
        {
            string[] rows = new string[cells.GetLength(0)];
            for (int y = 0; y < rows.Length; y++)
            {
                char[] row = new char[cells.GetLength(1)];
                for (int x = 0; x < row.Length; x++)
                {
                    GameObject? obj = objects[y, x];
                    row[x] = obj == null ? cells[y, x] : obj.MapSymbol;
                }
                rows[y] = new string(row);
            }
            return rows;
        }
    }

    public static class LogExtensions
    {
        public static void AppendGameEvent(this StringBuilder log, int step, int x, int y, string result)
        {
            log.AppendLine($"Ход {step} | ({x}, {y}) | {result}");
        }
    }

    internal class GameSession : IReplaySession
    {
        private readonly World world;
        private readonly string[] targets;
        private readonly string logPath;
        private readonly StringBuilder log = new StringBuilder();
        private int completed;
        private ReplayCell? lastTarget;

        public GameSession(World world, string scenarioPath, string logPath)
        {
            this.world = world;
            targets = File.ReadAllLines(scenarioPath);
            this.logPath = logPath;
        }

        public ReplayFrame GetFrame()
        {
            return new ReplayFrame(world.GetRows(), world.Player.Health, completed, targets.Length,
                lastTarget, log.ToString());
        }

        public void Step()
        {
            if (completed >= targets.Length)
            {
                return;
            }

            string[] coordinates = targets[completed].Split('|');
            int x = int.Parse(coordinates[0]);
            int y = int.Parse(coordinates[1]);
            lastTarget = new ReplayCell(x, y);
            GameObject? target = world.FindAt(x, y);
            string result = "Объект для взаимодействия отсутствует.";
            if (target != null)
            {
                result = target.Interact(world.Player);
            }

            completed++;
            log.AppendGameEvent(completed, x, y, result);
            if (completed == targets.Length)
            {
                log.AppendLine("Итоговое здоровье: " + world.Player.Health + ".");
                File.WriteAllText(logPath, log.ToString());
            }
        }
    }

    internal static class Program
    {
        private static void Main()
        {
            try
            {
                World world = World.Load("world.txt");
                GameSession session = new GameSession(world, "interactions.txt", "game.log");
                ReplayScreen.Run(session);
            }
            catch (IOException error)
            {
                Console.WriteLine("Ошибка файла или консоли: " + error.Message);
            }
            catch (UnauthorizedAccessException error)
            {
                Console.WriteLine("Ошибка доступа: " + error.Message);
            }
        }
    }

}
