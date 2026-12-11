using System.Runtime.ExceptionServices;
using System.Windows.Automation;
using EmailShare.Models;

namespace EmailShare.Services;

public interface IEdgeUrlReader
{
    EdgePage Read(IntPtr foregroundWindow);
}

public sealed class EdgeUrlReader : IEdgeUrlReader
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(4);

    private readonly IAppLog _log;

    public EdgeUrlReader(IAppLog? log = null)
    {
        _log = log ?? NullAppLog.Instance;
    }

    public EdgePage Read(IntPtr foregroundWindow)
    {
        var outcome = StaThread.Run(() => ReadCore(foregroundWindow), Timeout);
        if (!outcome.Completed)
        {
            _log.Error("Edge address read timed out");
            return new EdgePage(null, null, ForegroundTracker.TitleOf(foregroundWindow));
        }

        if (!outcome.Value.EdgeWindowFound)
            _log.Error("No Edge window was recognized");
        else if (string.IsNullOrWhiteSpace(outcome.Value.Page.Url))
            _log.Error("Edge address was not available");

        return outcome.Value.Page;
    }

    private static EdgeRead ReadCore(IntPtr foregroundWindow)
    {
        var foregroundTitle = ForegroundTracker.TitleOf(foregroundWindow);
        IntPtr edgeWindow;
        try
        {
            edgeWindow = ForegroundTracker.IsEdgeBrowser(foregroundWindow)
                ? foregroundWindow
                : ForegroundTracker.FindTopmostEdge();
        }
        catch (Exception)
        {
            return new EdgeRead(new EdgePage(null, null, foregroundTitle), false);
        }

        if (edgeWindow == IntPtr.Zero)
            return new EdgeRead(new EdgePage(null, null, foregroundTitle), false);

        var pageTitle = TitleCleanup.CleanEdgeTitle(ForegroundTracker.TitleOf(edgeWindow));
        string? url = null;
        try
        {
            url = UrlCleanup.Normalize(ReadOmnibox(edgeWindow));
        }
        catch (Exception)
        {
            url = null;
        }

        return new EdgeRead(new EdgePage(url, pageTitle, foregroundTitle), true);
    }

    private static string? ReadOmnibox(IntPtr hwnd)
    {
        var window = AutomationElement.FromHandle(hwnd);
        if (window is null)
            return null;

        // Walk the browser chrome only. A full descendant search also enters the page,
        // and a large page can use the whole timeout before the address bar is reached.
        var omnibox = FindOmnibox(window, 0);
        var value = ReadValue(omnibox);
        if (!string.IsNullOrWhiteSpace(value))
            return value;

        return ReadText(omnibox);
    }

    private const int MaxWalkDepth = 20;

    private static AutomationElement? FindOmnibox(AutomationElement element, int depth)
    {
        if (depth > MaxWalkDepth)
            return null;

        string className;
        ControlType? controlType;
        string automationId;
        try
        {
            className = element.Current.ClassName ?? "";
            controlType = element.Current.ControlType;
            automationId = element.Current.AutomationId ?? "";
        }
        catch (ElementNotAvailableException)
        {
            return null;
        }

        if (className == "OmniboxViewViews")
            return element;

        if (className == "Chrome_RenderWidgetHostHWND" || controlType == ControlType.Document)
            return null;

        AutomationElementCollection children;
        try
        {
            children = element.FindAll(TreeScope.Children, Condition.TrueCondition);
        }
        catch (ElementNotAvailableException)
        {
            return null;
        }

        AutomationElement? byId = null;
        foreach (AutomationElement child in children)
        {
            var found = FindOmnibox(child, depth + 1);
            if (found is null)
                continue;

            string foundClass;
            try
            {
                foundClass = found.Current.ClassName ?? "";
            }
            catch (ElementNotAvailableException)
            {
                continue;
            }

            if (foundClass == "OmniboxViewViews")
                return found;

            byId ??= found;
        }

        if (byId is not null)
            return byId;

        if (automationId == "omniboxInput" && controlType == ControlType.Edit)
            return element;

        return null;
    }

    private static string? ReadValue(AutomationElement? element)
    {
        if (element is null)
            return null;
        if (!element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern))
            return null;
        if (pattern is not ValuePattern valuePattern)
            return null;

        var text = valuePattern.Current.Value;
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static string? ReadText(AutomationElement? element)
    {
        if (element is null)
            return null;
        if (!element.TryGetCurrentPattern(TextPattern.Pattern, out var pattern))
            return null;
        if (pattern is not TextPattern textPattern)
            return null;

        var text = textPattern.DocumentRange.GetText(2048);
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private readonly record struct EdgeRead(EdgePage Page, bool EdgeWindowFound);
}

internal static class StaThread
{
    public readonly record struct Result<T>(bool Completed, T Value);

    public static Result<T> Run<T>(Func<T> work, TimeSpan timeout)
    {
        T? value = default;
        Exception? error = null;
        using var done = new ManualResetEventSlim(false);
        var thread = new Thread(() =>
        {
            try
            {
                value = work();
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                done.Set();
            }
        })
        {
            IsBackground = true,
            Name = "EmailShare.Uia"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        if (!done.Wait(timeout))
            return new Result<T>(false, default!);

        if (error is not null)
            ExceptionDispatchInfo.Capture(error).Throw();

        return new Result<T>(true, value!);
    }
}
