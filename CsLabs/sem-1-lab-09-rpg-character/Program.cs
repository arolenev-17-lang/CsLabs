using System;
using System.IO;

namespace sem_1_lab_09_rpg_character
{
    class Character
    {
        public string Name { get; }
        public string Class { get; }
        public int MaxHP { get; }
        public int Strength { get; }
        public int Defense { get; }

        public int HP { get;  set; }
        public int Level { get; set; }
        public int XP { get; set; }
        public int Gold { get;  set; }

        public Character(string name, string characterClass, int maxHP,
                         int level, int xp, int gold, int strength, int defense)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Имя персонажа не может быть пустым.");

            if (string.IsNullOrWhiteSpace(characterClass))
                throw new ArgumentException("Класс персонажа не может быть пустым.");

            if (maxHP <= 0)
                throw new ArgumentException("Максимальное здоровье должно быть больше нуля.");

            if (level < 1)
                throw new ArgumentException("Начальный уровень должен быть не меньше 1.");

            if (xp < 0 || gold < 0 || strength < 0 || defense < 0)
                throw new ArgumentException("Опыт, золото, сила и защита не могут быть отрицательными.");

            Name = name.Trim();
            Class = characterClass.Trim();
            MaxHP = maxHP;
            HP = maxHP;
            Level = level;
            XP = xp;
            Gold = gold;
            Strength = strength;
            Defense = defense;
        }

        public void ShowInfo()
        {
            Console.WriteLine($"Имя: {Name}");
            Console.WriteLine($"Класс: {Class}");
            Console.WriteLine($"Уровень: {Level}");
            Console.WriteLine($"Опыт: {XP}");
            Console.WriteLine($"Здоровье: {HP}/{MaxHP}");
            Console.WriteLine($"Золото: {Gold}");
            Console.WriteLine($"Сила: {Strength}");
            Console.WriteLine($"Защита: {Defense}");
        }

        private static void CheckAmount(int amount)
        {
            if (amount <= 0)
                throw new ArgumentException("Количество должно быть больше нуля.");
        }

        public void TakeDamage(int damage)
        {
            CheckAmount(damage);
            HP -= Math.Min(damage, HP);
        }

        public void Heal(int amount)
        {
            CheckAmount(amount);

            if (HP == MaxHP)
                throw new InvalidOperationException("Здоровье уже полностью восстановлено.");

            int missingHP = MaxHP - HP;
            HP += Math.Min(amount, missingHP);
        }

        public void AddExperience(int amount)
        {
            CheckAmount(amount);
            XP = checked(XP + amount);
        }

        public void AddGold(int amount)
        {
            CheckAmount(amount);
            Gold = checked(Gold + amount);
        }

        public void SpendGold(int amount)
        {
            CheckAmount(amount);

            if (amount > Gold)
                throw new InvalidOperationException($"Недостаточно золота. В наличии: {Gold}.");

            Gold -= amount;
        }

