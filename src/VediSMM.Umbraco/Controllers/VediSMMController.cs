using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Web.Common.Authorization;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.BackOffice.Filters;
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
    [ValidateAngularAntiForgeryToken]
    public async Task<ActionResult<SubmitResult>> Submit([FromBody] SubmitContentRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await submissionService.SubmitContentAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (VediSMMApiException error)
        {
            return StatusCode(error.ProblemCode == "inactive_account" ? 422 : 502, new { code = error.ProblemCode });
        }
    }
}
