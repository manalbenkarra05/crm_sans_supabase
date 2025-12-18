using Microsoft.AspNetCore.Mvc;
using VigorCrm.Application.Auth;
using VigorCrm.Application.Services;

namespace VigorCrm.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) { _auth = auth; }

    [HttpPost("signup")]
    public async Task<ActionResult<AuthResponse>> SignUp([FromBody] SignUpRequest req)
        => Ok(await _auth.SignUpAsync(req));

    [HttpPost("signin")]
    public async Task<ActionResult<AuthResponse>> SignIn([FromBody] SignInRequest req)
        => Ok(await _auth.SignInAsync(req));
}
