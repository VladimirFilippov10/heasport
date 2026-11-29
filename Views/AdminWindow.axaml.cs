using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace heapsort;

public sealed partial class AdminWindow : Window
{
    private readonly string _currentUser;

    public AdminWindow(string currentUser)
    {
        _currentUser = currentUser ?? string.Empty;
        InitializeComponent();
        BuildGrid();
        ReloadAndShow();
    }

    // Пустой конструктор для дизайнера XAML
    public AdminWindow() : this("admin") { }

    private void BuildGrid()
    {
        var definitions = new[]
        {
            new GridLength(1, GridUnitType.Star), // Логин
            new GridLength(140),                  // Роль
            new GridLength(380)                   // Действия
        };
        foreach (var length in definitions)
            HeaderRow.ColumnDefinitions.Add(new ColumnDefinition(length));

        AddRow(HeaderRow, new[]
        {
            ("Логин", true), ("Роль", true), ("Действия", true)
        }, true);
    }

    private void ReloadAndShow()
    {
        // Защита от вызова до инициализации XAML
        if (RoleFilterBox == null || LoginSearchBox == null) return; 

        var allUsers = UserRepository.GetAllUsers();
        
        // 1. Фильтр по роли
        var filteredUsers = allUsers.AsEnumerable();
        int roleIndex = RoleFilterBox.SelectedIndex;
        
        if (roleIndex == 1) // Только администраторы
        {
            filteredUsers = filteredUsers.Where(u => u.Role == "admin");
        }
        else if (roleIndex == 2) // Только пользователи
        {
            filteredUsers = filteredUsers.Where(u => u.Role == "user");
        }

        // 2. Фильтр по логину (текстовый поиск)
        string searchQuery = LoginSearchBox.Text?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            filteredUsers = filteredUsers.Where(u => 
                u.Login != null && u.Login.Contains(searchQuery, StringComparison.OrdinalIgnoreCase));
        }

        var users = filteredUsers.ToList();

        // Отрисовка
        RowsPanel.Children.Clear();

        if (users.Count == 0)
        {
            RowsPanel.Children.Add(new TextBlock
            {
                Text = "Пользователи по заданным фильтрам не найдены.",
                Margin = new Thickness(10, 14, 0, 0),
                Foreground = new SolidColorBrush(Color.Parse("#666"))
            });
            return;
        }

        int adminCount = allUsers.Count(u => u.Role == "admin");

