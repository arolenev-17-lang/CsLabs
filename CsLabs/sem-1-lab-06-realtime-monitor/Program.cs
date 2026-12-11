using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;

namespace laba6
{
    internal class Program
    {
        const int HistorySize = 20;
        const int GraphHeight = 10;
        const int MaxPercent = 100;
        const int FileDelay = 1000;
        const string MeasurementsPath = "measurements.txt";

        // массивы пришлось сделать полями, т.к. OnDataReceived вызывает библиотека
        // и в него нельзя передать свои параметры
        static int[] cpuHistory = new int[HistorySize];
        static int[] ramHistory = new int[HistorySize];
        static int[] temperatureHistory = new int[HistorySize];
        static int measurementsCount = 0;
        static bool isRunning = false;

        // ------------------ ИНТЕРФЕЙС ------------------

        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.WriteLine("1. Мониторинг сервера в реальном времени");
            Console.WriteLine("2. Проверка по файлу measurements.txt");

            string? choice = ReadMode();
            if (choice == null)
            {
                return;
            }

            if (choice == "1")
            {
                RunRealtime();
            }
            else
            {
                RunFromFile();
            }
        }

        // спрашиваем пока не введут 1 или 2, null - если ввод закончился (Ctrl+Z)
        static string? ReadMode()
        {
            while (true)
            {
                Console.Write("Выберите режим: ");
                string? input = Console.ReadLine();
                if (input == null)
                {
                    return null;
                }

                string choice = input.Trim();
                if (choice == "1" || choice == "2")
                {
                    return choice;
                }
                Console.WriteLine("Нужно ввести 1 или 2");
            }
        }

        static void RunRealtime()
        {
            var monitor = new ServerMonitor();
            monitor.DataReceived += OnDataReceived;

            isRunning = true;
            monitor.Start();

            Console.Clear();
            Console.WriteLine("Мониторинг запущен.");
            Console.WriteLine("Для завершения программы нажмите Enter.");

            Console.ReadLine();

            // без флага после Stop() график иногда еще раз перерисовывался
            isRunning = false;
            monitor.Stop();

            Console.WriteLine();
            Console.WriteLine("Мониторинг остановлен. Всего измерений: " + measurementsCount);
        }

        static void RunFromFile()
        {
            if (!File.Exists(MeasurementsPath))
            {
                Console.WriteLine($"Файл {MeasurementsPath} не найден.");
                return;
            }

            string[] lines = File.ReadAllLines(MeasurementsPath);
            // ошибки выводим в конце, иначе Console.Clear сразу их стирает
            List<string> errors = new List<string>();

            for (int i = 0; i < lines.Length; i++)
            {
                int cpu, ram, temperature;
                if (TryParseMeasurement(lines[i], out cpu, out ram, out temperature))
                {
                    AddMeasurement(cpu, ram, temperature);
                    DrawScreen(cpu, ram, temperature);
                    Thread.Sleep(FileDelay);
                }
                else
                {
                    errors.Add($"Ошибка в строке {i + 1}: \"{lines[i]}\"");
                }
            }

            Console.WriteLine();
            if (measurementsCount == 0)
            {
                Console.WriteLine("В файле нет ни одной правильной строки.");
            }
            foreach (string error in errors)
            {
                Console.WriteLine(error);
            }
            Console.WriteLine("Готово, нажмите Enter");
            Console.ReadLine();
        }

        // вызывается библиотекой каждую секунду
        private static void OnDataReceived(double cpu, double ram, double temperature)
        {
            if (!isRunning)
            {
                return;
            }

            AddMeasurement(RoundValue(cpu), RoundValue(ram), RoundValue(temperature));
            DrawScreen(cpu, ram, temperature);
            Console.WriteLine("Для завершения нажмите Enter.");
        }

        static void DrawScreen(double cpu, double ram, double temperature)
        {
            Console.Clear();
            Console.WriteLine("=== Мониторинг сервера ===");
            Console.WriteLine("Измерение №" + measurementsCount);
            Console.WriteLine();
            Console.WriteLine($"CPU: {cpu}%   RAM: {ram}%   Температура: {temperature} °C");
            Console.WriteLine();

            int shownCount = Math.Min(measurementsCount, HistorySize);
            PrintGraph("CPU, %", cpuHistory, shownCount);
            PrintGraph("RAM, %", ramHistory, shownCount);
            PrintGraph("Температура, °C", temperatureHistory, shownCount);
        }

