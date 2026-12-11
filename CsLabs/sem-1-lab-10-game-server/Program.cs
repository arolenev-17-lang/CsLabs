using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
namespace sem_1_lab_11_inventory_stacks
{
    public class Player
    {
        public string Login { get; }
        public int Level { get; private set; }
        public int Health { get; private set; }
        public bool IsOnline { get; private set; }

        public Player(string login, int level, int health, bool isOnline)
        {
            if (string.IsNullOrWhiteSpace(login))
            {
                throw new ArgumentException("Логин не может быть пустым.");
            }

            Login = login.Trim();
            if (!ChangeStats(level, health))
            {
                throw new ArgumentException("Уровень должен быть больше нуля, здоровье — не меньше нуля.");
            }
            IsOnline = isOnline;
        }

        public bool ChangeStats(int level, int health)
        {
            if (level < 1 || health < 0)
            {
                return false;
            }
            Level = level;
            Health = health;
            return true;
        }

        public void Connect()
        {
            IsOnline = true;
        }

        public void Disconnect()
        {
            IsOnline = false;
        }
    }

    public class GameServer
    {
        private readonly List<Player> players = new List<Player>();
        private readonly Dictionary<string, Player> playersByLogin =
            new Dictionary<string, Player>(StringComparer.OrdinalIgnoreCase);

        public int Count
        {
            get { return players.Count; }
        }

        public Player GetPlayer(int index)
        {
            return players[index];
        }

        private bool AddPlayer(Player player)
        {
            if (playersByLogin.ContainsKey(player.Login))
            {
                return false;
            }
            playersByLogin.Add(player.Login, player);
            players.Add(player);
            return true;
        }

        public Player? FindByLogin(string login)
        {
            playersByLogin.TryGetValue(login.Trim(), out Player? player);
            return player;
        }

        public Player? FindInList(string login)
        {
            login = login.Trim();
            foreach (Player player in players)
            {
                if (string.Equals(player.Login, login, StringComparison.OrdinalIgnoreCase))
                {
                    return player;
                }
            }
            return null;
        }

        public bool ConnectPlayer(string login)
        {
            const int startingLevel = 1;
            const int startingHealth = 100;

            if (string.IsNullOrWhiteSpace(login))
            {
                return false;
            }
            Player? player = FindByLogin(login);
            if (player == null)
            {
                return AddPlayer(new Player(login, startingLevel, startingHealth, true));
            }
            if (player.IsOnline)
            {
                return false;
            }
            player.Connect();
            return true;
        }

        public static GameServer Load(string path)
        {
            GameServer server = new GameServer();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] fields = lines[i].Split('|');
                if (fields.Length != 4 || string.IsNullOrWhiteSpace(fields[0]) ||
                    !int.TryParse(fields[1], out int level) || level < 1 ||
                    !int.TryParse(fields[2], out int health) || health < 0 ||
                    !bool.TryParse(fields[3], out bool isOnline))
                {
                    throw new FormatException("Неверные данные игрока в строке " + (i + 1) + ".");
                }

                Player player = new Player(fields[0], level, health, isOnline);
                if (!server.AddPlayer(player))
                {
                    throw new FormatException("Повторный логин в строке " + (i + 1) + ": " + player.Login);
                }
            }
            return server;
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

        private static void PrintPlayer(Player player)
        {
            string status = player.IsOnline ? "в сети" : "не в сети";
            Console.WriteLine($"{player.Login} | Уровень: {player.Level} | Здоровье: {player.Health} | {status}");
        }

        private static void ShowPlayers(GameServer server)
        {
            if (server.Count == 0)
            {
                Console.WriteLine("Список игроков пуст.");
                return;
            }
            for (int i = 0; i < server.Count; i++)
            {
                PrintPlayer(server.GetPlayer(i));
            }
        }

