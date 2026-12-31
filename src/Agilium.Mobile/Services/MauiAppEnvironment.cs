using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

public sealed class MauiAppEnvironment : IAppEnvironment
{
    public string AppVersion => AppInfo.Current.VersionString;
}
