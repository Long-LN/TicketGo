namespace Lib.Utils.Helper
{
    public static class NewsCategoryHelper
    {
        public static bool IsExcludedFromNewsPage(string? categoryName)
        {
            var name = categoryName?.Trim();
            return string.Equals(name, "Tuyển dụng", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
