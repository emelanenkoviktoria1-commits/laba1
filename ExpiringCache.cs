namespace OrderLab;

// Кеш с ограниченным СРОКОМ ГОДНОСТИ и ограничением РАЗМЕРА.
// Запись годна, пока текущее время меньше времени записи плюс срок годности;
// ровно по истечении срока запись считается устаревшей и удаляется при обращении.
// При переполнении сначала удаляются просроченные записи, затем самая старая.
// Правило сброса: срок годности, явное удаление (Remove) и полная очистка (Clear).
// Время берётся из TimeSource, поэтому в тесте часы подменяются.
public sealed class ExpiringCache<TKey, TValue> where TKey : notnull
{
    private sealed class Entry
    {
        public readonly TValue Value;
        public readonly DateTime ExpiresAt;

        public Entry(TValue value, DateTime expiresAt)
        {
            Value = value;
            ExpiresAt = expiresAt;
        }
    }

    private readonly TimeSource time;
    private readonly TimeSpan lifetime;
    private readonly int maxEntries;
    private readonly Dictionary<TKey, Entry> entries = new Dictionary<TKey, Entry>();

    public ExpiringCache(TimeSource time, TimeSpan lifetime, int maxEntries)
    {
        if (time is null)
            throw new ArgumentNullException(nameof(time));
        if (lifetime <= TimeSpan.Zero)
            throw new ArgumentException("Срок годности записи должен быть положительным");
        if (maxEntries <= 0)
            throw new ArgumentException("Размер кеша должен быть положительным");

        this.time = time;
        this.lifetime = lifetime;
        this.maxEntries = maxEntries;
    }

    // Количество хранимых записей (просроченные, к которым ещё не обращались, могут входить в это число).
    public int Count
    {
        get { return entries.Count; }
    }

    public bool TryGet(TKey key, out TValue value)
    {
        Entry? entry;
        if (entries.TryGetValue(key, out entry))
        {
            if (time.Now() < entry.ExpiresAt)
            {
                value = entry.Value;
                return true;
            }

            entries.Remove(key);   // запись устарела
        }

        value = default!;
        return false;
    }

    public void Put(TKey key, TValue value)
    {
        DateTime now = time.Now();

        if (!entries.ContainsKey(key) && entries.Count >= maxEntries)
            MakeRoom(now);

        entries[key] = new Entry(value, now + lifetime);
    }

    public void Remove(TKey key)
    {
        entries.Remove(key);
    }

    public void Clear()
    {
        entries.Clear();
    }

    private void MakeRoom(DateTime now)
    {
        // 1. просроченные записи удаляются в первую очередь
        List<TKey> expired = new List<TKey>();
        foreach (KeyValuePair<TKey, Entry> pair in entries)
        {
            if (pair.Value.ExpiresAt <= now)
                expired.Add(pair.Key);
        }
        foreach (TKey key in expired)
            entries.Remove(key);

        if (entries.Count < maxEntries)
            return;

        // 2. иначе вытесняется самая старая запись (с наименьшим сроком годности)
        TKey oldestKey = default!;
        DateTime oldestTime = DateTime.MaxValue;
        bool found = false;
        foreach (KeyValuePair<TKey, Entry> pair in entries)
        {
            if (pair.Value.ExpiresAt < oldestTime)
            {
                oldestTime = pair.Value.ExpiresAt;
                oldestKey = pair.Key;
                found = true;
            }
        }

        if (found)
            entries.Remove(oldestKey);
    }
}
