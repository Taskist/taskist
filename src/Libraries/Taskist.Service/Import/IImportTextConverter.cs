using Taskist.Core.Common.Import;

namespace Taskist.Service.Import;

public interface IImportTextConverter
{
    string? ToHtml(ImportRichText? text);
}
