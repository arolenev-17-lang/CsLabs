using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace sem_1_lab11_inventory_stacks
{
    public sealed class ItemStack
{
    public string Item { get; }
    public int Count { get; }

    public ItemStack(string item, int count)
    {
        if (string.IsNullOrWhiteSpace(item))
        {
            throw new ArgumentException("Введите название предмета.");
        }
        if (count <= 0)
        {
            throw new ArgumentException("В стопке должен быть хотя бы один предмет.");
        }
        Item = item.Trim();
        Count = count;
    }

    public static ItemStack operator +(ItemStack first, ItemStack second)
    {
        if (!string.Equals(first.Item, second.Item, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Объединять можно только одинаковые предметы.");
        }
        return new ItemStack(first.Item, checked(first.Count + second.Count));
    }

    public static ItemStack operator -(ItemStack stack, int amount)
    {
        if (amount < 0 || amount >= stack.Count)
        {
            throw new ArgumentException("После вычитания должна остаться непустая стопка. Количество не может быть отрицательным.");
        }
        return new ItemStack(stack.Item, stack.Count - amount);
    }

    public List<ItemStack> Split(int parts)
    {
        if (parts < 2 || parts > Count)
        {
            throw new ArgumentException("Нужно не меньше двух частей и хотя бы по одному предмету в каждой.");
        }

        int perPart = Count / parts;
        List<ItemStack> result = new List<ItemStack>();
        result.Add(this - perPart * (parts - 1));
        for (int i = 1; i < parts; i++)
        {
            result.Add(new ItemStack(Item, perPart));
        }
        return result;
    }

    public static bool operator ==(ItemStack? first, ItemStack? second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }
        if (first is null || second is null)
        {
            return false;
        }
        return first.Count == second.Count &&
               string.Equals(first.Item, second.Item, StringComparison.OrdinalIgnoreCase);
    }

    public static bool operator !=(ItemStack? first, ItemStack? second)
    {
        return !(first == second);
    }

    public override bool Equals(object? obj)
    {
        return obj is ItemStack stack && this == stack;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Item), Count);
    }

    public override string ToString()
    {
        return $"{Item} x{Count}";
    }
}

public class Inventory
{
    private readonly List<ItemStack> stacks = new List<ItemStack>();

    public int Count
    {
        get { return stacks.Count; }
    }

    public ItemStack GetStack(int index)
    {
        return stacks[index];
    }

    public void Add(string item, int count)
    {
        stacks.Add(new ItemStack(item, count));
    }

    public void Merge(int first, int second)
    {
        if (first == second)
        {
            throw new InvalidOperationException("Выберите две разные стопки.");
        }
        ItemStack merged = stacks[first] + stacks[second];
        stacks[first] = merged;
        stacks.RemoveAt(second);
    }

    public void Split(int index, int parts)
    {
        List<ItemStack> result = stacks[index].Split(parts);
        stacks.RemoveAt(index);
        stacks.InsertRange(index, result);
    }

    public static Inventory Load(string path)
    {
        Inventory inventory = new Inventory();
        string[] lines = File.ReadAllLines(path, Encoding.UTF8);
        for (int i = 0; i < lines.Length; i++)
        {
            string[] fields = lines[i].Split('|');
            if (fields.Length != 2 || string.IsNullOrWhiteSpace(fields[0]) ||
                !int.TryParse(fields[1], out int count) || count <= 0)
            {
                throw new FormatException("Ошибка в строке " + (i + 1) + ". Ожидается предмет|количество.");
            }
            inventory.Add(fields[0], count);
        }
        return inventory;
    }
}

internal static class Menu
{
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

    private static int ReadIndex(Inventory inventory, string prompt)
    {
        while (true)
        {
            int number = ReadNumber(prompt);
            if (number >= 1 && number <= inventory.Count)
            {
                return number - 1;
            }
            Console.WriteLine($"Введите номер от 1 до {inventory.Count}.");
        }
    }

    private static void ShowStacks(Inventory inventory)
    {
        if (inventory.Count == 0)
        {
            Console.WriteLine("Инвентарь пуст.");
            return;
        }
        for (int i = 0; i < inventory.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {inventory.GetStack(i)}");
        }
    }

    public static void Run(Inventory inventory)
    {
        while (true)
        {
            Console.WriteLine("1 — Создать стопку     2 — Объединить стопки");
            Console.WriteLine("3 — Разделить стопку   4 — Сравнить стопки");
            Console.WriteLine("5 — Показать все       0 — Выход");
            string choice = ReadText("Команда: ");
            if (choice == "0")
            {
                return;
            }

            try
            {
                RunCommand(choice, inventory);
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
                Console.WriteLine("Общее количество не помещается в int.");
            }
        }
    }

    private static void RunCommand(string choice, Inventory inventory)
    {
        switch (choice)
        {
            case "1":
                string item = ReadText("Название предмета: ");
                int count = ReadNumber("Количество: ");
                inventory.Add(item, count);
                Console.WriteLine("Стопка создана.");
                break;
            case "2":
            case "3":
            case "4":
                ShowStacks(inventory);
                if (inventory.Count == 0)
                {
                    return;
                }
                if (choice == "2" && inventory.Count < 2)
                {
                    Console.WriteLine("Для объединения нужны две стопки.");
                    return;
                }
                int first = ReadIndex(inventory, "Номер стопки: ");
                if (choice == "3")
                {
                    inventory.Split(first, ReadNumber("На сколько частей разделить: "));
                    ShowStacks(inventory);
                    return;
                }
                int second = ReadIndex(inventory, "Номер второй стопки: ");
                if (choice == "2")
                {
                    inventory.Merge(first, second);
                    ShowStacks(inventory);
                }
                else if (inventory.GetStack(first) == inventory.GetStack(second))
                {
                    Console.WriteLine("Стопки равны.");
                }
                else
                {
                    Console.WriteLine("Стопки различаются.");
                }
                break;
            case "5":
                ShowStacks(inventory);
                break;
            default:
                Console.WriteLine("Неизвестная команда.");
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
            Inventory inventory = Inventory.Load("stacks.txt");
            Menu.Run(inventory);
        }
        catch (EndOfStreamException)
        {
            return;
        }
        catch (IOException error)
        {
            Console.WriteLine("Ошибка чтения stacks.txt: " + error.Message);
        }
        catch (UnauthorizedAccessException)
        {
            Console.WriteLine("Нет доступа к stacks.txt.");
        }
        catch (FormatException error)
        {
            Console.WriteLine(error.Message);
        }
    }
}
}