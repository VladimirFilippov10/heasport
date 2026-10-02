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
    public AdminWindow()
    {
        InitializeComponent();
        BuildGrid();
        ReloadAndShow();
    }

    private void BuildGrid()
    {
        var definitions = new[]
        {
            new GridLength(1, GridUnitType.Star), // Логин
            new GridLength(140),                  // Роль
            new GridLength(260)                   // Действия
        };
        foreach (var length in definitions) HeaderRow.ColumnDefinitions.Add(new ColumnDefinition(length));
        
        AddRow(HeaderRow, new[]
        {
            ("Логин", true), ("Роль", true), ("Действия", true)
        }, true);
    }

    private void ReloadAndShow()
    {
        var users = UserRepository.GetAllUsers(); // Теперь этот метод существует
        RowsPanel.Children.Clear();

        if (users.Count == 0)
        {
            RowsPanel.Children.Add(new TextBlock
            {
                Text = "Пользователи не найдены.",
                Margin = new Thickness(10, 14, 0, 0),
                Foreground = new SolidColorBrush(Color.Parse("#666"))
            });
            return;
        }

        foreach (var user in users)
        {
            var row = new Grid();
            foreach (var length in HeaderRow.ColumnDefinitions.Select(d => d.Width))
                row.ColumnDefinitions.Add(new ColumnDefinition(length));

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

            var actionsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4) };
            
            var toggleRoleBtn = new Button
            {
                Content = user.Role == "admin" ? "Сделать пользователем" : "Сделать админом",
                FontSize = 11,
                Margin = new Thickness(0, 0, 8, 0),
                MinWidth = 140
            };
            toggleRoleBtn.Click += (s, e) => ToggleRole(user.Login);

            var deleteBtn = new Button
            {
                Content = "Удалить",
                FontSize = 11,
                MinWidth = 90
            };
            deleteBtn.Click += (s, e) => DeleteUser(user.Login);

            actionsPanel.Children.Add(toggleRoleBtn);
            actionsPanel.Children.Add(deleteBtn);

            Grid.SetColumn(actionsPanel, 2);
            row.Children.Add(actionsPanel);

            RowsPanel.Children.Add(row);
        }
    }

    private void ToggleRole(string login)
    {
        var user = UserRepository.Find(login);
        if (user == null) return;

        string newRole = user.Role == "admin" ? "user" : "admin";
        if (UserRepository.UpdateRole(login, newRole)) // Теперь этот метод существует
        {
            ReloadAndShow();
        }
    }

    private void DeleteUser(string login)
    {
        var window = new Window { Title = "Подтверждение", Width = 340, Height = 160, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var grid = new Grid { Margin = new Thickness(12) };
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        
        grid.Children.Add(new TextBlock 
        { 
            Text = $"Вы уверены, что хотите удалить пользователя '{login}'?\nЭто действие нельзя отменить.", 
            TextWrapping = TextWrapping.Wrap 
        });
        
        var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var yesBtn = new Button { Content = "Да, удалить", MinWidth = 100, Margin = new Thickness(0, 12, 8, 0) };
        var noBtn = new Button { Content = "Отмена", MinWidth = 100, Margin = new Thickness(0, 12, 0, 0) };
        
        yesBtn.Click += (s, e) => {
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
        {
            grid.Background = new SolidColorBrush(Color.Parse("#ECEFF1"));
        }
    }
}