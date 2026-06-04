using Knowit.Umbraco.A11y.Adapters;
using Knowit.Umbraco.A11y.Core.Engine;
using Knowit.Umbraco.A11y.Core.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;

namespace Knowit.Umbraco.A11y.Services;

/// <inheritdoc />
public sealed class PageScanService : IPageScanService
{
    private readonly IContentService _contentService;
    private readonly IContentModelFactory _modelFactory;
    private readonly IAccessibilityEngine _engine;

    public PageScanService(
        IContentService contentService,
        IContentModelFactory modelFactory,
        IAccessibilityEngine engine)
    {
        _contentService = contentService;
        _modelFactory = modelFactory;
        _engine = engine;
    }

    public ScanResult? ScanContent(Guid contentKey, string? culture)
    {
        var content = _contentService.GetById(contentKey);
        return content is null ? null : ScanContentItem(content, culture);
    }

    public ScanResult ScanContentItem(IContent content, string? culture)
    {
        var page = _modelFactory.Create(content, culture);
        return _engine.Scan(page);
    }
}
