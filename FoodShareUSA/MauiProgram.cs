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
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddHttpClient<IOrderWorkflowClient, HttpOrderWorkflowClient>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddHttpClient<IPickupScheduleApi, HttpPickupScheduleApi>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddHttpClient<IGleanerQueueService, HttpGleanerQueueService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

            builder.Services.AddSingleton<ICartService, CartService>();
            builder.Services.AddSingleton<IPickupScheduleService, SqlitePickupScheduleService>();
            builder.Services.AddSingleton<IDeviceLocationService, DeviceLocationService>();
            builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
            builder.Services.AddTransient<AuthTokenHandler>();

            builder.Services.AddHttpClient<IAuthClientService, HttpAuthClientService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            });

            builder.Services.AddHttpClient<IOrderService, HttpOrderService>((serviceProvider, client) =>
            {
                client.BaseAddress = GetApiBaseAddress(serviceProvider.GetRequiredService<IConfiguration>());
            }).AddHttpMessageHandler<AuthTokenHandler>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private static Uri GetApiBaseAddress(IConfiguration configuration)
        {
            // Android reaches the dev API through "adb reverse tcp:62378 tcp:62378", so localhost works on both.
            var baseUrl = OperatingSystem.IsWindows() || OperatingSystem.IsAndroid()
                ? "http://localhost:62378/"
                : configuration["ApiSettings:BaseUrl"] ?? "http://localhost:62378/";

            if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
            {
                throw new InvalidOperationException("ApiSettings:BaseUrl must be a valid absolute URI.");
            }

            return uri;
        }
    }
}
