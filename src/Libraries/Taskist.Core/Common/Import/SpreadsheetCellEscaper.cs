namespace Taskist.Core.Common.Import;

public static class SpreadsheetCellEscaper
{
    #region Methods

    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;
    }

    #endregion
}
