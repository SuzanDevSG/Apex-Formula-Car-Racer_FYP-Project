using Apex_Formula.API.Data;
using Apex_Formula.API.Dtos;
using Apex_Formula.API.Models;
using Apex_Formula.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Apex_Formula.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly AppDbContext dbContext;
        private readonly IPasswordHasher<User> passwordHasher;
        private readonly TokenService tokenService;

        public AccountController(AppDbContext dbContext, IPasswordHasher<User> passwordHasher, TokenService tokenService)
        {
            this.dbContext = dbContext;
            this.passwordHasher = passwordHasher;
            this.tokenService = tokenService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Username, email and password are required.");
            }

            if (await dbContext.Users.AnyAsync(u => u.Username == request.Username))
                return Conflict("Username is already taken.");

            if (await dbContext.Users.AnyAsync(u => u.Email == request.Email))
                return Conflict("Email is already registered.");

            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = passwordHasher.HashPassword(null!, request.Password)
            };

            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync();

            var (token, expiresAt) = tokenService.CreateToken(user);

            return Ok(new AuthResponseDto
            {
                UserId = user.Id,
                Username = user.Username,
                Token = token,
                ExpiresAt = expiresAt
            });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.UsernameOrEmail) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("Username/email and password are required.");
            }

            var user = await dbContext.Users.FirstOrDefaultAsync(u =>
                u.Username == request.UsernameOrEmail || u.Email == request.UsernameOrEmail);

            if (user == null)
                return Unauthorized("Invalid credentials.");

            var result = passwordHasher.VerifyHashedPassword(null!, user.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
                return Unauthorized("Invalid credentials.");

            var (token, expiresAt) = tokenService.CreateToken(user);

            return Ok(new AuthResponseDto
            {
                UserId = user.Id,
                Username = user.Username,
                Token = token,
                ExpiresAt = expiresAt
            });
        }
    }
}
