using System.Globalization;
using System.Text;

namespace Prakt2_Delivery;

public class DeliveryException : Exception
{
    public DeliveryException(string message) : base(message) { }
}

public abstract class DeliveryMethod : IComparable<DeliveryMethod>
{
    private string _name = "";
    private double _ratePerKg;

    public string Name
    {
        get => _name;
        set => _name = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new DeliveryException("Назва не може бути порожньою.");
    }

    public double RatePerKg
    {
        get => _ratePerKg;
        set => _ratePerKg = ValidateNonNegative(value, "Ставка за кг");
    }

    protected DeliveryMethod(string name, double ratePerKg)
    {
        Name = name;
        RatePerKg = ratePerKg;
    }

    public abstract double CalculateCost(double weightKg);

    public double ReferenceCost => CalculateCost(1);

    public int CompareTo(DeliveryMethod? other) =>
        other == null ? 1 : ReferenceCost.CompareTo(other.ReferenceCost);

    public virtual string Describe() =>
        $"{Name}: ставка {RatePerKg:F2} грн/кг";

    protected static double ValidateNonNegative(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
            throw new DeliveryException($"{name}: значення має бути >= 0.");
        return value;
    }
}

public class StandardDelivery : DeliveryMethod
{
    public StandardDelivery(string name, double ratePerKg)
        : base(name, ratePerKg) { }

    public override double CalculateCost(double weightKg)
    {
        ValidateNonNegative(weightKg, "Вага");
        return ValidateNonNegative(weightKg * RatePerKg, "Вартість");
    }

    public override string Describe() => "Стандартна | " + base.Describe();
}

public class ExpressDelivery : DeliveryMethod
{
    private double _speedMultiplier;
    private double _surcharge;

    public double SpeedMultiplier
    {
        get => _speedMultiplier;
        set
        {
            if (!double.IsFinite(value) || value <= 0)
                throw new DeliveryException("Множник має бути > 0.");
            _speedMultiplier = value;
        }
    }

    public double Surcharge
    {
        get => _surcharge;
        set => _surcharge = ValidateNonNegative(value, "Надбавка");
    }

    public ExpressDelivery(string name, double ratePerKg,
                           double speedMultiplier, double surcharge)
        : base(name, ratePerKg)
    {
        SpeedMultiplier = speedMultiplier;
        Surcharge = surcharge;
    }

    public override double CalculateCost(double weightKg)
    {
        ValidateNonNegative(weightKg, "Вага");
        return ValidateNonNegative(
            weightKg * RatePerKg * SpeedMultiplier + Surcharge, "Вартість");
    }

    public override string Describe() => "Експрес | " + base.Describe()
        + $"; множник {SpeedMultiplier:F2}; надбавка {Surcharge:F2} грн";
}

class Program
{
    static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
        var methods = new List<DeliveryMethod>
        {
            new ExpressDelivery("Експрес", 35, 1.5, 50),
            new StandardDelivery("Економ", 25),
            new StandardDelivery("Стандарт", 40)
        };

        while (true)
        {
            Console.WriteLine("\n====== Способи доставки ======");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Додати спосіб доставки");
            Console.WriteLine("3. Розрахувати вартість");
            Console.WriteLine("4. Показати довідник");
            Console.WriteLine("5. Сортувати за вартістю для 1 кг");
            Console.Write("Оберіть пункт: ");

            try
            {
                switch (Console.ReadLine())
                {
                    case null:
                    case "1":
                        Console.WriteLine("Роботу завершено.");
                        return;
                    case "2": AddMethod(methods); break;
                    case "3": Calculate(methods); break;
                    case "4": Show(methods); break;
                    case "5":
                        methods.Sort();
                        Console.WriteLine("Відсортовано за зростанням.");
                        Show(methods);
                        break;
                    default:
                        Console.WriteLine("Некоректний пункт меню.");
                        break;
                }
            }
            catch (DeliveryException ex)
            {
                Console.WriteLine($"Помилка: {ex.Message}");
            }
        }
    }

    static void Show(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
            Console.WriteLine("Довідник порожній.");

        int i = 1;
        foreach (DeliveryMethod method in methods)
        {
            Console.WriteLine($"{i++}. {method.Describe()}");
            Console.WriteLine($"   Вартість 1 кг: {method.ReferenceCost:F2} грн");
        }
    }

    static void AddMethod(List<DeliveryMethod> methods)
    {
        Console.Write("Тип (1 — стандартна, 2 — експрес): ");
        string? type = Console.ReadLine();
        if (type != "1" && type != "2")
        {
            Console.WriteLine("Невідомий тип.");
            return;
        }

        Console.Write("Назва: ");
        string name = Console.ReadLine() ?? "";
        if (!TryReadDouble("Ставка (грн/кг): ", out double rate))
            return;

        DeliveryMethod method;
        if (type == "1")
            method = new StandardDelivery(name, rate);
        else
        {
            if (!TryReadDouble("Множник швидкості: ", out double multiplier)
                || !TryReadDouble("Надбавка (грн): ", out double surcharge))
                return;
            method = new ExpressDelivery(name, rate, multiplier, surcharge);
        }

        // Перевірка обчислення для контрольної ваги перед додаванням.
        _ = method.ReferenceCost;
        methods.Add(method);
        Console.WriteLine("Спосіб доставки додано.");
    }

    static void Calculate(List<DeliveryMethod> methods)
    {
        if (methods.Count == 0)
        {
            Console.WriteLine("Довідник порожній.");
            return;
        }
        Show(methods);
        Console.Write("Номер способу: ");
        if (!int.TryParse(Console.ReadLine(), out int index)
            || index < 1 || index > methods.Count)
        {
            Console.WriteLine("Некоректний номер.");
            return;
        }
        if (!TryReadDouble("Вага посилки (кг): ", out double weight))
            return;

        DeliveryMethod method = methods[index - 1];
        Console.WriteLine($"Вартість доставки: {method.CalculateCost(weight):F2} грн");
    }

    static bool TryReadDouble(string prompt, out double value)
    {
        Console.Write(prompt);
        string text = (Console.ReadLine() ?? "").Replace(',', '.');
        if (double.TryParse(text, NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) && double.IsFinite(value))
            return true;

        Console.WriteLine("Помилка: введіть коректне число.");
        return false;
    }
}
