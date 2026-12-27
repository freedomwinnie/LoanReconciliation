using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LoanReconciliation.Api.Dtos;
using LoanReconciliation.Api.Data;
using Microsoft.AspNetCore.Identity;
using LoanReconciliation.Core;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace LoanReconciliation.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }


    [HttpPost("register")]
    public async Task<ActionResult> Register([FromBody] RegisterRequest request)
    {
        var username = request.Username.Trim();
        if (username == "")
        {
            return BadRequest("Username is missing");
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username);
        if (user is not null)
        {
            return Conflict("Username already exists.");
        }
        var password = request.Password;
        user = new User
        {
            Username = username,
            Role = Role.User
        };
        var passwordHash = new PasswordHasher<User>().HashPassword(user, password);
        user.PasswordHash = passwordHash;

        _db.Users.Add(user);
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            return Conflict("Username already exists.");
        }


        return StatusCode(201);
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var username = request.Username;
        var password = request.Password;

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Username == username);

        if (user is null || user.PasswordHash is null || user.Username is null)
        {
            return StatusCode(401, "Invalid Username or password.");
        }

        // verify Hashed Password
        var result = new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, password);

        if (result == PasswordVerificationResult.Failed)
        {
            return StatusCode(401, "Invalid Username or password.");
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddHours(1);
        var roleString = user.Role.ToString();
        var token = new JwtSecurityToken(
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, roleString),
            ],
            expires: expires,
            signingCredentials: creds
        );
        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new LoginResponse
        {
            Token = tokenString,
            ExpiresAtUtc = expires,
            Username = user.Username,
            Role = user.Role
        });
    }

}
