using MindPath.Mobile.ViewModels;

namespace MindPath.Mobile.Views;

public partial class PersonalityTestView : ContentPage
{
    public PersonalityTestView(PersonalityTestViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is PersonalityTestViewModel vm)
            await vm.InitializeCommand.ExecuteAsync(null);
    }
}
