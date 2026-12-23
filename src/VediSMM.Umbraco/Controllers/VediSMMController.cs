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
        if (request?.Selection is not { AccountIds: not null, GroupIds: not null, MediaIds: not null }
            || request.ContentId <= 0 || request.Action is not ("publish" or "draft")
            || (request.Action == "publish" && !request.Selection.AccountIds.Any(id => id > 0) && !request.Selection.GroupIds.Any(id => id > 0)))
        {
            return BadRequest(new { code = "invalid_request" });
        }

        try
        {
            var result = await submissionService.SubmitContentAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException error) when (error.Message == "vedismm_content_not_found")
        {
            return NotFound(new { code = "content_missing" });
        }
        catch (VediSMMApiException error) when (error.ProblemCode == "community_token_restricted")
        {
            return StatusCode(403, new { code = error.ProblemCode });
        }
        catch (VediSMMApiException error)
        {
            return StatusCode(error.ProblemCode == "inactive_account" ? 422 : 502, new { code = error.ProblemCode });
        }
    }
}
