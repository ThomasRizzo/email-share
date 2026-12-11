using System.Text;

namespace EmailShare.Services;

internal static class WindowsUser
{
    public static string DisplayName()
    {
        var capacity = 256;
        var buffer = new StringBuilder(capacity);
        if (NativeMethods.GetUserNameEx(NativeMethods.NameDisplay, buffer, ref capacity) != 0 && buffer.Length > 0)
            return buffer.ToString();

        return Environment.UserName;
    }
}
