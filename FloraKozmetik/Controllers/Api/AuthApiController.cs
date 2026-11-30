using System.Security.Claims;
using FloraKozmetik.Dtos;
using FloraKozmetik.Models;
using FloraKozmetik.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FloraKozmetik.Controllers.Api
{
    [ApiController]
    [Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly TokenService _tokenService;

        public AuthApiController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            TokenService tokenService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
        }

        // POST api/auth/register
        // Sitedeki kayıtla aynı: Identity kullanıcıyı oluşturur, şifreyi hash'ler, "User" rolü verilir.
        // Fark: cookie yerine JWT döneriz; istemci sonraki isteklerde bu token'ı gönderir.
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
        {
            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                PhoneNumber = request.PhoneNumber,
                CreatedAt = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                // Identity'nin hata mesajlarını (ör. "e-posta zaten kayıtlı", "şifrede büyük harf olmalı")
                // standart 400 doğrulama cevabına çeviriyoruz.
                foreach (var error in result.Errors)
                    ModelState.AddModelError(error.Code, error.Description);
                return ValidationProblem(ModelState);
            }

            await _userManager.AddToRoleAsync(user, "User");

            // 201 Created: yeni bir kayıt oluşturulduğunu belirtir. Location header'ı "me" endpoint'ini gösterir.
            return CreatedAtAction(nameof(Me), await BuildAuthResponse(user));
        }

        // POST api/auth/login
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);

            // Kullanıcı yoksa da şifre yanlışsa da AYNI mesajı dönüyoruz.
            // Farklı mesaj dönersek saldırgan hangi e-postaların kayıtlı olduğunu öğrenebilir.
            if (user == null)
                return Unauthorized(new { message = "E-posta veya şifre hatalı." });

            // CheckPasswordSignInAsync: şifreyi kontrol eder ama cookie oluşturmaz (API'de cookie istemiyoruz).
            // lockoutOnFailure: true -> art arda çok hatalı denemede hesap geçici kilitlenir (brute-force koruması).
            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

            if (result.IsLockedOut)
                return Unauthorized(new { message = "Çok fazla hatalı deneme. Lütfen daha sonra tekrar deneyin." });

            if (!result.Succeeded)
                return Unauthorized(new { message = "E-posta veya şifre hatalı." });

            return Ok(await BuildAuthResponse(user));
        }

        // GET api/auth/me — token geçerliyse giriş yapan kullanıcının bilgilerini döner.
        // AuthenticationSchemes = JWT: Bu endpoint cookie'ye değil, "Authorization: Bearer <token>" header'ına bakar.
        // Token yoksa veya geçersizse 401 döner (sitedeki gibi login sayfasına yönlendirmez).
        [HttpGet("me")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UserDto>> Me()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = userId == null ? null : await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            return Ok(await BuildUserDto(user));
        }

        private async Task<AuthResponse> BuildAuthResponse(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var (token, expiresAt) = _tokenService.CreateToken(user, roles);

            return new AuthResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = await BuildUserDto(user, roles)
            };
        }

        private async Task<UserDto> BuildUserDto(ApplicationUser user, IList<string>? roles = null)
        {
            return new UserDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles ?? await _userManager.GetRolesAsync(user)
            };
        }
    }
}
