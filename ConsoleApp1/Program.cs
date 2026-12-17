using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ConsoleApp1
{
    internal static class Program
    {
        static void Main(string[] args)
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = new UTF8Encoding(false);

            if (args.Length > 0)
            {
                RunTask(args[0]);
                return;
            }

            while (true)
            {
                Console.WriteLine("1. Цепочка двузначных чисел");
                Console.WriteLine("2. Обратная польская запись");
                Console.WriteLine("3. Анаграммы");
                Console.WriteLine("4. Лабиринт");
                Console.WriteLine("5. Семь SQL-запросов");
                Console.WriteLine("0. Выход");
                Console.Write("Выберите номер задания: ");
                string choice = Console.ReadLine()?.Trim();
                if (choice == null || choice == "0") return;

                try
                {
                    RunTask(choice);
                }
                catch (Exception ex) when (ex is FormatException || ex is OverflowException || ex is IndexOutOfRangeException)
                {
                    Console.WriteLine("Проверьте формат входных данных и повторите попытку.");
                }

                Console.WriteLine();
                if (!Console.IsInputRedirected)
                {
                    Console.Write("Нажмите Enter, чтобы вернуться в меню...");
                    if (Console.ReadLine() == null) return;
                    Console.WriteLine();
                }
            }
        }

        static void RunTask(string choice)
        {
            switch (choice)
            {
                case "1": FindChain(); break;
                case "2": Console.WriteLine(Calculate()); break;
                case "3": CheckAnagram(); break;
                case "4": SolveMaze(); break;
                case "5":
                    string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Airlines.sql");
                    Console.WriteLine(File.ReadAllText(file));
                    break;
                default: Console.WriteLine("Введите номер от 0 до 5."); break;
            }
        }

        static string[] ReadWords()
        {
            return (Console.ReadLine() ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }

        // 1. Все числа одной цепочки имеют одинаковое произведение цифр.
        static void FindChain()
        {
            var chain = ReadWords()
                .Select(int.Parse)
                .GroupBy(n => (n / 10) * (n % 10))
                .OrderByDescending(group => group.Count())
                .FirstOrDefault();

            if (chain != null)
                Console.WriteLine(chain.Count() + " " + string.Join(" ", chain));
        }

        // 2. Для каждой операции берём из стека сначала правый операнд.
        static string Calculate()
        {
            var stack = new Stack<double>();
            var culture = CultureInfo.InvariantCulture;

            foreach (string token in ReadWords())
            {
                if (!double.TryParse(token, NumberStyles.Float, culture, out double value))
                {
                    if (stack.Count < 2) return "NULL";
                    double b = stack.Pop();
                    double a = stack.Pop();

                    switch (token)
                    {
                        case "+": value = a + b; break;
                        case "-":
                        case "−": value = a - b; break;
                        case "*": value = a * b; break;
                        case "/":
                            if (b == 0) return "NULL";
                            value = a / b;
                            break;
                        case "^":
                        case "∧": value = Math.Pow(a, b); break;
                        default: return "NULL";
                    }
                }

                if (double.IsNaN(value) || double.IsInfinity(value)) return "NULL";
                stack.Push(value);
            }

            return stack.Count == 1 ? stack.Pop().ToString(culture) : "NULL";
        }

        // 3. После сортировки у анаграмм совпадают все символы, включая повторы.
        static void CheckAnagram()
        {
            string first = Console.ReadLine() ?? "";
            string second = Console.ReadLine() ?? "";
            bool result = first != second && first.OrderBy(c => c).SequenceEqual(second.OrderBy(c => c));
            Console.WriteLine(result ? "YES" : "NO");
        }

        static (int row, int col) ReadPair()
        {
            var words = ReadWords();
            return (int.Parse(words[0]), int.Parse(words[1]));
        }

        // 4. Поиск в глубину. Координаты считаются от нуля.
        static void SolveMaze()
        {
            var (rows, cols) = ReadPair();
            var maze = new string[rows][];
            for (int i = 0; i < rows; i++)
                maze[i] = ReadWords();

            var start = ReadPair();
            var finish = ReadPair();

            bool IsFree(int r, int c)
            {
                return r >= 0 && r < rows && c >= 0 && c < cols && maze[r][c] == "0";
            }

            if (!IsFree(start.row, start.col) || !IsFree(finish.row, finish.col))
            {
                Console.WriteLine("None");
                return;
            }

            var cells = new Stack<(int row, int col)>();
            var previous = new (int row, int col)[rows, cols];
            var directions = new[] { (-1, 0), (1, 0), (0, -1), (0, 1) };
            cells.Push(start);
            maze[start.row][start.col] = "1";

            while (cells.Count > 0)
            {
                var current = cells.Pop();
                if (current == finish)
                {
                    // Идём от финиша к старту, затем печатаем путь в прямом порядке.
                    var path = new Stack<(int row, int col)>();
                    while (current != start)
                    {
                        path.Push(current);
                        current = previous[current.row, current.col];
                    }
                    path.Push(start);
                    foreach (var point in path)
                        Console.WriteLine($"({point.row},{point.col})");
                    return;
                }

                foreach (var (dr, dc) in directions)
                {
                    int r = current.row + dr;
                    int c = current.col + dc;
                    if (!IsFree(r, c)) continue;

                    maze[r][c] = "1"; // Уже посещённую клетку пропускаем.
                    previous[r, c] = current;
                    cells.Push((r, c));
                }
            }

            Console.WriteLine("None");
        }
    }
}
