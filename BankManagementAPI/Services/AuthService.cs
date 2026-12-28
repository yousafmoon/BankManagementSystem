
using BankManagementAPI.Data;
using BankManagementAPI.DTOs.Auth;
using BankManagementAPI.Identity;
using BankManagementAPI.Logging;
using BankManagementAPI.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;

namespace BankManagementAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IConfiguration configuration,
            ILogger<AuthService>? logger = null)
        {
            _userManager = userManager;
            _context = context;
            _configuration = configuration;
            _logger = logger ?? NullLogger<AuthService>.Instance;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == dto.CustomerId);

            if (customer == null)
            {
                _logger.LogWarning(
                    LoggingEventIds.RegistrationRejected,
                    "Registration rejected because the customer record was not found");
                throw new KeyNotFoundException("Customer not found.");
            }

            var alreadyRegistered = await _userManager.Users
                .AnyAsync(u => u.CustomerId == dto.CustomerId);

            if (alreadyRegistered)
            {
                _logger.LogWarning(
                    LoggingEventIds.RegistrationRejected,
                    "Registration rejected because the customer already has an account");
                throw new InvalidOperationException(
                    "This customer already has a login account.");
            }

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
                _logger.LogWarning(
                    LoggingEventIds.RegistrationRejected,
                    "Registration rejected by identity validation");
                var errors = string.Join(
                    "; ", result.Errors.Select(e => e.Description));

                throw new InvalidOperationException(errors);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, "Customer");

                        if (!roleResult.Succeeded)
                        {
                _logger.LogError(
                    LoggingEventIds.RegistrationRejected,
                    "Registration failed while assigning the customer role");
                            var errors = string.Join(
                                "; ", roleResult.Errors.Select(e => e.Description));

                            throw new InvalidOperationException(errors);
                        }

            var response = await GenerateTokenAsync(user);

            _logger.LogInformation(
                LoggingEventIds.RegistrationSucceeded,
                "Customer registration completed for CustomerId {CustomerId}",
                dto.CustomerId);

            return response;
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);

            if (user == null)
            {
                _logger.LogWarning(
                    LoggingEventIds.LoginRejected,
                    "Login rejected because the credentials were invalid");
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");
            }

            var passwordValid = await _userManager.CheckPasswordAsync(
                user, dto.Password);

            if (!passwordValid)
            {
                _logger.LogWarning(
                    LoggingEventIds.LoginRejected,
                    "Login rejected because the credentials were invalid");
                throw new UnauthorizedAccessException(
                    "Invalid email or password.");
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("Customer"))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "Customer");

                if (!roleResult.Succeeded)
                {
                    _logger.LogWarning(
                        LoggingEventIds.LoginRejected,
                        "Login completed but the customer role could not be assigned");
                }
            }

            var response = await GenerateTokenAsync(user);

            _logger.LogInformation(
                LoggingEventIds.LoginSucceeded,
                "Customer login completed for CustomerId {CustomerId}",
                user.CustomerId);

            return response;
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
