using Devpro.Common.DataModel;

namespace Devpro.SalesPortal.BlazorWasmApp.Components
{
    public static class ItemFilter
    {
        public static IReadOnlyList<T> Apply<T>(IEnumerable<T> items, string? search)
            where T : IDto
        {
            var term = search?.Trim();
            var matches = string.IsNullOrEmpty(term)
                ? items
                : items.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            return [.. matches.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)];
        }
    }
}
