using System;
using System.Text;
using Avalonia.Controls;

namespace heapsort;

public sealed class NumberTextBox : TextBox
{
    // ГЛАВНОЕ ИСПРАВЛЕНИЕ: заставляем Avalonia применять к этому контролу
    protected override Type StyleKeyOverride => typeof(TextBox);

    /// <summary>Возникает, когда запрещённые символы были заблокированы.</summary>
    public event EventHandler? InvalidInput;

    public NumberTextBox()
    {
        TextChanged += OnTextChangedSanitize;
    }

    private bool _sanitizing;

    private void OnTextChangedSanitize(object? sender, TextChangedEventArgs e)
    {
        if (_sanitizing) return;

        string current = Text ?? string.Empty;
        var allowed = new StringBuilder(current.Length);
        bool blocked = false;

        foreach (char ch in current)
        {
            if (char.IsDigit(ch) || ch == ' ' || ch == '-' || ch == '.' || ch == ',')
            {
                allowed.Append(ch);
            }
            else
            {
                blocked = true;
            }
        }

        if (blocked)
        {
            _sanitizing = true;
            CaretIndex = 0;
            Text = allowed.ToString();
            CaretIndex = Text.Length;
            _sanitizing = false;
            InvalidInput?.Invoke(this, EventArgs.Empty);
        }
    }
}