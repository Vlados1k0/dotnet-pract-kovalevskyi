using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace Prakt4_Grades;

public record Student(string Name, string Group);
public record Grade(string StudentName, string Subject, int Score);
public record Rating(string Name, string Group, double? Average, int Count);

class Program
{
    static readonly List<Student> Students = new()
    {
        new("Бондар Андрій", "3ПІ-24б"),
        new("Гнатюк Олена", "3ПІ-24б"),
        new("Кравець Ірина", "3ПІ-24б"),
        new("Левченко Максим", "3ПІ-24б"),
        new("Мельник Анна", "3ПІ-24б"),
        new("Олійник Богдан", "4ПІ-24б"),
        new("Романюк Софія", "4ПІ-24б"),
        new("Савчук Денис", "4ПІ-24б"),
        new("Шевчук Марія", "4ПІ-24б")
    };

    static List<Grade> grades = new();
    static bool isLoaded;

    static async Task Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        while (true)
        {
            Console.WriteLine("\n====== Зведена відомість успішності ======");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Завантажити одночасно (Task.WhenAll)");
            Console.WriteLine("3. Завантажити послідовно");
            Console.WriteLine("4. Рейтинг студентів");
            Console.WriteLine("5. Середній бал у групах за предметами");
            Console.WriteLine("6. Боржники");
            Console.WriteLine("7. Студенти групи за порогом");
            Console.WriteLine("8. Зберегти рейтинг у JSON");
            Console.Write("Оберіть пункт: ");

            switch (Console.ReadLine())
            {
                case null:
                case "1":
                    Console.WriteLine("Роботу завершено.");
                    return;
                case "2": await LoadAsync(true); break;
                case "3": await LoadAsync(false); break;
                case "4": if (EnsureLoaded()) ShowRating(); break;
                case "5": if (EnsureLoaded()) ShowGroupAverages(); break;
                case "6": if (EnsureLoaded()) ShowDebtors(); break;
                case "7": if (EnsureLoaded()) FilterByThreshold(); break;
                case "8": if (EnsureLoaded()) await ExportAsync(); break;
                default:
                    Console.WriteLine("Некоректний пункт меню.");
                    break;
            }
        }
    }

    // null у масиві означає, що кафедра не надала оцінку.
    static async Task<List<Grade>> LoadGradesAsync(
        string subject, int delayMs, int?[] scores)
    {
        await Task.Delay(delayMs);
        var result = new List<Grade>();

        for (int i = 0; i < scores.Length; i++)
            if (scores[i] is int score)
                result.Add(new Grade(Students[i].Name, subject, score));

        Console.WriteLine($"{subject}: завантажено {result.Count} оцінок.");
        return result;
    }

    static async Task LoadAsync(bool parallel)
    {
        var sources = new (string Subject, int Delay, int?[] Scores)[]
        {
            ("Вища математика", 1000, new int?[] { 90, 78, 53, 82, 95, 68, 88, 55, null }),
            ("Програмування", 1400, new int?[] { 92, 85, 65, 83, 96, null, 89, 58, null }),
            ("Англійська мова", 1800, new int?[] { 88, 71, null, 80, 94, 75, 87, 70, null })
        };

        var timer = Stopwatch.StartNew();
        var all = new List<Grade>();

        if (parallel)
        {
            var tasks = sources.Select(s =>
                LoadGradesAsync(s.Subject, s.Delay, s.Scores));
            var results = await Task.WhenAll(tasks);
            all = results.SelectMany(x => x).ToList();
        }
        else
        {
            foreach (var source in sources)
                all.AddRange(await LoadGradesAsync(
                    source.Subject, source.Delay, source.Scores));
        }

        timer.Stop();
        grades = all;
        isLoaded = true;
        Console.WriteLine($"Разом: {grades.Count} оцінки; час: {timer.ElapsedMilliseconds} мс.");
    }

    static bool EnsureLoaded()
    {
        if (isLoaded) return true;
        Console.WriteLine("Спочатку завантажте оцінки (пункт 2 або 3).");
        return false;
    }

    static List<Rating> BuildRating() =>
        Students.GroupJoin(grades,
            student => student.Name,
            grade => grade.StudentName,
            (student, items) => new Rating(
                student.Name, student.Group,
                items.Any() ? items.Average(g => g.Score) : null,
                items.Count()))
        .OrderByDescending(r => r.Average)
        .ThenBy(r => r.Name)
        .ToList();

    static void ShowRating()
    {
        Console.WriteLine("--- Рейтинг студентів ---");
        foreach (Rating r in BuildRating())
        {
            string score = r.Average.HasValue
                ? $"{r.Average.Value:F2}" : "немає оцінок";
            Console.WriteLine($"{r.Name,-18} {r.Group,-9} {score}");
        }
    }

    static void ShowGroupAverages()
    {
        var result = grades.Join(Students, g => g.StudentName, s => s.Name,
            (g, s) => new { s.Group, g.Subject, g.Score })
            .GroupBy(x => new { x.Group, x.Subject })
            .Select(g => new { g.Key.Group, g.Key.Subject,
                               Average = g.Average(x => x.Score) })
            .OrderBy(x => x.Group).ThenBy(x => x.Subject);

        Console.WriteLine("--- Середні бали за групами і предметами ---");
        foreach (var row in result)
            Console.WriteLine($"{row.Group} | {row.Subject}: {row.Average:F2}");
    }

    static void ShowDebtors()
    {
        var debtors = Students.GroupJoin(grades, s => s.Name, g => g.StudentName,
            (s, items) => new { Student = s, Grades = items })
            .Where(x => x.Grades.Any(g => g.Score < 60));

        Console.WriteLine("--- Боржники ---");
        if (!debtors.Any())
            Console.WriteLine("Боржників немає.");
        foreach (var row in debtors)
        {
            string debts = string.Join(", ", row.Grades.Where(g => g.Score < 60)
                .Select(g => $"{g.Subject} ({g.Score})"));
            Console.WriteLine($"{row.Student.Name}: {debts}");
        }
    }

    static void FilterByThreshold()
    {
        Console.Write("Назва групи: ");
        string group = (Console.ReadLine() ?? "").Trim();
        if (!Students.Any(s => s.Group.Equals(group, StringComparison.OrdinalIgnoreCase)))
        {
            Console.WriteLine("Групу не знайдено.");
            return;
        }

        Console.Write("Мінімальний середній бал (0–100): ");
        if (!int.TryParse(Console.ReadLine(), out int threshold)
            || threshold < 0 || threshold > 100)
        {
            Console.WriteLine("Некоректний поріг.");
            return;
        }

        var result = BuildRating()
            .Where(r => r.Group.Equals(group, StringComparison.OrdinalIgnoreCase)
                && r.Average.HasValue && r.Average.Value >= threshold).ToList();

        if (result.Count == 0) Console.WriteLine("Студентів не знайдено.");
        foreach (Rating row in result)
            Console.WriteLine($"{row.Name}: {row.Average:F2}");
    }

    static async Task ExportAsync()
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
            };
            string json = JsonSerializer.Serialize(BuildRating(), options);
            await File.WriteAllTextAsync("rating.json", json);
            Console.WriteLine("Рейтинг збережено у rating.json.");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Помилка запису: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Немає доступу до файлу: {ex.Message}");
        }
    }
}
