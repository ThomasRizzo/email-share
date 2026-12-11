using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using EmailShare.Services;

namespace EmailShare;

public partial class ConfirmWindow : Window
{
    private readonly Func<Task> _send;
    private bool _sending;

    public ConfirmWindow(SharePrompt prompt, byte[] png, Func<Task> send)
    {
        _send = send;
        InitializeComponent();
        HeadingText.Text = prompt.Heading;
        DetailText.Text = prompt.Detail;
        AddressText.Text = prompt.AddressLine;
        NoteText.Text = prompt.Note;
        if (png.Length == 0)
        {
            PreviewBorder.Visibility = Visibility.Collapsed;
            return;
        }

        PreviewImage.Source = LoadPng(png);
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        if (_sending)
            return;

        _sending = true;
        SendButton.IsEnabled = false;
        CancelButton.IsEnabled = false;
        StatusText.Text = "Sending…";
        try
        {
            await _send();
            StatusText.Text = "Sent";
            await Task.Delay(2200);
            _sending = false;
            DialogResult = true;
        }
        catch (GmailSendException ex)
        {
            StatusText.Text = ex.UserMessage;
            SendButton.IsEnabled = true;
            CancelButton.IsEnabled = true;
            _sending = false;
        }
        catch (Exception)
        {
            StatusText.Text = "The email did not send. Ask a family member to open Settings and send a test email.";
            SendButton.IsEnabled = true;
            CancelButton.IsEnabled = true;
            _sending = false;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (_sending)
            return;

        DialogResult = false;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_sending)
            e.Cancel = true;

        base.OnClosing(e);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && !_sending)
        {
            e.Handled = true;
            DialogResult = false;
        }
    }

    private static BitmapImage LoadPng(byte[] png)
    {
        using var stream = new MemoryStream(png);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }
}
