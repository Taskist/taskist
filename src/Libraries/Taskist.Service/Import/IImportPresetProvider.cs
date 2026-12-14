using Taskist.Core.Common.Import;

namespace Taskist.Service.Import;

public interface IImportPresetProvider
{
    IReadOnlyList<ImportPreset> GetAll();

    ImportPreset? Get(string? name);
}