        foreach (var user in users)
        {
            var row = new Grid();
            foreach (var length in HeaderRow.ColumnDefinitions.Select(d => d.Width))
                row.ColumnDefinitions.Add(new ColumnDefinition(length));

            // --- Логин ---
            var loginBlock = new TextBlock
            {
                Text = user.Login,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(6, 4),
                FontSize = 11,
                FontWeight = FontWeight.Normal,
                Foreground = new SolidColorBrush(Color.Parse("#455A64")),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(loginBlock, 0);
            row.Children.Add(loginBlock);

            // --- Роль ---
            var roleText = user.Role == "admin" ? "Администратор" : "Пользователь";
            var roleColor = user.Role == "admin" ? "#D32F2F" : "#388E3C";

            var roleBlock = new TextBlock
            {
                Text = roleText,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(6, 4),
                FontSize = 11,
                FontWeight = FontWeight.SemiBold,
                Foreground = new SolidColorBrush(Color.Parse(roleColor)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(roleBlock, 1);
            row.Children.Add(roleBlock);

            // --- Действия ---
            bool isSelf = string.Equals(user.Login, _currentUser, StringComparison.OrdinalIgnoreCase);
            bool isLastAdmin = user.Role == "admin" && adminCount <= 1;

            var actionsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(6, 4)
            };

            // Кнопка смены роли
            var toggleRoleBtn = new Button
            {
                Content = user.Role == "admin" ? "Сделать пользователем" : "Сделать админом",
                FontSize = 11,
                Margin = new Thickness(0, 0, 8, 0),
                MinWidth = 140,
                IsEnabled = !isSelf && !isLastAdmin
            };
            if (isSelf)
                ToolTip.SetTip(toggleRoleBtn, "Нельзя изменить собственную роль.");
            else if (isLastAdmin)
                ToolTip.SetTip(toggleRoleBtn, "Нельзя понизить последнего администратора.");

            toggleRoleBtn.Click += (s, e) => ToggleRole(user.Login);

            // Кнопка смены пароля
            var changePassBtn = new Button
            {
                Content = "Изменить пароль",
                FontSize = 11,
                Margin = new Thickness(0, 0, 8, 0),
                MinWidth = 120
            };
            changePassBtn.Click += (s, e) => ChangePassword(user.Login);

            // Кнопка удаления
            var deleteBtn = new Button
            {
                Content = "Удалить",
                FontSize = 11,
                MinWidth = 90,
                IsEnabled = !isSelf && !isLastAdmin
            };
            if (isSelf)
                ToolTip.SetTip(deleteBtn, "Нельзя удалить самого себя.");
            else if (isLastAdmin)
                ToolTip.SetTip(deleteBtn, "Нельзя удалить последнего администратора.");

            deleteBtn.Click += (s, e) => DeleteUser(user.Login);

            actionsPanel.Children.Add(toggleRoleBtn);
            actionsPanel.Children.Add(changePassBtn);
            actionsPanel.Children.Add(deleteBtn);

            Grid.SetColumn(actionsPanel, 2);
            row.Children.Add(actionsPanel);

            RowsPanel.Children.Add(row);
        }
    }

    private void Filter_Changed(object? sender, SelectionChangedEventArgs e)
    {
        ReloadAndShow();
    }

    private void LoginSearchBox_TextChanged(object? sender, TextChangedEventArgs e)
    {
        ReloadAndShow();
    }

    private void Reset_Click(object? sender, RoutedEventArgs e)
    {
        RoleFilterBox.SelectedIndex = 0;
        LoginSearchBox.Text = string.Empty;
        ReloadAndShow();
    }

    private void ToggleRole(string login)
    {
        if (string.Equals(login, _currentUser, StringComparison.OrdinalIgnoreCase))
        {
            DialogHelper.Show(this, "Запрещено",
                "Нельзя изменить собственную роль.", isError: true);
            return;
        }

        var user = UserRepository.Find(login);
        if (user == null) return;

        if (user.Role == "admin")
        {
            int adminCount = UserRepository.GetAllUsers().Count(u => u.Role == "admin");
            if (adminCount <= 1)
            {
                DialogHelper.Show(this, "Запрещено",
                    "Нельзя понизить последнего администратора.", isError: true);
                return;
            }
        }

        string newRole = user.Role == "admin" ? "user" : "admin";
        if (UserRepository.UpdateRole(login, newRole))
            ReloadAndShow();
    }

    private void ChangePassword(string login)
    {
        var dialog = new Window
        {
            Title = $"Новый пароль для «{login}»",
            Width = 400,
            Height = 260,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var grid = new Grid { Margin = new Thickness(12) };
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); // поля
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); // ошибка
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Star)); // кнопки

        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(new TextBlock { Text = "Новый пароль (не короче 4 символов):" });
        var passBox = new TextBox { PasswordChar = '●' };
        panel.Children.Add(passBox);

        panel.Children.Add(new TextBlock { Text = "Повторите пароль:" });
        var passBox2 = new TextBox { PasswordChar = '●' };
        panel.Children.Add(passBox2);

        Grid.SetRow(panel, 0);
        grid.Children.Add(panel);

        var errorText = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.Parse("#D32F2F")),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 6, 0, 0)
        };
        Grid.SetRow(errorText, 1);
        grid.Children.Add(errorText);

        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        var okBtn = new Button { Content = "Сохранить", MinWidth = 100, Margin = new Thickness(0, 0, 8, 0) };
        var cancelBtn = new Button { Content = "Отмена", MinWidth = 100 };
        btnPanel.Children.Add(okBtn);
        btnPanel.Children.Add(cancelBtn);

        Grid.SetRow(btnPanel, 2);
        grid.Children.Add(btnPanel);

        okBtn.Click += (s, e) =>
        {
            var p1 = passBox.Text ?? string.Empty;
            var p2 = passBox2.Text ?? string.Empty;

            if (p1.Length < 4)
            {
                errorText.Text = "Пароль должен быть не короче 4 символов.";
                return;
            }
            if (!string.Equals(p1, p2, StringComparison.Ordinal))
            {
                errorText.Text = "Пароли не совпадают.";
                return;
            }
            if (!UserRepository.ChangePassword(login, p1))
            {
                errorText.Text = "Не удалось сохранить пароль.";
                return;
            }

            dialog.Close();
            DialogHelper.Show(this, "Готово",
                $"Пароль пользователя «{login}» изменён.");
        };

        cancelBtn.Click += (s, e) => dialog.Close();

        dialog.Content = grid;
        dialog.ShowDialog(this);
    }

    private void DeleteUser(string login)
    {
        if (string.Equals(login, _currentUser, StringComparison.OrdinalIgnoreCase))
        {
            DialogHelper.Show(this, "Запрещено",
                "Нельзя удалить самого себя.", isError: true);
            return;
        }

        var target = UserRepository.Find(login);
        if (target == null) return;

        if (target.Role == "admin")
        {
            int adminCount = UserRepository.GetAllUsers().Count(u => u.Role == "admin");
            if (adminCount <= 1)
            {
                DialogHelper.Show(this, "Запрещено",
                    "Нельзя удалить последнего администратора.", isError: true);
                return;
            }
        }

        var window = new Window
        {
            Title = "Подтверждение",
            Width = 340,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var grid = new Grid { Margin = new Thickness(12) };
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        grid.Children.Add(new TextBlock
        {
            Text = $"Вы уверены, что хотите удалить пользователя '{login}'?\nЭто действие нельзя отменить.",
            TextWrapping = TextWrapping.Wrap
        });

        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        var yesBtn = new Button { Content = "Да, удалить", MinWidth = 100, Margin = new Thickness(0, 12, 8, 0) };
        var noBtn = new Button { Content = "Отмена", MinWidth = 100, Margin = new Thickness(0, 12, 0, 0) };

        yesBtn.Click += (s, e) =>
        {
            UserRepository.Delete(login);
            window.Close();
            ReloadAndShow();
        };
        noBtn.Click += (s, e) => window.Close();

        btnPanel.Children.Add(yesBtn);
        btnPanel.Children.Add(noBtn);
        Grid.SetRow(btnPanel, 1);
        grid.Children.Add(btnPanel);

        window.Content = grid;
        window.ShowDialog(this);
    }

    private void Refresh_Click(object? sender, RoutedEventArgs e) => ReloadAndShow();
    private void Close_Click(object? sender, RoutedEventArgs e) => Close();

    private static void AddRow(Grid grid, (string Text, bool IsHeader)[] cells, bool isHeader)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            var block = new TextBlock
            {
                Text = cells[i].Text,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(6, 4),
                FontSize = isHeader ? 12 : 11,
                FontWeight = isHeader ? FontWeight.SemiBold : FontWeight.Normal,
                Foreground = isHeader
                    ? new SolidColorBrush(Color.Parse("#37474F"))
                    : new SolidColorBrush(Color.Parse("#455A64")),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(block, i);
            grid.Children.Add(block);
        }
        if (isHeader)
            grid.Background = new SolidColorBrush(Color.Parse("#ECEFF1"));
    }
}