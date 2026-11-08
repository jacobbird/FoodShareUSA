using CommunityToolkit.Maui;
using FoodShareUSA.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FoodShareUSA
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            builder.Services.AddHttpClient<IRestaurantService, HttpRestaurantService>((serviceProvider, client) =>
            {
                var baseUrl = serviceProvider.GetRequiredService<IConfiguration>()["ApiSettings:BaseUrl"];

                if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
                {
                    throw new InvalidOperationException("ApiSettings:BaseUrl must be a valid absolute URI.");
                }

                client.BaseAddress = uri;
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddSingleton<ICartService, CartService>();
            builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
            builder.Services.AddTransient<AuthTokenHandler>();

            builder.Services.AddHttpClient<IAuthClientService, HttpAuthClientService>((serviceProvider, client) =>
            {
                var baseUrl = serviceProvider.GetRequiredService<IConfiguration>()["ApiSettings:BaseUrl"];

                if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
                {
                    throw new InvalidOperationException("ApiSettings:BaseUrl must be a valid absolute URI.");
                }

                client.BaseAddress = uri;
            });

            builder.Services.AddHttpClient<IOrderService, HttpOrderService>((serviceProvider, client) =>
            {
                var baseUrl = serviceProvider.GetRequiredService<IConfiguration>()["ApiSettings:BaseUrl"];

                if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
                {
                    throw new InvalidOperationException("ApiSettings:BaseUrl must be a valid absolute URI.");
                }

                client.BaseAddress = uri;
            }).AddHttpMessageHandler<AuthTokenHandler>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
