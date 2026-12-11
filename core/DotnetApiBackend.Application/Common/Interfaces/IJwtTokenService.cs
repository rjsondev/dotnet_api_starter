using DotnetApiBackend.Application.Common.Authentication;

namespace DotnetApiBackend.Application.Common.Interfaces;

public interface IJwtTokenService
{
    JwtTokenResult GenerateToken(int userId, string username, IEnumerable<string> roles);
}
