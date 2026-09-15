namespace heapsort;

/// <summary>Запись о пользователе из файла users.json (пароль — только соль и хэш).</summary>
public sealed class UserInfo
{
    public string Login { get; set; } = string.Empty;
    public string Salt { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role {get ; set; } = string.Empty;
}