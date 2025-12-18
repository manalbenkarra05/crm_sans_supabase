using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Admin;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("admin/kpi")]
[Authorize(Roles = "admin")]
public class AdminKpiController : ControllerBase
{
    private readonly IAdminKpiService _svc;
    public AdminKpiController(IAdminKpiService svc) { _svc = svc; }

    [HttpPost("compute")]
    public async Task<IActionResult> Compute([FromBody] KpiComputeRequest req)
        => Ok(await _svc.ComputeAndStoreAsync(req.Year, req.Month));

    [HttpGet("{year:int}/{month:int}")]
    public async Task<IActionResult> Get(int year, int month)
        => Ok(await _svc.GetAsync(year, month));
}
