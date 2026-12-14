namespace Taskist.Service.Import;

public interface IImportFileReader
{
    ImportFileResult Read(byte[] data, string fileName, int sheet = 0);
}
