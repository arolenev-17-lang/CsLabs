using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            string[] lines = File.ReadAllLines("tree.txt");
            Console.WriteLine(TreeBuilder.BuildTree(lines));
        }
        catch (FormatException error)
        {
            Console.WriteLine("Ошибка в описании дерева: " + error.Message);
        }
        catch (IOException error)
        {
            Console.WriteLine("Ошибка чтения tree.txt: " + error.Message);
        }
        catch (UnauthorizedAccessException)
        {
            Console.WriteLine("Нет доступа к tree.txt.");
        }
    }
}

internal class Folder
{
    public string Name { get; }
    public List<Folder> Children { get; } = new List<Folder>();

    public Folder(string name)
    {
        Name = name;
    }
}

public static class TreeBuilder
{
    public static string BuildTree(string[] lines)
    {
        if (lines.Length == 0 || string.IsNullOrWhiteSpace(lines[0]))
        {
            throw new FormatException("В первой строке должно быть имя корневого каталога.");
        }

        Folder root = new Folder(lines[0].Trim());
        int lineIndex = 1;
        ReadChildren(root, lines, ref lineIndex, true);

        StringBuilder result = new StringBuilder(root.Name);
        // В заготовке цикл i <= _depth добавлял отступ даже на глубине 0
        // У первых ветвей под корнем отступ пустой
        WriteChildren(root, "", result);
        return result.ToString();
    }

    private static void ReadChildren(Folder parent, string[] lines, ref int lineIndex, bool isRoot)
    {
        while (lineIndex < lines.Length)
        {
            string line = lines[lineIndex].Trim();
            // В заготовке на пустой строке _lineIndex += 2 пропускал и следующую строку
            // Здесь сдвиг один для всех случаев: прочитали строку, перешли к следующей
            lineIndex++;

            if (line == "")
            {
                continue;
            }

            if (line == "END")
            {
                if (isRoot)
                {
                    throw new FormatException("Лишний END в строке " + lineIndex + ".");
                }
                return;
            }

            if (!line.StartsWith("BEGIN ", StringComparison.Ordinal))
            {
                throw new FormatException("Ожидался BEGIN с именем каталога или END в строке " + lineIndex + ".");
            }

            // в строке "BEGIN B" пробел имеет индекс 5. Substring(5) возвращал " B"
            // Пропускаем весь префикс "BEGIN ", включая пробел.
            string name = line.Substring("BEGIN ".Length).Trim();
            Folder child = new Folder(name);
            parent.Children.Add(child);
            // BEGIN C => вызов для C => END => возврат к B. Индекс общий благодаря ref
            // Если после возврата снова сделать lineIndex++, можно пропустить BEGIN D.
            ReadChildren(child, lines, ref lineIndex, false);
        }

        if (!isRoot)
        {
            throw new FormatException("Пропущен END для каталога " + parent.Name + ".");
        }
    }

    private static void WriteChildren(Folder parent, string indent, StringBuilder result)
    {
        for (int i = 0; i < parent.Children.Count; i++)
        {
            Folder child = parent.Children[i];
            result.AppendLine();
            result.Append(indent);

            // У B и E одна глубина, но B имеет соседа справа в списке, а E завершает список
            // Постоянный символ ├─ давал ошибку на E. Выбираем ветвь по индексу ребёнка
            if (i == parent.Children.Count - 1)
            {
                result.Append("└─" + child.Name);
                // После последнего ребёнка ветвь закончилась: ниже оставляем два пробела
                WriteChildren(child, indent + "  ", result);
            }
            else
            {
                result.Append("├─" + child.Name);
                // После B ещё будет E: перед C и D продолжаем линию │ от корня
                WriteChildren(child, indent + "│ ", result);
            }
        }
    }
}
