using System;
using System.Collections.Generic;
using System.ComponentModel.Design.Serialization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace heapsort;

/// <summary>
/// Хранилище пользователей «псевдоСУБД» на основе JSON-файла.
/// Пароли в файле хранятся только в виде SHA-256 хэша с солью, открытого текста нет.
/// Выборки выполняются через LINQ.
/// </summary>
public static class UserRepository
{
    private static readonly string DataFile = SavePaths.GetPath("users.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static List<UserInfo> LoadAll()
    {
        try
        {
            if (!File.Exists(DataFile)) return new List<UserInfo>();
            string json = File.ReadAllText(DataFile);
            return JsonSerializer.Deserialize<List<UserInfo>>(json) ?? new List<UserInfo>();
        }
        catch
        {
            return new List<UserInfo>();
        }
    }

    private static void SaveAll(List<UserInfo> users)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DataFile)!);
        File.WriteAllText(DataFile, JsonSerializer.Serialize(users, JsonOptions));
    }

    // ---- LINQ-выборки ----

    public static UserInfo? Find(string login) =>
        LoadAll().FirstOrDefault(u =>
            string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase));

    public static bool LoginExists(string login) => Find(login) != null;

    public static bool Verify(string login, string password)
    {
        var user = Find(login);
        return user != null && Hash(password, user.Salt) == user.PasswordHash;
    }

    public static bool Register(string login, string password)
    {
        string trimmed = login?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmed) || string.IsNullOrWhiteSpace(password))
            return false;
        if (LoginExists(trimmed)) return false;

        string salt = CreateSalt();
        var users = LoadAll();
        users.Add(new UserInfo
        {
            Login = trimmed,
            Salt = salt,
            PasswordHash = Hash(password, salt),
            Role = "user"
        });
        SaveAll(users);
        return true;
    }

    private static string CreateSalt()
    {
        var bytes = new byte[16];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes);
    }

    // --- вспомогательные операции для тестов/администрирования ---

    public static void Delete(string login) =>
        SaveAll(LoadAll()
            .Where(u => !string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase))
            .ToList());

    private static string Hash(string password, string salt)
    {
        byte[] data = SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":" + password));
        return Convert.ToHexString(data);
    }
}