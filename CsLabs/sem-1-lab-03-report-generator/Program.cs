using System;
using System.Globalization;
using System.IO;

namespace sem_1_lab_03_report_generator
{
    public static class Program
    {
        private const string EventName = "Восстание Ледяного Пламени";

        private static void Main()
        {
            try
            {
                string[] lines = File.ReadAllLines("event_server.log");
                Console.WriteLine(BuildReport(lines));
            }
            catch (IOException error)
            {
                Console.WriteLine("Ошибка чтения журнала: " + error.Message);
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Нет доступа к файлу event_server.log.");
            }
            catch (FormatException error)
            {
                Console.WriteLine(error.Message);
            }
        }

        public static string BuildReport(string[] lines)
        {
            const string winnerMarker = " объявлены победителями события";
            const string lootMarker = " получили ивентовый предмет:";
            const string consolationMarker = " получили утешительную награду:";

            bool isEventRunning = false;
            bool isEventClosed = false;
            DateTime eventDate = default;
            int warnings = 0;
            int errors = 0;
            string? winner = null;
            string? loot = null;
            int? winnerPoints = null;
            int? consolationPoints = null;
            string closingMessage = $"Событие \"{EventName}\" закрыто";

            foreach (string line in lines)
            {
                int messageStart = line.IndexOf("] ", StringComparison.Ordinal);
                if (messageStart < 0)
                {
                    continue;
                }
                string message = line.Substring(messageStart + 2);

                if (!isEventRunning)
                {
                    if (message != "Событие началось: " + EventName)
                    {
                        continue;
                    }
                    int dateEnd = line.IndexOf(' ');
                    eventDate = DateTime.ParseExact(line.Substring(0, dateEnd), "yyyy-MM-dd",
                        CultureInfo.InvariantCulture);
                    isEventRunning = true;
                }

                string header = line.Substring(0, messageStart + 1);
                if (header.Contains("[Warning]["))
                {
                    warnings++;
                }
                else if (header.Contains("[Error]["))
                {
                    errors++;
                }

                if (header.EndsWith("[Reward]", StringComparison.Ordinal))
                {
                    int winnerEnd = message.IndexOf(winnerMarker, StringComparison.Ordinal);
                    if (winnerEnd >= 0)
                    {
                        winner = message.Substring(0, winnerEnd);
                    }
                    else if (message.Contains(consolationMarker))
                    {
                        consolationPoints = ReadPoints(message, consolationMarker);
                    }
                    else if (message.StartsWith("Ночные совы получили ", StringComparison.Ordinal) &&
                             message.Contains(" очков события"))
                    {
                        winnerPoints = ReadPoints(message, " получили ");
                    }
                }
                else if (header.EndsWith("[Loot]", StringComparison.Ordinal))
                {
                    int lootStart = message.IndexOf(lootMarker, StringComparison.Ordinal);
                    if (lootStart >= 0)
                    {
                        loot = message.Substring(lootStart + lootMarker.Length).Trim();
                    }
                }

                if (message == closingMessage)
                {
                    isEventClosed = true;
                    break;
                }
            }

            if (!isEventRunning)
            {
                throw new FormatException("В журнале нет записи о начале события.");
            }
            if (!isEventClosed)
            {
                throw new FormatException("В журнале нет записи о закрытии события.");
            }
            if (winner == null || loot == null || winnerPoints == null || consolationPoints == null)
            {
                throw new FormatException("В журнале не хватает данных о победителе или наградах.");
            }

            string[] report =
            {
                "# Итоги события: " + EventName,
                "",
                $"Дата: {eventDate:dd.MM.yyyy}",
                "Победитель: " + winner,
                "Очки победителя: " + winnerPoints,
                "Ивентовый предмет: " + loot,
                $"Утешительная награда Железных волков: {consolationPoints} очков",
                "Предупреждений во время события: " + warnings,
                "Ошибок во время события: " + errors
            };
            return string.Join(Environment.NewLine, report);
        }

        private static int ReadPoints(string message, string marker)
        {
            int start = message.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            string reward = message.Substring(start).Trim();
            int end = reward.IndexOf(' ');
            if (end < 1 || !int.TryParse(reward.Substring(0, end), out int points))
            {
                throw new FormatException("Не удалось прочитать число очков: " + message);
            }
            return points;
        }
    }
}
