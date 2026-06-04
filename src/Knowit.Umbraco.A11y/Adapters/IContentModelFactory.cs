using Knowit.Umbraco.A11y.Core.Models;
using Umbraco.Cms.Core.Models;

namespace Knowit.Umbraco.A11y.Adapters;

/// <summary>
/// Projects an Umbraco <see cref="IContent"/> (for a given culture) into the neutral
/// <see cref="PageModel"/> the Core rules consume. This is the only component that understands
/// Umbraco property-editor shapes, so the version-volatile extraction stays in one place
/// (ARCHITECTURE.md §4.2).
/// </summary>
public interface IContentModelFactory
{
    PageModel Create(IContent content, string? culture);
}
