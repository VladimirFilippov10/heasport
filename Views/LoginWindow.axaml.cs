using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace heapsort;

/// <summary>Окно входа и регистрации. Пароли хранятся в JSON только в виде хэша.</summary>
public sealed partial class LoginWindow : Window
{
    /// <summary>Срабатывает после успешного входа или регистрации (передаёт логин).</summary>
    public event Action<string>? LoggedIn;

    public LoginWindow()
    {
        InitializeComponent();
    }

    private void Login_Click(object? sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text?.Trim() ?? string.Empty;
        var password = PassBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ErrorText.Text = "Заполните логин и пароль.";
            return;
        }

        if (!UserRepository.Verify(login, password))
        {
            ErrorText.Text = "Неверный логин или пароль.";
            PassBox.Text = string.Empty;
            return;
        }
        if (UserRepository.Verify(login, password))
        {
            if (UserRepository.IsAdmin(login))
        {
        var adminWindow = new AdminWindow();
        adminWindow.ShowDialog(this);
        }
}

        LoggedIn?.Invoke(login);
    }

    private void Register_Click(object? sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text?.Trim() ?? string.Empty;
        var password = PassBox.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ErrorText.Text = "Заполните логин и пароль.";
            return;
        }

        if (login.Length < 3)
        {
            ErrorText.Text = "Логин должен быть не короче 3 символов.";
            return;
        }

        if (password.Length < 4)
        {
            ErrorText.Text = "Пароль должен быть не короче 4 символов.";
            return;
        }

        if (UserRepository.LoginExists(login))
        {
            ErrorText.Text = "Такой пользователь уже существует. Войдите или выберите другой логин.";
            return;
        }

        if (!UserRepository.Register(login, password))
        {
            ErrorText.Text = "Не удалось зарегистрировать пользователя.";
            return;
        }

        LoggedIn?.Invoke(login);
    }
}