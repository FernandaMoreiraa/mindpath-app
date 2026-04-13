using MindPath.Mobile.ViewModels;

namespace MindPath.Mobile.Views;

public partial class LoginView : ContentPage
{
    public LoginView(LoginViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
