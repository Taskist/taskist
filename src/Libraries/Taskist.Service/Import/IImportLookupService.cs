using Taskist.Core.Common.Import;
using Taskist.Core.Enums;

namespace Taskist.Service.Import;

public interface IImportLookupService
{
    Task<ImportCatalog> GetCatalogAsync(int projectId, int userId);

    List<ImportValueField> GetValueFields(ImportCatalog catalog, ImportTable table, ImportMapping mapping, ImportPreset? preset,
        IReadOnlySet<ImportField> allowedCreates);

    void SanitizeValues(ImportCatalog catalog, ImportMapping mapping, IReadOnlySet<ImportField> allowedCreates);

    Task<ImportLookups> BuildLookupsAsync(ImportCatalog catalog, ImportTable table, ImportMapping mapping);

    Task ApplyCreatesAsync(ImportCatalog catalog, ImportMapping mapping);
}
