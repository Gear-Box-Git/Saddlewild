using System.Globalization;
namespace Saddlewild.Sim.Save;

/// <param name="Older">True if the newest copy was damaged and this is the one before it. The player should be told.</param>
public sealed record LoadedSave<T>(T? Save, SaveTrouble Trouble, bool Older) where T : class;

/// <summary>Keeps one folder per character or world. Each save is a new numbered file, written beside the old ones and only then given its name,
/// so there is no moment at which a crash or a power cut can leave nothing to load. Reading takes the newest copy whose checksum passes.</summary>
public sealed class SaveFiles<T>(SaveFormat<T> format, string folder, Func<T, Guid> idOf) where T : class
{
    /// <summary>The newest copies kept, and the last copy of each earlier day kept beside them.</summary>
    public const int Newest = 5, Days = 3;
    const string End = ".json";
    readonly Lock _gate = new();

    string Home(Guid id) => Path.Combine(folder, id.ToString("N"));

    /// <summary>Newest first.</summary>
    static List<(int Number, string Path)> Copies(string home)
    {
        var all = new List<(int, string)>(); if (!Directory.Exists(home)) return all;
        foreach (string p in Directory.EnumerateFiles(home)) if (p.EndsWith(End, StringComparison.Ordinal) && int.TryParse(Path.GetFileNameWithoutExtension(p), NumberStyles.None, CultureInfo.InvariantCulture, out int n)) all.Add((n, p));
        all.Sort((a, b) => b.Item1.CompareTo(a.Item1)); return all;
    }

