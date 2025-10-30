using Microsoft.Extensions.Logging;
using MauiSsoLibrary.Extensions;
using MauiSsoLibrary.Services;

namespace MauiSsoTestApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                 .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Register SSO Configuration (needed for initial login)
            builder.Services.AddMauiSso(config =>
            {
                config.Authority = "https://dev.psshub.honeywell.com/realms/catalystfabric";
                config.ClientId = "cf_honeywell_launcher";
                config.RedirectUri = "cfauth://com.honeywell.tools.honeywelllauncher/callback";
                config.PostLogoutRedirectUri = "cfauth://com.honeywell.tools.honeywelllauncher/callback";
                config.Scope = "openid email profile";
                config.EnableAndroidService = true;
            });

            // Register services - MAKE SURE THESE ARE REGISTERED
            builder.Services.AddSingleton<IOidcAuthService, OidcAuthService>();
            builder.Services.AddSingleton<ITokenStore>(sp =>
            {
                var context = Android.App.Application.Context;
                if (context == null)
                    throw new InvalidOperationException("Android Application Context is null");

                System.Diagnostics.Debug.WriteLine("SsoServiceExtensions: Registering SharedTokenStore");
                return new SharedTokenStore(context);
            });

            // Register Pages - MainPage will receive IOidcAuthService via DI
            builder.Services.AddTransient<MainPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}