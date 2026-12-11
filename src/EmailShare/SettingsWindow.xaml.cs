using System.Windows;
using System.Windows.Controls;
using EmailShare.Models;
using EmailShare.Services;

namespace EmailShare;

public partial class SettingsWindow : Window
{
    private readonly string? _existingPassword;
    private readonly IGmailSender _gmail;
    private readonly Func<AppSettings, string?, string?> _save;
    private bool _closed;
    private bool _syncingPassword;

    public SettingsWindow(
        AppSettings settings,
        string? existingPassword,
        IGmailSender gmail,
        Func<AppSettings, string?, string?> save)
    {
        _existingPassword = string.IsNullOrWhiteSpace(existingPassword) ? null : existingPassword;
        _gmail = gmail;
        _save = save;
        InitializeComponent();

        FromBox.Text = settings.FromAddress;
        ToBox.Text = settings.ToAddress;
        NameBox.Text = settings.RecipientName;
        StartCheck.IsChecked = settings.StartWithWindows;
        SelectCorner(settings.Corner);
        PasswordHint.Text = _existingPassword is null
            ? "Paste the 16-character app password."
            : "A password is already saved. Leave this blank to keep it.";

        var monitors = MonitorCatalog.All();
        MonitorBox.ItemsSource = monitors;
        DisplayMonitor? match = null;
        if (!string.IsNullOrWhiteSpace(settings.MonitorDeviceName))
        {
            match = monitors.FirstOrDefault(monitor =>
                string.Equals(monitor.DeviceName, settings.MonitorDeviceName, StringComparison.OrdinalIgnoreCase));
        }

        MonitorBox.SelectedItem = match
            ?? monitors.FirstOrDefault(monitor => monitor.IsPrimary)
            ?? monitors.FirstOrDefault();

        UpdateNamePreview();
        DialogPlacement.Prepare(this, MonitorCatalog.Resolve(settings.MonitorDeviceName));
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        base.OnClosed(e);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!TryRead(out var settings, out var password, out var error))
        {
            MessageText.Text = error;
            return;
        }

        var saveError = _save(settings, password);
        if (saveError is not null)
        {
            MessageText.Text = saveError;
            return;
        }

        DialogResult = true;
    }

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        if (!TryRead(out var settings, out var typedPassword, out var error))
        {
            MessageText.Text = error;
            return;
        }

        var password = string.IsNullOrWhiteSpace(typedPassword) ? _existingPassword : SettingsStore.StripPassword(typedPassword);
        if (string.IsNullOrWhiteSpace(password))
        {
            MessageText.Text = "Paste the Gmail app password.";
            return;
        }

        SetBusy(true);
        MessageText.Text = "Sending a test email…";
        try
        {
            await _gmail.SendAsync(
                EmailComposer.TestMessage(settings.ToAddress, settings.RecipientName),
                settings.FromAddress,
                password,
                CancellationToken.None);
            if (!_closed)
                MessageText.Text = $"Sent a test email to {settings.ToAddress}.";
        }
        catch (GmailSendException ex)
        {
            if (!_closed)
                MessageText.Text = ex.UserMessage;
        }
        catch (Exception)
        {
            if (!_closed)
                MessageText.Text = "The email did not send. Check the Gmail address and the app password.";
        }
        finally
        {
            if (!_closed)
                SetBusy(false);
        }
    }

    private void ShowPassword_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncingPassword)
            return;

        _syncingPassword = true;
        if (ShowPasswordCheck.IsChecked == true)
        {
            PasswordRevealBox.Text = PasswordBox.Password;
            PasswordRevealBox.Visibility = Visibility.Visible;
            PasswordBox.Visibility = Visibility.Collapsed;
        }
        else
        {
            PasswordBox.Password = PasswordRevealBox.Text;
            PasswordBox.Visibility = Visibility.Visible;
            PasswordRevealBox.Visibility = Visibility.Collapsed;
        }

        _syncingPassword = false;
    }

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateNamePreview();

    private void UpdateNamePreview()
    {
        var name = NameBox.Text.Trim();
        NamePreview.Text = name.Length == 0
            ? "The share button will ask for a name."
            : $"The share button will ask: \"Send this to {name}?\"";
    }

    private bool TryRead(out AppSettings settings, out string? password, out string error)
    {
        settings = new AppSettings();
        password = null;
        var from = FromBox.Text.Trim();
        var to = ToBox.Text.Trim();
        var name = NameBox.Text.Trim();
        if (!EmailAddressRules.IsValid(from))
        {
            error = "Enter the Gmail address that sends the mail.";
            return false;
        }

        if (!EmailAddressRules.IsValid(to))
        {
            error = "Enter the email address that receives the mail.";
            return false;
        }

        if (name.Length == 0)
        {
            error = "Enter the name to show, such as Sam.";
            return false;
        }

        var typed = ShowPasswordCheck.IsChecked == true ? PasswordRevealBox.Text : PasswordBox.Password;
        var stripped = string.IsNullOrWhiteSpace(typed) ? "" : SettingsStore.StripPassword(typed);
        if (stripped.Length == 0 && string.IsNullOrWhiteSpace(_existingPassword))
        {
            error = "Paste the Gmail app password.";
            return false;
        }

        var selected = MonitorBox.SelectedItem as DisplayMonitor;
        settings = new AppSettings
        {
            FromAddress = from,
            ToAddress = to,
            RecipientName = name,
            Corner = SelectedCorner(),
            MonitorDeviceName = selected?.DeviceName,
            StartWithWindows = StartCheck.IsChecked == true
        };
        password = stripped.Length == 0 ? null : stripped;
        error = "";
        return true;
    }

    private ScreenCorner SelectedCorner()
    {
        if (CornerTopLeft.IsChecked == true)
            return ScreenCorner.TopLeft;
        if (CornerTopRight.IsChecked == true)
            return ScreenCorner.TopRight;
        if (CornerBottomLeft.IsChecked == true)
            return ScreenCorner.BottomLeft;
        return ScreenCorner.BottomRight;
    }

    private void SelectCorner(ScreenCorner corner)
    {
        switch (corner)
        {
            case ScreenCorner.TopLeft:
                CornerTopLeft.IsChecked = true;
                break;
            case ScreenCorner.TopRight:
                CornerTopRight.IsChecked = true;
                break;
            case ScreenCorner.BottomLeft:
                CornerBottomLeft.IsChecked = true;
                break;
            default:
                CornerBottomRight.IsChecked = true;
                break;
        }
    }

    private void SetBusy(bool busy)
    {
        SaveButton.IsEnabled = !busy;
        TestButton.IsEnabled = !busy;
        FromBox.IsEnabled = !busy;
        ToBox.IsEnabled = !busy;
        NameBox.IsEnabled = !busy;
        PasswordBox.IsEnabled = !busy;
        PasswordRevealBox.IsEnabled = !busy;
    }
}
