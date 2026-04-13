// MindPath.Mobile — LoginViewModel.cs

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPath.Mobile.Repositories;
using MindPath.Mobile.Services;

namespace MindPath.Mobile.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IFirebaseAuthService _auth;
    private readonly IAlertService        _alert;

    public LoginViewModel(IFirebaseAuthService auth, IAlertService alert)
    {
        _auth  = auth;
        _alert = alert;
    }

    [ObservableProperty] private string _email       = string.Empty;
    [ObservableProperty] private string _password    = string.Empty;
    [ObservableProperty] private bool   _isLoading   = false;
    [ObservableProperty] private bool   _hasError    = false;
    [ObservableProperty] private string _errorMessage = string.Empty;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            HasError     = true;
            ErrorMessage = "Preencha e-mail e senha.";
            return;
        }

        IsLoading = true;
        HasError  = false;

        try
        {
            var result = await _auth.SignInWithEmailAsync(Email, Password);

            if (!result.IsSuccess)
            {
                HasError     = true;
                ErrorMessage = result.Error ?? "Erro ao entrar.";
                return;
            }

            await Shell.Current.GoToAsync("//personality-test");
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = "Erro inesperado. Tente novamente.";
            System.Diagnostics.Debug.WriteLine($"[Login] {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task GoToRegisterAsync()
        => await Shell.Current.GoToAsync("//register");
}
