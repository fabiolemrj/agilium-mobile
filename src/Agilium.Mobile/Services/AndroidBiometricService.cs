using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

/// <summary>Desbloqueio biometrico via BiometricPrompt do Android (API 28+).</summary>
public sealed class AndroidBiometricService : IBiometricService
{
    public Task<bool> IsAvailableAsync()
    {
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null || !OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            return Task.FromResult(false);
        }

        var keyguard = activity.GetSystemService(Android.Content.Context.KeyguardService) as Android.App.KeyguardManager;
        var packageManager = activity.PackageManager;
        var hasBiometricHardware =
            packageManager?.HasSystemFeature(Android.Content.PM.PackageManager.FeatureFingerprint) == true
            || packageManager?.HasSystemFeature("android.hardware.biometrics.face") == true;

        return Task.FromResult(keyguard?.IsDeviceSecure == true && hasBiometricHardware);
    }

    public async Task<BiometricAuthResult> AuthenticateAsync(string title, string reason, CancellationToken cancellationToken = default)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(28) || !await IsAvailableAsync())
        {
            return BiometricAuthResult.Unavailable;
        }

        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null)
        {
            return BiometricAuthResult.Unavailable;
        }

        try
        {
            var executor = activity.MainExecutor;
            if (executor is null)
            {
                return BiometricAuthResult.Unavailable;
            }

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var prompt = new Android.Hardware.Biometrics.BiometricPrompt.Builder(activity)
                .SetTitle(title)
                .SetSubtitle(reason)
                .SetNegativeButton("Cancelar", executor, new CancelListener(completion))
                .Build();

            prompt.Authenticate(new Android.OS.CancellationSignal(), executor, new BiometricCallback(completion));

            using var registration = cancellationToken.Register(() => completion.TrySetResult(false));
            var succeeded = await completion.Task.ConfigureAwait(false);
            return succeeded ? BiometricAuthResult.Succeeded : BiometricAuthResult.Cancelled;
        }
        catch (Exception)
        {
            return BiometricAuthResult.Failed;
        }
    }

    private sealed class CancelListener : Java.Lang.Object, Android.Content.IDialogInterfaceOnClickListener
    {
        private readonly TaskCompletionSource<bool> _completion;

        public CancelListener(TaskCompletionSource<bool> completion)
        {
            _completion = completion;
        }

        public void OnClick(Android.Content.IDialogInterface? dialog, int which)
        {
            _completion.TrySetResult(false);
        }
    }

    private sealed class BiometricCallback : Android.Hardware.Biometrics.BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource<bool> _completion;

        public BiometricCallback(TaskCompletionSource<bool> completion)
        {
            _completion = completion;
        }

        public override void OnAuthenticationSucceeded(Android.Hardware.Biometrics.BiometricPrompt.AuthenticationResult? result)
        {
            _completion.TrySetResult(true);
        }

        public override void OnAuthenticationError(
            Android.Hardware.Biometrics.BiometricErrorCode errorCode,
            Java.Lang.ICharSequence? errString)
        {
            _completion.TrySetResult(false);
        }

        public override void OnAuthenticationFailed()
        {
            // Tentativa falhou; o BiometricPrompt permite novas tentativas ate o erro definitivo.
        }
    }
}
