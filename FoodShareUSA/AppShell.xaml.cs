namespace FoodShareUSA
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute("RestaurantDetail", typeof(RestaurantDetailPage));
            Routing.RegisterRoute("Register", typeof(RegisterPage));
            Routing.RegisterRoute("Checkout", typeof(CheckoutPage));
        }
    }
}
