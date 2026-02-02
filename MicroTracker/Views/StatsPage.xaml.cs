using MicroTracker.ViewModels;

namespace MicroTracker.Views;
public partial class StatsPage : ContentPage
{
    private StatsViewModel _vm;
    public StatsPage(StatsViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadStatsCommand.ExecuteAsync(null);
    }
}