    /// <summary>Throws IOException or UnauthorizedAccessException if the disk refuses. Older copies are untouched in that case.</summary>
    public void Write(T save)
    {
        byte[] bytes = format.Write(save); string home = Home(idOf(save));
        lock (_gate)
        {
            Directory.CreateDirectory(home);
            foreach (string left in Directory.EnumerateFiles(home, "*.part")) File.Delete(left);
            var copies = Copies(home); int number = copies.Count == 0 ? 1 : copies[0].Number + 1;
            string path = Path.Combine(home, number.ToString("D8", CultureInfo.InvariantCulture) + End), part = path + ".part";
            using (var f = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None)) { f.Write(bytes); f.Flush(flushToDisk: true); }
            Name(part, path); copies.Insert(0, (number, path)); Prune(copies);
        }
    }

    /// <summary>Virus scanners and backup programs may hold a new file for a moment.</summary>
    static void Name(string part, string path)
    {
        for (int tries = 0; ; tries++) try { File.Move(part, path); return; } catch (Exception e) when (e is IOException or UnauthorizedAccessException && tries < 4 && !File.Exists(path)) { Thread.Sleep(40); }
    }

    /// <summary>Holds this character or world for as long as the result is kept, or null if another running copy of the game has it. The system lets go when the game ends, however it ends.</summary>
    public IDisposable? Claim(Guid id)
    {
        try { string home = Home(id); Directory.CreateDirectory(home); return new FileStream(Path.Combine(home, "playing"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    void Prune(List<(int Number, string Path)> copies)
    {
        int good = 0, days = 0; var day = DateTime.MaxValue;
        foreach (var (_, path) in copies)
        {
            try
            {
                int version = format.Check(File.ReadAllBytes(path));
                // The last copy an older version of the game wrote is the way back if a migration turns out wrong.
                if (version != 0 && version != format.Version) { string keep = Path.Combine(Path.GetDirectoryName(path)!, $"version-{version}.bak"); if (!File.Exists(keep)) File.Copy(path, keep); }
                var written = File.GetLastWriteTimeUtc(path).Date;
                if (good < Newest) { if (version != 0) { good++; day = written; } continue; }
                if (version != 0 && written < day && days < Days) { days++; day = written; continue; }
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }     // tidying up can wait for the next save
        }
    }

    public LoadedSave<T> Read(Guid id)
    {
        lock (_gate)
        {
            var copies = Copies(Home(id)); bool older = false;
            foreach (var (_, path) in copies)
            {
                byte[] bytes; try { bytes = File.ReadAllBytes(path); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { older = true; continue; }
                var trouble = format.Read(bytes, out var save);
                if (trouble == SaveTrouble.None && idOf(save!) == id) return new(save, SaveTrouble.None, older);
                // Never step back past a newer game's save: playing on from an older copy would lose what was done there.
                if (trouble == SaveTrouble.TooNew) return new(null, trouble, older);
                older = true;
            }
            return new(null, copies.Count == 0 ? SaveTrouble.Missing : SaveTrouble.Damaged, false);
        }
    }

    /// <summary>Everything in the folder, including what cannot be opened, so that the title screen can say so.</summary>
    public IReadOnlyList<(Guid Id, LoadedSave<T> Found)> List()
    {
        if (!Directory.Exists(folder)) return [];
        return [.. Directory.EnumerateDirectories(folder).Select(d => Guid.TryParseExact(Path.GetFileName(d), "N", out var id) ? id : Guid.Empty).Where(id => id != Guid.Empty).Order().Select(id => (id, Read(id))).Where(f => f.Item2.Trouble != SaveTrouble.Missing)];
    }

    /// <summary>Moves the folder aside rather than erasing it, so a slip can be undone by hand.</summary>
    public void Remove(Guid id)
    {
        lock (_gate)
        {
            string home = Home(id); if (!Directory.Exists(home)) return;
            string bin = Path.Combine(folder, "removed"); Directory.CreateDirectory(bin); string to = Path.Combine(bin, id.ToString("N")); int n = 1;
            while (Directory.Exists(to)) to = Path.Combine(bin, $"{id:N}-{n++}");
            Directory.Move(home, to);
        }
    }
}

/// <summary>All saves of this player, and a worker that writes them away from the game loop so that saving never causes a hitch.
/// Only the newest waiting save of each character or world is written.</summary>
public sealed class SaveStore : IDisposable
{
    readonly Lock _gate = new(); readonly Dictionary<Guid, Action> _waiting = []; Task _worker = Task.CompletedTask; bool _busy;
    public SaveFiles<CharacterSave> Characters { get; }
    public SaveFiles<WorldSave> Worlds { get; }
    /// <summary>Why the last write failed, in the system's words, or null when all is well. The game goes on and tries again at the next save.</summary>
    public string? Problem { get; private set; }

    public SaveStore(string folder)
    {
        Characters = new(SaveFormats.Character, Path.Combine(folder, "characters"), s => s.Id);
        Worlds = new(SaveFormats.World, Path.Combine(folder, "worlds"), s => s.Id);
    }

    IDisposable? _mine;
    /// <summary>Asks to be the one that saves this character. False if another copy of the game is playing it: two would write over each other's progress.</summary>
    public bool Claim(CharacterSave who) { _mine?.Dispose(); return (_mine = Characters.Claim(who.Id)) is not null; }

    public void Put(CharacterSave save) => Put(save.Id, () => Characters.Write(save));
    public void Put(WorldSave save) => Put(save.Id, () => Worlds.Write(save));
    void Put(Guid id, Action write)
    {
        lock (_gate) { _waiting[id] = write; if (_busy) return; _busy = true; _worker = Task.Factory.StartNew(Work, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default); }     // a thread of its own: a save must never queue behind other work
    }
    void Work()
    {
        while (true)
        {
            Action write; Guid id;
            lock (_gate) { if (_waiting.Count == 0) { _busy = false; return; } (id, write) = _waiting.First(); _waiting.Remove(id); }
            try { write(); Problem = null; }
            catch (Exception e) { Problem = e.Message; }     // whatever went wrong, the worker must live to try the next one
        }
    }
    /// <summary>Waits until everything asked for so far is on disk. Call when leaving.</summary>
    public bool Flush(int milliseconds = 10000) { Task t; lock (_gate) t = _worker; return t.Wait(milliseconds) && Problem is null; }
    public void Dispose() { Flush(); _mine?.Dispose(); _mine = null; }
}
