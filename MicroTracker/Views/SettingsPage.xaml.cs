using MicroTracker.ViewModels;

namespace MicroTracker.Views;
public partial class SettingsPage : ContentPage
{
    private SettingsViewModel _vm;
    public SettingsPage(SettingsViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        // No load command needed, as per VM
    }
}
