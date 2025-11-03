using Microsoft.Extensions.Logging;
using MauiSsoLibrary.Extensions;
using MauiSsoLibrary.Services;
using Duende.IdentityModel.OidcClient.DPoP;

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

            // Register SSO Configuration with DPoP enabled
            builder.Services.AddMauiSso(config =>
            {
                config.Authority = "https://dev.psshub.honeywell.com/realms/catalystfabric";
                config.ClientId = "cf_honeywell_launcher";
                config.RedirectUri = "cfauth://com.honeywell.tools.honeywelllauncher/callback";
                config.PostLogoutRedirectUri = "cfauth://com.honeywell.tools.honeywelllauncher/callback";
                config.Scope = "openid email profile";
                config.EnableAndroidService = true;
                config.EnableDPoP = true; // Enable DPoP
            });

            // Register Token Store (platform-specific)
            builder.Services.AddSingleton<ITokenStore>(sp =>
            {
#if ANDROID
                var context = Android.App.Application.Context;
                if (context == null)
                    throw new InvalidOperationException("Android Application Context is null");
                System.Diagnostics.Debug.WriteLine("MauiProgram: Registering SharedTokenStore with DPoP");
                return new SharedTokenStore(context);
#else
                System.Diagnostics.Debug.WriteLine("MauiProgram: Registering TokenStore with DPoP");
                return new TokenStore();
#endif
            });

            // Register DPoP JWK Manager
            builder.Services.AddSingleton<IDPoPJwkManager>(sp =>
            {
                System.Diagnostics.Debug.WriteLine("MauiProgram: Registering DPoPJwkManager");
                return new DPoPJwkManager(sp.GetRequiredService<ITokenStore>());
            });

            // Register OIDC Auth Service - choose between standard or DPoP-enabled
            builder.Services.AddSingleton<IOidcAuthService>(sp =>
            {
                var config = sp.GetRequiredService<SsoConfiguration>();
                var tokenStore = sp.GetRequiredService<ITokenStore>();

                if (config.EnableDPoP)
                {
                    System.Diagnostics.Debug.WriteLine("MauiProgram: Registering OidcAuthServiceDPoP");
                    var jwkManager = sp.GetRequiredService<IDPoPJwkManager>();
                    return new OidcAuthServiceDPoP(tokenStore, config, jwkManager);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("MauiProgram: Registering OidcAuthService (no DPoP)");
                    return new OidcAuthService(tokenStore, config);
                }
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