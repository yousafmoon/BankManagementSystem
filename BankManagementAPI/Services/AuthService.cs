
using BankManagementAPI.Data;
using BankManagementAPI.DTOs.Auth;
using BankManagementAPI.Identity;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BankManagementAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _context = context;
            _configuration = configuration;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == dto.CustomerId);

            if (customer == null)
                throw new KeyNotFoundException("Customer not found.");

            var alreadyRegistered = await _userManager.Users
                .AnyAsync(u => u.CustomerId == dto.CustomerId);

            if (alreadyRegistered)
                throw new InvalidOperationException(
                    "This customer already has a login account.");

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName,
                CustomerId = dto.CustomerId
            };

            var result = await _userManager.CreateAsync(
                user, dto.Password);

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    "; ", result.Errors.Select(e => e.Description));

                throw new InvalidOperationException(errors);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, "Customer");

                        if (!roleResult.Succeeded)
                        {
                            var errors = string.Join(
                                "; ", roleResult.Errors.Select(e => e.Description));

                            throw new InvalidOperationException(errors);
                        }

            return await GenerateTokenAsync(user);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null)
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");

            var passwordValid = await _userManager.CheckPasswordAsync(
                user, dto.Password);

            if (!passwordValid)
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("Customer"))
            {
                await _userManager.AddToRoleAsync(user, "Customer");
            }

            return await GenerateTokenAsync(user);
        }

        private async Task<AuthResponseDto> GenerateTokenAsync(
            ApplicationUser user)
        {
            var key = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("JWT key is missing.");

            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];

            var expiryMinutes = _configuration.GetValue<int>(
                "Jwt:ExpiryInMinutes");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
            };

            if (user.CustomerId.HasValue)
            {
                claims.Add(new Claim(
                    "CustomerId",
                    user.CustomerId.Value.ToString()));
            }

            var roles = await _userManager.GetRolesAsync(user);

            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var signingKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(key));

            var credentials = new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

            var expires = DateTime.UtcNow.AddMinutes(expiryMinutes);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expires,
                signingCredentials: credentials);

            return new AuthResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAt = expires,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                CustomerId = user.CustomerId
            };
        }
    }
}
