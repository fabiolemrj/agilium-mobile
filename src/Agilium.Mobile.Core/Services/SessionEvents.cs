using Agilium.Mobile.Core.Models;

namespace Agilium.Mobile.Core.Services;

public sealed class SessionChangedEventArgs : EventArgs
{
    public SessionChangedEventArgs(SessionState? session, SessionEndReason? reason)
    {
        Session = session;
        Reason = reason;
    }

    public SessionState? Session { get; }

    public SessionEndReason? Reason { get; }
}

public sealed class SessionExpiredEventArgs : EventArgs
{
    public SessionExpiredEventArgs(SessionEndReason reason, SessionState? previousSession)
    {
        Reason = reason;
        PreviousSession = previousSession;
    }

    public SessionEndReason Reason { get; }

    public SessionState? PreviousSession { get; }
}

public sealed class SessionExpirationStateEventArgs : EventArgs
{
    public SessionExpirationStateEventArgs(TimeSpan remaining, bool isExpiringSoon)
    {
        Remaining = remaining;
        IsExpiringSoon = isExpiringSoon;
    }

    public TimeSpan Remaining { get; }

    public bool IsExpiringSoon { get; }
}
