using System.Windows;

namespace EmailShare;

public partial class NoticeWindow : Window
{
    public NoticeWindow(string message, bool showOk)
    {
        InitializeComponent();
        MessageText.Text = message;
        if (!showOk)
        {
            OkButton.Visibility = Visibility.Collapsed;
            ShowInTaskbar = false;
        }
    }

    public static void ShowMessage(string message)
    {
        var window = new NoticeWindow(message, showOk: true);
        window.ShowDialog();
    }

    public static NoticeWindow ShowSplash(string message)
    {
        var window = new NoticeWindow(message, showOk: false);
        window.Show();
        return window;
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
