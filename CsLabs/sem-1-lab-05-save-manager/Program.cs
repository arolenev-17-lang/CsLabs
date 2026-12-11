using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace sem_1_lab_05_save_manager
{
    public class SaveEntry
    {
        public string Name { get; set; }
        public string File { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class Position
    {
        public float X { get; set; }
        public float Y { get; set; }
    }

    public class SaveData
    {
        public string Character { get; set; }
        public string Map { get; set; }
        public Position Position { get; set; }
        public int Health { get; set; }
        public List<string> Inventory { get; set; }
    }

    public class Program
    {
        public static void Main()
        {
            string indexPath = "index.json";
            string savesDirectory = "saves";
            string backupsDirectory = "backups";
            try
            {
                Directory.CreateDirectory(savesDirectory);
                Directory.CreateDirectory(backupsDirectory);

                List<SaveEntry> entries = LoadIndex(indexPath);
                Menu.Run(entries, indexPath, savesDirectory, backupsDirectory);
            }
            catch (JsonException ex)
            {
                Menu.Message("Ошибка в index.json: " + ex.Message);
            }
            catch (IOException ex)
            {
                Menu.Message("Ошибка файла: " + ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                Menu.Message("Нет доступа: " + ex.Message);
            }
        }

        public static List<SaveEntry> LoadIndex(string indexPath)
        {
            if (!File.Exists(indexPath))
            {
                throw new FileNotFoundException("Не найден файл " + indexPath);
            }
            string json = File.ReadAllText(indexPath);
            List<SaveEntry>? entries = JsonConvert.DeserializeObject<List<SaveEntry>>(json);

            if (entries == null)
            {
                throw new JsonException("В индексе отсутствуют данные о сохранениях.");
            }

            foreach (SaveEntry entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Name))
                {
                    throw new JsonException("В индексе есть запись без имени сохранения.");
                }

                if (string.IsNullOrWhiteSpace(entry.File))
                {
                    throw new JsonException("У сохранения " + entry.Name + " не указан файл.");
                }
            }

            return entries;
        }

        public static SaveData LoadSave(string savesDirectory, SaveEntry entry)
        {
            string path = Path.Combine(savesDirectory, entry.File);

            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Не найден файл " + path);
            }

            string json = File.ReadAllText(path, Encoding.UTF8);
            SaveData? save = JsonConvert.DeserializeObject<SaveData>(json);

            if (save == null)
            {
                throw new JsonException("Файл не содержит сохранения.");
            }

            if (save.Character == null || save.Map == null ||
                save.Position == null || save.Inventory == null)
            {
                throw new JsonException("В сохранении не хватает данных персонажа.");
            }

            return save;
        }

        public static void PrintSave(SaveEntry entry, SaveData save)
        {
            Menu.ShowSave(entry, save);
        }

        public static SaveEntry? FindByName(List<SaveEntry> entries, string name)
        {
            name = name.Trim();

            foreach (SaveEntry entry in entries)
            {
                if (string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }

            return null;
        }

        private static JsonSerializerSettings GetJsonSettings()
        {
            JsonSerializerSettings settings = new JsonSerializerSettings();

            settings.ContractResolver = new CamelCasePropertyNamesContractResolver();

            settings.DateFormatString = "yyyy-MM-dd'T'HH:mm:ss";

            return settings;
        }

        public static void SaveGame(string savesDirectory, SaveEntry entry, SaveData save)
        {
            string path = Path.Combine(savesDirectory, entry.File);
            string json = JsonConvert.SerializeObject(save, Formatting.Indented, GetJsonSettings());

            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public static void SaveIndex(string indexPath, List<SaveEntry> entries)
        {
            string json = JsonConvert.SerializeObject(entries, Formatting.Indented, GetJsonSettings());

            File.WriteAllText(indexPath, json, Encoding.UTF8);
        }

        public static void CreateBackup(
            string savesDirectory, string backupsDirectory, SaveEntry entry)
        {
            string sourcePath = Path.Combine(savesDirectory, entry.File);
            string backupPath = Path.Combine(backupsDirectory, entry.File);

            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException("Не найден файл " + sourcePath);
            }

            File.Copy(sourcePath, backupPath, overwrite: true);
        }

        public static void RestoreBackup(
            string savesDirectory, string backupsDirectory, SaveEntry entry)
        {
            string backupPath = Path.Combine(backupsDirectory, entry.File);
            string savePath = Path.Combine(savesDirectory, entry.File);

            if (!File.Exists(backupPath))
            {
                throw new FileNotFoundException(
                    "Для сохранения " + entry.Name + " нет резервной копии.");
            }

            File.Copy(backupPath, savePath, overwrite: true);
        }

        public static void DeleteSave(
            string savesDirectory, string indexPath, List<SaveEntry> entries, SaveEntry entry)
        {
            string path = Path.Combine(savesDirectory, entry.File);
            File.Delete(path);

            List<SaveEntry> updatedEntries = new List<SaveEntry>(entries);
            updatedEntries.Remove(entry);

            SaveIndex(indexPath, updatedEntries);
            entries.Remove(entry);
        }

        public static void UpdateInventory(SaveData save, string input)
        {
            if (input == "")
            {
                return;
            }

            save.Inventory.Clear();
            if (input == "-")
            {
                return;
            }

            foreach (string item in input.Split(','))
            {
                string name = item.Trim();
                if (name != "")
                {
                    save.Inventory.Add(name);
                }
            }
        }

        public static void SaveChanges(
            string savesDirectory, string indexPath, List<SaveEntry> entries,
            SaveEntry entry, SaveData save)
        {
            SaveGame(savesDirectory, entry, save);
            entry.UpdatedAt = DateTime.Now;
            SaveIndex(indexPath, entries);
        }
    }

    public class Menu
    {
        public static void Message(string text)
        {
            Console.WriteLine(text);
        }

        private static string ReadText(string prompt)
        {
            Console.Write(prompt);
            string? text = Console.ReadLine();

            if (text == null)
            {
                throw new EndOfStreamException();
            }

            return text.Trim();
        }

        private static void ShowList(List<SaveEntry> entries)
        {
            if (entries.Count == 0)
            {
                Console.WriteLine("Список сохранений пуст.");
                return;
            }

            foreach (SaveEntry entry in entries)
            {
                Console.WriteLine(
                    $"{entry.Name} | {entry.File} | {entry.UpdatedAt:dd.MM.yyyy HH:mm:ss}");
            }
        }

        public static void ShowSave(SaveEntry entry, SaveData save)
        {
            Console.WriteLine("Сохранение: " + entry.Name);
            Console.WriteLine("Персонаж: " + save.Character);
            Console.WriteLine("Карта: " + save.Map);
            Console.WriteLine($"Координаты: X = {save.Position.X}, Y = {save.Position.Y}");
            Console.WriteLine("Здоровье: " + save.Health);

            if (save.Inventory.Count == 0)
            {
                Console.WriteLine("Инвентарь пуст.");
            }
            else
            {
                Console.WriteLine("Инвентарь: " + string.Join(", ", save.Inventory));
            }
        }

        private static float ReadCoordinate(string prompt, float currentValue)
        {
            while (true)
            {
                string input = ReadText(prompt);
                if (input == "")
                {
                    return currentValue;
                }

                if (float.TryParse(input, out float value) && float.IsFinite(value))
                {
                    return value;
                }

                Console.WriteLine("Введите числовую координату.");
            }
        }

        private static int ReadHealth(int currentHealth)
        {
            while (true)
            {
                string input = ReadText("Новое здоровье: ");
                if (input == "")
                {
                    return currentHealth;
                }

                if (int.TryParse(input, out int health))
                {
                    return health;
                }

                Console.WriteLine("Введите целое число.");
            }
        }

        private static void ReadChanges(
            string savesDirectory, string indexPath, List<SaveEntry> entries, SaveEntry entry)
        {
            SaveData save = Program.LoadSave(savesDirectory, entry);
            Program.PrintSave(entry, save);

            Console.WriteLine("Нажмите Enter, чтобы оставить поле без изменений.");

            string map = ReadText("Новая карта: ");
            if (map != "")
            {
                save.Map = map;
            }

            save.Position.X = ReadCoordinate("Новая координата X: ", save.Position.X);
            save.Position.Y = ReadCoordinate("Новая координата Y: ", save.Position.Y);
            save.Health = ReadHealth(save.Health);

            string inventory = ReadText("Предметы через запятую или «-» для очистки: ");
            Program.UpdateInventory(save, inventory);

            Program.SaveChanges(savesDirectory, indexPath, entries, entry, save);
            Console.WriteLine("Сохранение и индекс обновлены.");
        }

        public static void Run(
            List<SaveEntry> entries, string indexPath,
            string savesDirectory, string backupsDirectory)
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine(new string('=', 40));
                Console.WriteLine("1. Показать список сохранений");
                Console.WriteLine("2. Посмотреть данные сохранения");
                Console.WriteLine("3. Изменить данные персонажа");
                Console.WriteLine("4. Создать резервную копию");
                Console.WriteLine("5. Восстановить резервную копию");
                Console.WriteLine("6. Удалить сохранение");
                Console.WriteLine("7. Выйти");
                Console.WriteLine(new string('=', 40));
                Console.WriteLine();
                try
                {
                    string input = ReadText("Выберите действие: ");
                    if (!int.TryParse(input, out int choice) || choice < 1 || choice > 7)
                    {
                        Console.WriteLine("Введите номер от 1 до 7.");
                        continue;
                    }

                    if (choice == 7)
                    {
                        return;
                    }

                    if (choice == 1)
                    {
                        ShowList(entries);
                        continue;
                    }

                    string name = ReadText("Введите имя сохранения: ");
                    SaveEntry? entry = Program.FindByName(entries, name);

                    if (entry == null)
                    {
                        Console.WriteLine("Сохранение с таким именем не найдено.");
                        continue;
                    }

                    switch (choice)
                    {
                        case 2:
                            SaveData save = Program.LoadSave(savesDirectory, entry);
                            Program.PrintSave(entry, save);
                            break;

                        case 3:
                            ReadChanges(savesDirectory, indexPath, entries, entry);
                            break;

                        case 4:
                            Program.CreateBackup(savesDirectory, backupsDirectory, entry);
                            Console.WriteLine("Резервная копия создана.");
                            break;

                        case 5:
                            Program.RestoreBackup(savesDirectory, backupsDirectory, entry);
                            Console.WriteLine("Сохранение восстановлено.");
                            break;

                        case 6:
                            if (!File.Exists(Path.Combine(savesDirectory, entry.File)))
                            {
                                Console.WriteLine("Файл " + entry.File + " отсутствует.");
                            }

                            Program.DeleteSave(savesDirectory, indexPath, entries, entry);
                            Console.WriteLine("Запись удалена из индекса.");
                            break;
                    }
                }
                catch (JsonException ex)
                {
                    Console.WriteLine("Ошибка в данных сохранения: " + ex.Message);
                }
                catch (EndOfStreamException)
                {
                    return;
                }
                catch (IOException ex)
                {
                    Console.WriteLine("Ошибка файла: " + ex.Message);
                }
                catch (UnauthorizedAccessException ex)
                {
                    Console.WriteLine("Нет доступа: " + ex.Message);
                }
            }
        }
    }
}