using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Common.Attributes;
using Umbraco.Cms.Web.Common.Authorization;
using Umbraco.Cms.Web.Common.Routing;

namespace Knowit.Umbraco.A11y.Controllers
{
    [ApiController]
    [BackOfficeRoute("knowitumbracoa11y/api/v{version:apiVersion}")]
    [Authorize(Policy = AuthorizationPolicies.SectionAccessContent)]
    [MapToApi(Constants.ApiName)]
    public class KnowitUmbracoA11yApiControllerBase : ControllerBase
    {
    }
}
