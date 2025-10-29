using Android.App;
using Android.Content.PM;

namespace MauiSsoTestApp.Platforms.Android
{
  
    //    DataHost = "callback")]
    [Activity(NoHistory = true, LaunchMode = LaunchMode.SingleTop, Exported = true)]
    [IntentFilter(new[] { global::Android.Content.Intent.ActionView },
              Categories = new[] {  global::Android.Content.Intent.CategoryDefault,
            global::Android.Content.Intent.CategoryBrowsable },
              DataScheme = CALLBACK_SCHEME)]
    public class WebAuthenticationCallbackActivity : WebAuthenticatorCallbackActivity
    {
        const string CALLBACK_SCHEME = "cfauth";
    }
}