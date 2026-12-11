using DotnetApiTemplate.Application.Common.Authentication;

namespace DotnetApiTemplate.Application.Common.Interfaces;

public interface IJwtTokenService
{
    JwtTokenResult GenerateToken(int userId, string username, IEnumerable<string> roles);
}
