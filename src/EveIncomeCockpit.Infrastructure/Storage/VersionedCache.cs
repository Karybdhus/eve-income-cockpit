namespace EveIncomeCockpit.Infrastructure.Storage;

/// <summary>
/// Keeps the last result of an expensive whole-account computation until the database changes or it is asked for
/// another set of characters.
/// The version is read before the build starts: a commit during the build makes the next call build again.
/// </summary>
public sealed class VersionedCache<T>(DataVersion? version)
    where T : class
{
    private readonly Lock _lock = new();
    private long? _version;
    private string? _key;
    private T? _value;

    public T Get(IEnumerable<long> characterIds, Func<T> build)
    {
        ArgumentNullException.ThrowIfNull(characterIds);
        ArgumentNullException.ThrowIfNull(build);

        var key = string.Join(',', characterIds.Order());

        var current = version?.Current();

        if (current is null)
        {
            return build();
        }

        lock (_lock)
        {
            if (_value is not null && _version == current && _key == key)
            {
                return _value;
            }
        }

        var value = build();

        lock (_lock)
        {
            (_version, _key, _value) = (current, key, value);
        }

        return value;
    }

}
