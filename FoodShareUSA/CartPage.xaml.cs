using FoodShareUSA.ViewModels;

namespace FoodShareUSA;

public partial class CartPage : ContentPage
{
    public CartPage()
    {
        InitializeComponent();
        BindingContext = new CartViewModel();
    }
}
