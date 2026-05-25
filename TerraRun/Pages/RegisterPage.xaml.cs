using TerraRun.Services;

namespace TerraRun.Pages;

public partial class RegisterPage
{
    private readonly AuthService _authService;

    public RegisterPage()
    {
        InitializeComponent();
        _authService = new AuthService();
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        try 
        {
            var username = UsernameEntry.Text?.Trim() ?? string.Empty;
            var email = EmailEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                await DisplayAlert("Ошибка", "Заполните логин, email и пароль.", "ОК");
                return;
            }

            if (password.Length < 8)
            {
                await DisplayAlert("Ошибка", "Пароль должен содержать минимум 8 символов.", "ОК");
                return;
            }

            var success = await _authService.Register(username, email, password);
            if (success != null)
            {
                await DisplayAlert("Готово", "Аккаунт создан.", "ОК");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Ошибка", _authService.LastError ?? "Сервер вернул ошибку.", "ОК");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Критическая ошибка", ex.Message, "ОК");
        }
    }
}
