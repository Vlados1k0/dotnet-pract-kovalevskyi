using System.Globalization;
using System.Text;

namespace Prakt1_Calculator;

class Program
{
    static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
        var history = new List<string>();

        while (true)
        {
            Console.WriteLine("\n====== Калькулятор виразів ======");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Обчислити вираз");
            Console.WriteLine("3. Показати історію");
            Console.Write("Оберіть пункт: ");
            string? choice = Console.ReadLine();

            switch (choice)
            {
                case null:
                case "1":
                    Console.WriteLine("Роботу завершено.");
                    return;
                case "2":
                    ReadExpression(history);
                    break;
                case "3":
                    ShowHistory(history);
                    break;
                default:
                    Console.WriteLine("Некоректний пункт меню.");
                    break;
            }
        }
    }

    static void ReadExpression(List<string> history)
    {
        Console.Write("Введіть вираз (наприклад, 12 + 7): ");
        string? input = Console.ReadLine();

        if (!TryParseExpression(input, out double a, out char op,
                                out double b))
        {
            Console.WriteLine("Помилка: потрібно ввести число оператор число.");
            return;
        }

        if (!TryCalculate(a, op, b, out double result, out string error))
        {
            Console.WriteLine($"Помилка: {error}");
            return;
        }

        string entry = $"{Format(a)} {op} {Format(b)} = {Format(result)}";
        history.Add(entry);
        Console.WriteLine($"Результат: {entry}");
    }

    static bool TryParseExpression(string? input, out double a,
                                   out char op, out double b)
    {
        a = b = 0;
        op = ' ';
        string[] parts = (input ?? "").Split(
            (char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 3 || parts[1].Length != 1)
            return false;

        op = parts[1][0];
        return TryReadNumber(parts[0], out a)
            && TryReadNumber(parts[2], out b);
    }

    static bool TryReadNumber(string text, out double value)
    {
        return double.TryParse(text.Replace(',', '.'),
            NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }

    static bool TryCalculate(double a, char op, double b,
                             out double result, out string error)
    {
        result = 0;
        error = "";
        switch (op)
        {
            case '+': result = a + b; break;
            case '-': result = a - b; break;
            case '*': result = a * b; break;
            case '/':
                if (b == 0)
                {
                    error = "ділення на нуль неможливе.";
                    return false;
                }
                result = a / b;
                break;
            default:
                error = "непідтримувана операція.";
                return false;
        }

        if (!double.IsFinite(result))
        {
            error = "результат виходить за межі типу double.";
            return false;
        }
        return true;
    }

    static string Format(double value) =>
        value.ToString("G12", CultureInfo.InvariantCulture);

    static void ShowHistory(List<string> history)
    {
        Console.WriteLine("\n--- Історія обчислень ---");
        if (history.Count == 0)
            Console.WriteLine("Історія порожня.");
        else
            for (int i = 0; i < history.Count; i++)
                Console.WriteLine($"{i + 1}. {history[i]}");
    }
}