        static void PrintGraph(string title, int[] history, int count)
        {
            Console.WriteLine($"{title}   (мин: {GetMin(history, count)}, макс: {GetMax(history, count)}, среднее: {GetAverage(history, count):F1})");

            char[,] graph = BuildGraph(history, count);
            for (int row = 0; row < GraphHeight; row++)
            {
                int level = (GraphHeight - row) * MaxPercent / GraphHeight;
                Console.Write($"{level,4} |");

                for (int col = 0; col < HistorySize; col++)
                {
                    Console.Write(graph[row, col]);
                }
                Console.WriteLine("|");
            }

            Console.WriteLine("     +" + new string('-', HistorySize) + "+");
            Console.WriteLine();
        }

        // ------------------ ЛОГИКА ------------------

        static void AddMeasurement(int cpu, int ram, int temperature)
        {
            AddToHistory(cpuHistory, measurementsCount, cpu);
            AddToHistory(ramHistory, measurementsCount, ram);
            AddToHistory(temperatureHistory, measurementsCount, temperature);
            measurementsCount++;
        }

        // пока массив не заполнен просто дописываем в конец,
        // потом сдвигаем все влево и старое значение теряется
        static void AddToHistory(int[] history, int filledCount, int value)
        {
            if (filledCount < history.Length)
            {
                history[filledCount] = value;
                return;
            }

            for (int i = 1; i < history.Length; i++)
            {
                history[i - 1] = history[i];
            }
            history[history.Length - 1] = value;
        }

        static int RoundValue(double value)
        {
            return (int)Math.Round(value);
        }

        // строка из файла выглядит так: 35|48|62
        static bool TryParseMeasurement(string line, out int cpu, out int ram, out int temperature)
        {
            cpu = 0;
            ram = 0;
            temperature = 0;

            string[] parts = line.Split('|');
            if (parts.Length != 3)
            {
                return false;
            }
            if (!int.TryParse(parts[0], out cpu))
            {
                return false;
            }
            if (!int.TryParse(parts[1], out ram))
            {
                return false;
            }
            if (!int.TryParse(parts[2], out temperature))
            {
                return false;
            }

            // проценты и градусы должны быть от 0 до 100, иначе график ломается
            return IsInRange(cpu) && IsInRange(ram) && IsInRange(temperature);
        }

        static bool IsInRange(int value)
        {
            return value >= 0 && value <= MaxPercent;
        }

        // график хранится в двумерном массиве, [0, x] - самая верхняя строка
        static char[,] BuildGraph(int[] history, int count)
        {
            char[,] graph = new char[GraphHeight, HistorySize];

            for (int col = 0; col < HistorySize; col++)
            {
                int barHeight = 0;
                if (col < count)
                {
                    barHeight = GetBarHeight(history[col]);
                }

                for (int row = 0; row < GraphHeight; row++)
                {
                    if (GraphHeight - row <= barHeight)
                    {
                        graph[row, col] = '#';
                    }
                    else
                    {
                        graph[row, col] = ' ';
                    }
                }
            }

            return graph;
        }

        // сколько клеток закрашивать, + половина чтобы округлялось а не отбрасывалось
        static int GetBarHeight(int value)
        {
            int height = (value * GraphHeight + MaxPercent / 2) / MaxPercent;
            if (height > GraphHeight)
            {
                height = GraphHeight;
            }
            return height;
        }

        static int GetMax(int[] history, int count)
        {
            if (count == 0)
            {
                return 0;
            }

            int max = history[0];
            for (int i = 1; i < count; i++)
            {
                if (history[i] > max)
                {
                    max = history[i];
                }
            }
            return max;
        }

        static int GetMin(int[] history, int count)
        {
            if (count == 0)
            {
                return 0;
            }

            int min = history[0];
            for (int i = 1; i < count; i++)
            {
                if (history[i] < min)
                {
                    min = history[i];
                }
            }
            return min;
        }

        static double GetAverage(int[] history, int count)
        {
            if (count == 0)
            {
                return 0;
            }

            double sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum = sum + history[i];
            }
            return sum / count;
        }
    }
}
