// MindPath.Mobile — RegisterViewModel.cs
// Registro de nova conta: coleta firstName, lastName, age, email e password,
// cria a conta no Firebase Auth e salva o perfil no Firestore.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPath.Mobile.Repositories;
using MindPath.Mobile.Services;

namespace MindPath.Mobile.ViewModels;

public partial class RegisterViewModel : ObservableObject
{
    private readonly IFirebaseAuthService _auth;
    private readonly IAlertService        _alert;

    public RegisterViewModel(IFirebaseAuthService auth, IAlertService alert)
    {
        _auth  = auth;
        _alert = alert;
    }

    // ─── Campos do formulário

    [ObservableProperty] private string _firstName       = string.Empty;
    [ObservableProperty] private string _lastName        = string.Empty;
    [ObservableProperty] private string _age             = string.Empty;
    [ObservableProperty] private string _email           = string.Empty;
    [ObservableProperty] private string _password        = string.Empty;
    [ObservableProperty] private string _confirmPassword = string.Empty;

    // ─── Estado da UI

    [ObservableProperty] private bool   _isLoading    = false;
    [ObservableProperty] private bool   _hasError     = false;
    [ObservableProperty] private string _errorMessage = string.Empty;

    // ─── Comandos

    [RelayCommand]
    private async Task CreateAccountAsync()
    {
        if (!ValidateForm())
            return;

        IsLoading = true;
        HasError  = false;

        try
        {
            string displayName = $"{FirstName.Trim()} {LastName.Trim()}";
            var result = await _auth.CreateAccountAsync(Email.Trim(), Password, displayName);

            if (!result.IsSuccess)
            {
                HasError     = true;
                ErrorMessage = result.Error ?? "Erro ao criar conta.";
                return;
            }

            // Conta criada com sucesso — o Firebase Auth envia e-mail de verificação.
            // Navegar para o teste de personalidade.
            await Shell.Current.GoToAsync("//personality-test");
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = "Erro inesperado. Tente novamente.";
            System.Diagnostics.Debug.WriteLine($"[Register] {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task GoBackAsync()
        => await Shell.Current.GoToAsync("//login");

    // ─── Validação local

    private bool ValidateForm()
    {
        if (string.IsNullOrWhiteSpace(FirstName))
            return ShowError("Informe seu primeiro nome.");

        if (string.IsNullOrWhiteSpace(LastName))
            return ShowError("Informe seu sobrenome.");

        if (!int.TryParse(Age, out int age) || age < 10 || age > 120)
            return ShowError("Informe uma idade válida (10–120).");

        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
            return ShowError("Informe um e-mail válido.");

        if (Password.Length < 8)
            return ShowError("A senha deve ter pelo menos 8 caracteres.");

        if (Password != ConfirmPassword)
            return ShowError("As senhas não coincidem.");

        HasError = false;
        return true;
    }

    private bool ShowError(string message)
    {
        HasError     = true;
        ErrorMessage = message;
        return false;
    }
}
