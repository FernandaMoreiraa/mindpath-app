using MindPath.Mobile.ViewModels;

namespace MindPath.Mobile.Views;

public partial class RegisterView : ContentPage
{
    public RegisterView(RegisterViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
