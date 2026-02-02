using MicroTracker.ViewModels;
using System.Web;

namespace MicroTracker.Views;
public partial class MainPage : ContentPage
{
    private MainViewModel _vm;

    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        Static.ExceptionHandling.RunWrapped(async () =>
        {
            base.OnAppearing();
            await _vm.LoadRandomTaskCommand.ExecuteAsync(null);
        });
    }
}