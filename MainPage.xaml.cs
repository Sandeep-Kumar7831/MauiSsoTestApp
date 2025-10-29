#if ANDROID
using MauiSsoLibrary.Platforms.Android.Services;
using Android.Content;
#endif
using MauiSsoLibrary.Services;

namespace MauiSsoTestApp
{
    public partial class MainPage : ContentPage
    {
#if ANDROID
        private SsoServiceClient? _serviceClient;
#endif
        private readonly IOidcAuthService? _authService;
        private readonly ITokenStore _tokenStore;

        public MainPage(ITokenStore tokenStore)
        {
            InitializeComponent();
            _tokenStore = tokenStore;

            // Try to get auth service from DI (may be null if not registered)
            try
            {
                _authService = Handler?.MauiContext?.Services?.GetService<IOidcAuthService>();
            }
            catch
            {
                // Service not registered, will be null
            }

#if ANDROID
            InitializeServiceClient();
#else
            ServiceStatusLabel.Text = "Service only available on Android";
            ConnectButton.IsEnabled = false;
#endif
        }

#if ANDROID
        private void InitializeServiceClient()
        {
            try
            {
                // Get Android context - try multiple methods
                Context? context = null;

                if (Platform.CurrentActivity != null)
                {
                    context = Platform.CurrentActivity;
                }
                else if (Android.App.Application.Context != null)
                {
                    context = Android.App.Application.Context;
                }

                if (context == null)
                {
                    throw new InvalidOperationException("Cannot get Android context");
                }

                _serviceClient = new SsoServiceClient(context);

                _serviceClient.ConnectionChanged += OnServiceConnectionChanged;
            }
            catch (Exception ex)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    DisplayAlert("Error", $"Failed to initialize service client: {ex.Message}", "OK");
                });
            }
        }

        public void OnServiceConnectionChanged(object? sender, EventArgs e)
        {
            if (sender is SsoServiceClient client)
            {
                bool isConnected = client.IsConnected;
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    UpdateConnectionUI(isConnected);
                });
            }
        }

        private void UpdateConnectionUI(bool isConnected)
        {
            if (isConnected)
            {
                ServiceStatusLabel.Text = "✅ Connected to Service";
                ServiceStatusLabel.TextColor = Colors.Green;
                ConnectButton.IsEnabled = false;
                DisconnectButton.IsEnabled = true;
                CheckAuthButton.IsEnabled = true;
                GetTokenButton.IsEnabled = true;
                LogoutButton.IsEnabled = true;

                AppendResult("Connected to SSO service successfully!");
            }
            else
            {
                ServiceStatusLabel.Text = "❌ Disconnected";
                ServiceStatusLabel.TextColor = Colors.Red;
                ConnectButton.IsEnabled = true;
                DisconnectButton.IsEnabled = false;
                CheckAuthButton.IsEnabled = false;
                GetTokenButton.IsEnabled = false;
                LogoutButton.IsEnabled = false;
            }
        }

        private void OnConnectClicked(object sender, EventArgs e)
        {
            try
            {
                ServiceStatusLabel.Text = "🔄 Connecting...";
                ServiceStatusLabel.TextColor = Colors.Orange;

                bool success = _serviceClient?.Connect() ?? false;

                if (!success)
                {
                    ServiceStatusLabel.Text = "❌ Connection Failed";
                    ServiceStatusLabel.TextColor = Colors.Red;
                    DisplayAlert("Error", "Failed to connect to service. Make sure the service is running.", "OK");
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", $"Connection error: {ex.Message}", "OK");
            }
        }

        private void OnDisconnectClicked(object sender, EventArgs e)
        {
            try
            {
                _serviceClient?.Disconnect();
                AppendResult("Disconnected from service");
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", $"Disconnect error: {ex.Message}", "OK");
            }
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            if (_authService == null)
            {
                await DisplayAlert("Info",
                    "IOidcAuthService is not registered. Please uncomment the registration in:\n\n" +
                    "1. Library: Extensions/SsoServiceExtensions.cs\n" +
                    "2. App: MauiProgram.cs",
                    "OK");
                return;
            }

            try
            {
                LoginButton.IsEnabled = false;
                LoginButton.Text = "Logging in...";

                var result = await _authService.LoginAsync();

                if (result.IsSuccess)
                {
                    await DisplayAlert("Success", "Login successful! Tokens saved to service.", "OK");
                    AppendResult($"Login successful at {DateTime.Now:HH:mm:ss}");

                    // If connected, check auth status
                    if (_serviceClient?.IsConnected ?? false)
                    {
                        bool isAuth = _serviceClient.IsAuthenticated();
                        AppendResult($"Service auth status: {isAuth}");
                    }
                }
                else
                {
                    await DisplayAlert("Error",
                        $"Login failed:\n{result.Error}\n{result.ErrorDescription}",
                        "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Login exception: {ex.Message}", "OK");
            }
            finally
            {
                LoginButton.IsEnabled = true;
                LoginButton.Text = "Perform Login (One-time)";
            }
        }

        private void OnCheckAuthClicked(object sender, EventArgs e)
        {
            try
            {
                if (_serviceClient == null || !_serviceClient.IsConnected)
                {
                    DisplayAlert("Error", "Not connected to service", "OK");
                    return;
                }

                bool isAuth = _serviceClient.IsAuthenticated();
                AppendResult($"Authentication Status: {(isAuth ? "✅ Authenticated" : "❌ Not Authenticated")}");

                if (!isAuth)
                {
                    AppendResult("Hint: Use 'Perform Login' button to authenticate");
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", $"Check auth error: {ex.Message}", "OK");
            }
        }

        private void OnGetTokenClicked(object sender, EventArgs e)
        {
            try
            {
                if (_serviceClient == null || !_serviceClient.IsConnected)
                {
                    DisplayAlert("Error", "Not connected to service", "OK");
                    return;
                }

                var accessToken = _serviceClient.GetAccessToken();

                if (!string.IsNullOrEmpty(accessToken))
                {
                    var preview = accessToken.Length > 100
                        ? $"{accessToken.Substring(0, 50)}...{accessToken.Substring(accessToken.Length - 30)}"
                        : accessToken;

                    AppendResult($"Access Token Retrieved:\n{preview}\n(Length: {accessToken.Length})");
                }
                else
                {
                    AppendResult("No access token available. Please login first.");
                }
            }
            catch (Exception ex)
            {
                DisplayAlert("Error", $"Get token error: {ex.Message}", "OK");
            }
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            try
            {
                if (_serviceClient == null || !_serviceClient.IsConnected)
                {
                    await DisplayAlert("Error", "Not connected to service", "OK");
                    return;
                }

                bool confirm = await DisplayAlert("Confirm",
                    "This will clear all tokens from the service. Continue?",
                    "Yes", "No");

                if (confirm)
                {
                    _serviceClient.Logout();
                    AppendResult("Logged out successfully. All tokens cleared.");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Logout error: {ex.Message}", "OK");
            }
        }
#else
        // Stub methods for non-Android platforms
        private void OnConnectClicked(object sender, EventArgs e) { }
        private void OnDisconnectClicked(object sender, EventArgs e) { }
        private void OnLoginClicked(object sender, EventArgs e) { }
        private void OnCheckAuthClicked(object sender, EventArgs e) { }
        private void OnGetTokenClicked(object sender, EventArgs e) { }
        private void OnLogoutClicked(object sender, EventArgs e) { }
#endif

        private void AppendResult(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            ResultsLabel.Text = $"[{timestamp}] {message}\n\n{ResultsLabel.Text}";
        }

        private async void OnCopyClicked(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(ResultsLabel.Text))
            {
                await Clipboard.SetTextAsync(ResultsLabel.Text);
                await DisplayAlert("Success", "Results copied to clipboard", "OK");
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
#if ANDROID
            // Optional: Disconnect when page closes
            // Uncomment if you want to disconnect when navigating away
            // _serviceClient?.Disconnect();
#endif
        }
    }
}