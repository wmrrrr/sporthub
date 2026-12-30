using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportHub.Application.Users;
using SportHub.Web.Infrastructure;

namespace SportHub.Web.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(UserService users) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register(RegisterInput input, CancellationToken ct)
    {
        var user = await users.RegisterAsync(input, ct);
        await SignInAsync(user);
        return CreatedAtAction(nameof(Me), user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserDto>> Login(LoginInput input, CancellationToken ct)
    {
        var user = await users.LoginAsync(input, ct);
        if (user is null) return Problem(title: "Неправильна пошта або пароль.", statusCode: StatusCodes.Status401Unauthorized);
        await SignInAsync(user);
        return user;
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }

    [Authorize, HttpGet("me")]
    public Task<UserDto> Me(CancellationToken ct) => users.GetAsync(User.GetId(), ct);

    private Task SignInAsync(UserDto user) => HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Role, user.Role.ToString())
    ], CookieAuthenticationDefaults.AuthenticationScheme)));
}
