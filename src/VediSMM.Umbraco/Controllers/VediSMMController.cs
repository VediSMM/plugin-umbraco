using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Web.Common.Authorization;
using Umbraco.Cms.Web.Common.Controllers;
using VediSMM.Umbraco.Models;
using VediSMM.Umbraco.Services;

namespace VediSMM.Umbraco.Controllers;

[Authorize(Policy = AuthorizationPolicies.BackOfficeAccess)]
[Route("umbraco/backoffice/vedismm/[controller]")]
public sealed class VediSMMController : UmbracoAuthorizedApiController
{
    private readonly SubmissionService submissionService;

    public VediSMMController(SubmissionService submissionService)
    {
        this.submissionService = submissionService;
    }

    [HttpPost("submit")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<SubmitResult>> Submit([FromBody] SubmitContentRequest request, CancellationToken cancellationToken)
    {
        var result = await submissionService.SubmitContentAsync(request, cancellationToken);
        return Ok(result);
    }
}
