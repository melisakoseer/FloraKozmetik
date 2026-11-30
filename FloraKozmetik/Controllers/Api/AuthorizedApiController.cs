using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FloraKozmetik.Controllers.Api
{
    // Giriş gerektiren tüm API controller'larının ortak atası.
    // [Authorize] burada bir kez yazılır, miras alan her controller'a uygulanır (kod tekrarı olmaz).
    // abstract: bu sınıftan doğrudan controller oluşmaz, sadece miras alınır.
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public abstract class AuthorizedApiController : ControllerBase
    {
        // Token'daki NameIdentifier claim'i = kullanıcının Id'si (TokenService'te eklemiştik).
        // [Authorize] olduğu için buraya ancak geçerli token ile gelinir, bu yüzden null olamaz.
        protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    }
}
