using MicroTracker.ViewModels;

namespace MicroTracker.Views;
public partial class TasksPage : ContentPage
{
    private TasksViewModel _vm;
    public TasksPage(TasksViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadTasksCommand.ExecuteAsync(null);
    }
}