        private static void EditPlayer(Player player)
        {
            if (!int.TryParse(ReadText("Новый уровень: "), out int level) ||
                !int.TryParse(ReadText("Новое здоровье: "), out int health))
            {
                Console.WriteLine("Введите целые числа.");
                return;
            }
            if (!player.ChangeStats(level, health))
            {
                Console.WriteLine("Уровень должен быть больше нуля, здоровье — не меньше нуля.");
                return;
            }
            PrintPlayer(player);
        }

        private static void CompareSearch(GameServer server)
        {
            const int repeats = 10000;
            if (server.Count == 0)
            {
                Console.WriteLine("Для сравнения нужен хотя бы один игрок.");
                return;
            }

            string login = server.GetPlayer(server.Count - 1).Login;
            server.FindInList(login);
            server.FindByLogin(login);

            Stopwatch timer = Stopwatch.StartNew();
            for (int i = 0; i < repeats; i++)
            {
                server.FindInList(login);
            }
            timer.Stop();
            double listTime = timer.Elapsed.TotalMilliseconds;

            timer.Restart();
            for (int i = 0; i < repeats; i++)
            {
                server.FindByLogin(login);
            }
            timer.Stop();
            double dictionaryTime = timer.Elapsed.TotalMilliseconds;

            Console.WriteLine($"Игроков: {server.Count}. Логин: {login}. Поисков каждым способом: {repeats}.");
            Console.WriteLine($"Список: {listTime:F4} мс. Словарь: {dictionaryTime:F4} мс.");
            if (listTime > dictionaryTime)
            {
                Console.WriteLine("В этом замере быстрее словарь.");
            }
            else if (dictionaryTime > listTime)
            {
                Console.WriteLine("В этом замере быстрее список.");
            }
            else
            {
                Console.WriteLine("Время совпало.");
            }
        }

        public static void Run(GameServer server)
        {
            while (true)
            {
                Console.WriteLine("1 — Подключить игрока    2 — Отключить игрока");
                Console.WriteLine("3 — Список игроков       4 — Найти по логину");
                Console.WriteLine("5 — Изменить данные      6 — Информация об игроке");
                Console.WriteLine("7 — Сравнить поиск       0 — Выход");
                string command = ReadText("Команда: ");
                switch (command)
                {
                    case "0":
                        return;
                    case "1":
                        string login = ReadText("Логин: ");
                        if (server.ConnectPlayer(login))
                        {
                            Console.WriteLine("Игрок подключён.");
                        }
                        else
                        {
                            Console.WriteLine("Логин пуст или игрок уже в сети.");
                        }
                        break;
                    case "3":
                        ShowPlayers(server);
                        break;
                    case "7":
                        CompareSearch(server);
                        break;
                    case "2":
                    case "4":
                    case "5":
                    case "6":
                        RunPlayerCommand(server, command);
                        break;
                    default:
                        Console.WriteLine("Неизвестная команда.");
                        break;
                }
            }
        }

        private static void RunPlayerCommand(GameServer server, string command)
        {
            Player? player = server.FindByLogin(ReadText("Логин: "));
            if (player == null)
            {
                Console.WriteLine("Игрок не найден.");
                return;
            }
            switch (command)
            {
                case "2":
                    if (!player.IsOnline)
                    {
                        Console.WriteLine("Игрок уже отключён.");
                        return;
                    }
                    player.Disconnect();
                    Console.WriteLine("Игрок отключён.");
                    break;
                case "4":
                    Console.WriteLine("Найден игрок " + player.Login);
                    break;
                case "5":
                    EditPlayer(player);
                    break;
                case "6":
                    PrintPlayer(player);
                    break;
            }
        }
    }

    internal static class Program
    {
        private static void Main()
        {
            try
            {
                GameServer server = GameServer.Load("players.csv");
                Console.WriteLine("Загружено игроков: " + server.Count);
                Menu.Run(server);
            }
            catch (EndOfStreamException)
            {
                return;
            }
            catch (IOException error)
            {
                Console.WriteLine("Ошибка чтения файла: " + error.Message);
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Нет доступа к players.csv.");
            }
            catch (FormatException error)
            {
                Console.WriteLine(error.Message);
            }
        }
    }
}