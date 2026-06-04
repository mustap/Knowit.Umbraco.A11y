using Knowit.Umbraco.A11y.Core.Models;

namespace Knowit.Umbraco.A11y.Core.Rules;

/// <summary>
/// A content-model rule: inspects the neutral <see cref="PageModel"/> without rendering and
/// emits zero or more findings (REQUIREMENTS FR-02). Implementations are stateless and
/// thread-safe so the engine can reuse a single instance.
/// </summary>
public interface IContentRule
{
    /// <summary>Static metadata for this rule (id, WCAG mapping, default severity).</summary>
    RuleDescriptor Descriptor { get; }

    /// <summary>Evaluate the page and yield findings. Return empty when the page passes.</summary>
    IEnumerable<Finding> Evaluate(RuleContext context);
}
