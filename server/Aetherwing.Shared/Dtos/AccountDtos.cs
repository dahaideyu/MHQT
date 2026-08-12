namespace Aetherwing.Shared.Dtos;

public class RegisterRequest
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public class LoginRequest
{
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public class LoginResult
{
    public string Token { get; set; } = "";
    public int UserId { get; set; }
}