        public void LevelUp()
        {
            Level = checked(Level + 1);
        }
    }

    public class Business
    {
        private static int ParseStat(string text, string statName)
        {
            if (!int.TryParse(text, out int value))
                throw new FormatException($"Поле «{statName}» должно содержать целое число.");

            return value;
        }

        private static Character LoadCharacter(string filePath)
        {
            string fileContents = File.ReadAllText(filePath);
            string[] charInfo = fileContents.TrimEnd('\r', '\n').Split('|');

            if (charInfo.Length != 8)
                throw new FormatException($"Ожидалось 8 полей через |, получено: {charInfo.Length}.");

            if (fileContents.TrimEnd('\r', '\n').Contains('\n') ||
                fileContents.TrimEnd('\r', '\n').Contains('\r'))
                throw new FormatException("Данные персонажа должны занимать одну строку.");

            string name = charInfo[0];
            string characterClass = charInfo[1];
            int maxHP = ParseStat(charInfo[2], "Максимальное здоровье");
            int level = ParseStat(charInfo[3], "Уровень");
            int xp = ParseStat(charInfo[4], "Опыт");
            int gold = ParseStat(charInfo[5], "Золото");
            int strength = ParseStat(charInfo[6], "Сила");
            int defense = ParseStat(charInfo[7], "Защита");

            return new Character(name, characterClass, maxHP, level,
                                 xp, gold, strength, defense);
        }

        static void Main()
        {
            string filePath = Path.GetFullPath("character.txt");
            Character character;

            try
            {
                character = LoadCharacter(filePath);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Файл не найден: {filePath}");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine($"Нет доступа к файлу: {filePath}");
                return;
            }
            catch (IOException error)
            {
                Console.WriteLine($"Ошибка чтения файла: {error.Message}");
                return;
            }
            catch (FormatException error)
            {
                Console.WriteLine($"Ошибка формата файла: {error.Message}");
                return;
            }
            catch (ArgumentException error)
            {
                Console.WriteLine($"Ошибка в данных персонажа: {error.Message}");
                return;
            }

            string menuLine = "==============================================";
            string inputLine = "----------------------------------------------";

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine(menuLine);
                Console.WriteLine($"           МЕНЮ ПЕРСОНАЖА: {character.Name}");
                Console.WriteLine(menuLine);
                Console.WriteLine("1 - Показать информацию о персонаже");
                Console.WriteLine("2 - Получить урон");
                Console.WriteLine("3 - Восстановить здоровье");
                Console.WriteLine("4 - Получить опыт");
                Console.WriteLine("5 - Получить золото");
                Console.WriteLine("6 - Потратить золото");
                Console.WriteLine("7 - Повысить уровень");
                Console.WriteLine("0 - Выход");
                Console.WriteLine(menuLine);

                Console.WriteLine(inputLine);
                Console.Write("Введите номер команды: ");
                string? input = Console.ReadLine();
                Console.WriteLine(inputLine);

                if (input == null)
                    return;

                if (!int.TryParse(input, out int number))
                {
                    Console.WriteLine("Номер команды должен быть целым числом.");
                    continue;
                }

                if (number < 0 || number > 7)
                {
                    Console.WriteLine("Нет такой команды.");
                    continue;
                }

                int amount = 0;
                if (number >= 2 && number <= 6)
                {
                    Console.Write("Введите количество: ");
                    string? amountInput = Console.ReadLine();
                    Console.WriteLine(inputLine);

                    if (amountInput == null)
                        return;

                    if (!int.TryParse(amountInput, out amount))
                    {
                        Console.WriteLine("Количество должно быть целым числом.");
                        continue;
                    }
                }

                try
                {
                    switch (number)
                    {
                        case 0:
                            return;

                        case 1:
                            character.ShowInfo();
                            break;

                        case 2:
                            character.TakeDamage(amount);
                            Console.WriteLine($"Здоровье: {character.HP}/{character.MaxHP}");
                            break;

                        case 3:
                            character.Heal(amount);
                            Console.WriteLine($"Здоровье: {character.HP}/{character.MaxHP}");
                            break;

                        case 4:
                            character.AddExperience(amount);
                            Console.WriteLine($"Опыт: {character.XP}");
                            break;

                        case 5:
                            character.AddGold(amount);
                            Console.WriteLine($"Золото: {character.Gold}");
                            break;

                        case 6:
                            character.SpendGold(amount);
                            Console.WriteLine($"Осталось золота: {character.Gold}");
                            break;

                        case 7:
                            character.LevelUp();
                            Console.WriteLine($"Новый уровень: {character.Level}");
                            break;
                    }
                }
                catch (ArgumentException error)
                {
                    Console.WriteLine(error.Message);
                }
                catch (InvalidOperationException error)
                {
                    Console.WriteLine(error.Message);
                }
                catch (OverflowException)
                {
                    Console.WriteLine("Результат слишком велик для типа int.");
                }
            }
        }
    }
}