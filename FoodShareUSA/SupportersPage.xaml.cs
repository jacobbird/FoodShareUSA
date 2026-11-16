using System.Windows.Input;

namespace FoodShareUSA;

public sealed record Supporter(string Name, string Image, string Url);

public partial class SupportersPage : ContentPage
{
    public SupportersPage()
    {
        InitializeComponent();
        OpenCommand = new Command<string>(async url =>
        {
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                await Launcher.Default.OpenAsync(uri);
            }
        });
        BindingContext = this;
    }

    public ICommand OpenCommand { get; }

    // The supporters are spread across the page, one group before each article.
    public IReadOnlyList<Supporter> GroupA => Supporters.Take(7).ToList();

    public IReadOnlyList<Supporter> GroupB => Supporters.Skip(7).Take(7).ToList();

    public IReadOnlyList<Supporter> GroupC => Supporters.Skip(14).ToList();

    public IReadOnlyList<Supporter> Supporters { get; } =
    [
        new("Feeding America", "supporter_feeding_america.png", "https://www.feedingamerica.org"),
        new("World Central Kitchen", "supporter_world_central_kitchen.png", "https://wck.org"),
        new("Food Rescue US", "supporter_food_rescue_us.png", "https://foodrescue.us"),
        new("Meals on Wheels America", "supporter_meals_on_wheels.png", "https://www.mealsonwheelsamerica.org"),
        new("No Kid Hungry", "supporter_no_kid_hungry.png", "https://www.nokidhungry.org"),
        new("Food Recovery Network", "supporter_food_recovery_network.png", "https://www.foodrecoverynetwork.org"),
        new("Feed the Children", "supporter_feed_the_children.png", "https://www.feedthechildren.org"),
        new("City Harvest", "supporter_city_harvest.png", "https://www.cityharvest.org"),
        new("Food Bank For New York City", "supporter_food_bank_nyc.png", "https://www.foodbanknyc.org"),
        new("Greater Chicago Food Depository", "supporter_chicago_food_depository.png", "https://www.chicagosfoodbank.org"),
        new("Second Harvest Heartland", "supporter_second_harvest_heartland.png", "https://www.2harvest.org"),
        new("Northwest Harvest", "supporter_northwest_harvest.png", "https://www.northwestharvest.org"),
        new("Food Lifeline", "supporter_food_lifeline.png", "https://foodlifeline.org"),
        new("Los Angeles Regional Food Bank", "supporter_la_regional_food_bank.png", "https://www.lafoodbank.org"),
        new("Houston Food Bank", "supporter_houston_food_bank.png", "https://www.houstonfoodbank.org"),
        new("SF-Marin Food Bank", "supporter_sf_marin_food_bank.png", "https://www.sfmfoodbank.org"),
        new("Food Bank of the Rockies", "supporter_food_bank_rockies.png", "https://www.foodbankrockies.org"),
        new("Philabundance", "supporter_philabundance.png", "https://www.philabundance.org"),
        new("Share Our Strength", "supporter_share_our_strength.png", "https://www.shareourstrength.org"),
        new("Society of St. Andrew", "supporter_society_st_andrew.png", "https://endhunger.org")
    ];
}
