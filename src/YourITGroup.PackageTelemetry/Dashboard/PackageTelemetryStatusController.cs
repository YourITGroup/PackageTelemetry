using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Routing;
using Umbraco.Cms.Web.Common.Authorization;

namespace YourITGroup.PackageTelemetry.Dashboard;

/// <summary>The Package telemetry dashboard's data: <c>GET /umbraco/management/api/v1/package-telemetry/status</c>.</summary>
[ApiVersion("1.0")]
[VersionedApiBackOfficeRoute("package-telemetry")]
[ApiExplorerSettings(GroupName = "Package telemetry")]
[Authorize(Policy = AuthorizationPolicies.SectionAccessSettings)]
public sealed class PackageTelemetryStatusController(IPackageTelemetryStatusService status) : ManagementApiControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<PackageTelemetryStatus>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Status(CancellationToken cancellationToken) =>
        Ok(await status.GetStatusAsync(cancellationToken));
}
