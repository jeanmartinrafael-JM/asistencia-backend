namespace BackEnd.Modules.Auth.Dtos;

public record UserResponseDto(Guid Uuid, string Name, string Email, string Role);
public record LoginResult(UserResponseDto User, string Token);