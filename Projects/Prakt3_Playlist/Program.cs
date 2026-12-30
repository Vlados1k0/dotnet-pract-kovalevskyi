using System.Text;

namespace Prakt3_Playlist;

public interface IPlayable
{
    string Title { get; }
    int DurationSeconds { get; }
}

public class Song : IPlayable
{
    public string Title { get; }
    public string Artist { get; }
    public int DurationSeconds { get; }

    public Song(string title, string artist, int durationSeconds)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist))
            throw new ArgumentException("Назва і виконавець обов'язкові.");
        if (durationSeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));

        Title = title.Trim();
        Artist = artist.Trim();
        DurationSeconds = durationSeconds;
    }

    public override string ToString() =>
        $"{Artist} — {Title} ({DurationSeconds / 60}:{DurationSeconds % 60:D2})";
}

public class TrackStartedEventArgs<T> : EventArgs where T : IPlayable
{
    public T Track { get; }
    public int Position { get; }

    public TrackStartedEventArgs(T track, int position)
    {
        Track = track;
        Position = position;
    }
}

public class Playlist<T> where T : IPlayable
{
    private readonly List<T> _tracks = new();
    private Func<int, int, int>? _nextRule;
    private int _current = -1;

    public int Count => _tracks.Count;
    public int CurrentPosition => _current;

    public event EventHandler<TrackStartedEventArgs<T>>? TrackStarted;

    public void Add(T track) => _tracks.Add(track);

    public int GetTotalDuration() => _tracks.Sum(t => t.DurationSeconds);

    public void ForEach(Action<T> action) => _tracks.ForEach(action);

    public void SetNextTrackRule(Func<int, int, int>? rule) =>
        _nextRule = rule;

    public void Next()
    {
        if (_tracks.Count == 0)
            return;

        int position = _current < 0 ? 0 :
            _nextRule?.Invoke(_current, _tracks.Count)
            ?? (_current + 1) % _tracks.Count;

        if (position < 0 || position >= _tracks.Count)
            throw new InvalidOperationException("Неприпустима позиція треку.");

        _current = position;
        OnTrackStarted(new TrackStartedEventArgs<T>(_tracks[_current], _current));
    }

    protected virtual void OnTrackStarted(TrackStartedEventArgs<T> e) =>
        TrackStarted?.Invoke(this, e);
}

class Program
{
    static void Main()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;

        var playlist = new Playlist<Song>();
        playlist.Add(new Song("Весняний ритм", "Обрій", 185));
        playlist.Add(new Song("Місто вночі", "Ліхтарі", 224));
        playlist.Add(new Song("Новий день", "Хвиля", 198));

        var history = new List<string>();
        playlist.TrackStarted += ShowNowPlaying;
        playlist.TrackStarted += (sender, e) =>
            history.Add($"{e.Position + 1}. {e.Track}");

        string mode = "По порядку";

        while (true)
        {
            Console.WriteLine($"\n====== Музичний плейлист ({mode}) ======");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Додати трек");
            Console.WriteLine("3. Показати плейлист");
            Console.WriteLine("4. Наступний трек");
            Console.WriteLine("5. Обрати режим");
            Console.WriteLine("6. Історія прослуховування");
            Console.Write("Оберіть пункт: ");

            switch (Console.ReadLine())
            {
                case null:
                case "1":
                    Console.WriteLine("Роботу завершено.");
                    return;
                case "2": AddTrack(playlist); break;
                case "3": ShowPlaylist(playlist); break;
                case "4":
                    if (playlist.Count == 0)
                        Console.WriteLine("Плейлист порожній.");
                    else
                        playlist.Next();
                    break;
                case "5": mode = ChooseMode(playlist, mode); break;
                case "6":
                    Console.WriteLine("--- Історія прослуховування ---");
                    if (history.Count == 0)
                        Console.WriteLine("Історія порожня.");
                    else
                        history.ForEach(item => Console.WriteLine(item));
                    break;
                default:
                    Console.WriteLine("Некоректний пункт меню.");
                    break;
            }
        }
    }

    static void ShowNowPlaying(object? sender, TrackStartedEventArgs<Song> e)
    {
        Console.WriteLine($"Зараз грає: {e.Track} (№{e.Position + 1})");
    }

    static void AddTrack(Playlist<Song> playlist)
    {
        Console.Write("Назва треку: ");
        string title = Console.ReadLine() ?? "";
        Console.Write("Виконавець: ");
        string artist = Console.ReadLine() ?? "";
        Console.Write("Тривалість (секунди): ");

        if (!int.TryParse(Console.ReadLine(), out int seconds)
            || seconds <= 0 || seconds > int.MaxValue - playlist.GetTotalDuration()
            || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(artist))
        {
            Console.WriteLine("Некоректні дані треку.");
            return;
        }

        playlist.Add(new Song(title, artist, seconds));
        Console.WriteLine("Трек додано.");
    }

    static void ShowPlaylist(Playlist<Song> playlist)
    {
        Console.WriteLine("--- Плейлист ---");
        int i = 0;
        playlist.ForEach(track =>
        {
            string marker = i == playlist.CurrentPosition ? " [грає]" : "";
            Console.WriteLine($"{++i}. {track}{marker}");
        });

        int total = playlist.GetTotalDuration();
        Console.WriteLine($"Загальна тривалість: {total / 60}:{total % 60:D2}");
    }

    static string ChooseMode(Playlist<Song> playlist, string currentMode)
    {
        Console.WriteLine("1. По порядку   2. Повтор треку");
        Console.WriteLine("3. Випадковий   4. Зворотний порядок");
        Console.Write("Режим: ");
        switch (Console.ReadLine())
        {
            case "1":
                playlist.SetNextTrackRule(null);
                return "По порядку";
            case "2":
                playlist.SetNextTrackRule((current, count) => current);
                return "Повтор треку";
            case "3":
                playlist.SetNextTrackRule((current, count) => Random.Shared.Next(count));
                return "Випадковий";
            case "4":
                playlist.SetNextTrackRule((current, count) => (current - 1 + count) % count);
                return "Зворотний порядок";
            default:
                Console.WriteLine("Невідомий режим.");
                return currentMode;
        }
    }
}
