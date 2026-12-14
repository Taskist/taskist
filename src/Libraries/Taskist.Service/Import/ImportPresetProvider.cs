using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Taskist.Core.Common.Import;

namespace Taskist.Service.Import;

public class ImportPresetProvider : IImportPresetProvider
{
    #region Fields

    private static readonly Lazy<IReadOnlyList<ImportPreset>> Presets = new(Load);

    #endregion

    #region Methods

    public IReadOnlyList<ImportPreset> GetAll() => Presets.Value;

    public ImportPreset? Get(string? name)
    {
        return string.IsNullOrWhiteSpace(name)
            ? null
            : Presets.Value.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<ImportPreset> Load()
    {
        var assembly = typeof(ImportPresetProvider).Assembly;
        var settings = new JsonSerializerSettings { Converters = [new StringEnumConverter()], MissingMemberHandling = MissingMemberHandling.Error };

        return assembly.GetManifestResourceNames()
            .Where(x => x.Contains(".Import.Presets.", StringComparison.Ordinal) && x.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .Select(x =>
            {
                using var stream = assembly.GetManifestResourceStream(x)!;
                using var reader = new StreamReader(stream);
                return JsonConvert.DeserializeObject<ImportPreset>(reader.ReadToEnd(), settings)!;
            })
            .OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    #endregion
}
