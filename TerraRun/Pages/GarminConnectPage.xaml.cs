using TerraRun.Services;

namespace TerraRun.Pages;

public partial class GarminConnectPage : ContentPage
{
    private readonly GarminService _garminService = new();

    public GarminConnectPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadStatus();
    }

    private async Task LoadStatus()
    {
        var userId = TerraRun.UserSession.LoggedInUserId;
        if (userId == null)
        {
            ShowStatus("Сначала войдите в аккаунт.", isError: true);
            SwitchToState(isLinked: false, garminUserId: null);
            return;
        }

        SetLoading(true);
        try
        {
            var status = await _garminService.GetStatus(userId.Value);
            SwitchToState(status?.IsLinked == true, status?.GarminUserId);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnManualLinkClicked(object sender, EventArgs e)
    {
        var userId = TerraRun.UserSession.LoggedInUserId;
        if (userId == null)
        {
            ShowStatus("Сначала войдите в аккаунт.", isError: true);
            return;
        }

        var garminUserId = GarminIdEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(garminUserId))
        {
            ShowStatus("Введите Garmin User ID.", isError: true);
            return;
        }

        SetLoading(true);
        try
        {
            var result = await _garminService.LinkAccount(userId.Value, garminUserId);
            ShowStatus(result.Message, !result.IsSuccess);

            if (result.IsSuccess)
            {
                GarminIdEntry.Text = string.Empty;
                SwitchToState(isLinked: true, garminUserId);
            }
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnOAuthConnectClicked(object sender, EventArgs e)
    {
        var userId = TerraRun.UserSession.LoggedInUserId;
        if (userId == null)
        {
            ShowStatus("Сначала войдите в аккаунт.", isError: true);
            return;
        }

        try
        {
            await Browser.Default.OpenAsync(_garminService.GetConnectUri(userId.Value), BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GARMIN ERROR] Open OAuth: {ex.Message}");
            ShowStatus("Не удалось открыть Garmin Connect.", isError: true);
        }
    }

    private async void OnUnlinkClicked(object sender, EventArgs e)
    {
        var userId = TerraRun.UserSession.LoggedInUserId;
        if (userId == null)
        {
            ShowStatus("Сначала войдите в аккаунт.", isError: true);
            return;
        }

        var confirm = await DisplayAlert("Garmin", "Отвязать аккаунт Garmin?", "Да", "Нет");
        if (!confirm)
            return;

        SetLoading(true);
        try
        {
            var result = await _garminService.UnlinkAccount(userId.Value);
            ShowStatus(result.Message, !result.IsSuccess);

            if (result.IsSuccess)
                SwitchToState(isLinked: false, garminUserId: null);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private async void OnUploadGpxClicked(object sender, EventArgs e)
    {
        var userId = TerraRun.UserSession.LoggedInUserId;
        if (userId == null)
        {
            ShowStatus("Сначала войдите в аккаунт.", isError: true);
            return;
        }

        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Выберите GPX-файл тренировки"
            });

            if (file == null)
                return;

            if (!string.Equals(Path.GetExtension(file.FileName), ".gpx", StringComparison.OrdinalIgnoreCase))
            {
                ShowStatus("Выберите файл с расширением .gpx.", isError: true);
                return;
            }

            SetLoading(true);
            var result = await _garminService.UploadGpxFile(userId.Value, file);
            ShowStatus(result.Message, !result.IsSuccess);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GARMIN ERROR] GPX upload: {ex.Message}");
            ShowStatus("Не удалось выбрать или загрузить GPX-файл.", isError: true);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void SwitchToState(bool isLinked, string? garminUserId)
    {
        LinkedStateLayout.IsVisible = isLinked;
        UnlinkedStateLayout.IsVisible = !isLinked;
        LinkedGarminIdLabel.Text = string.IsNullOrWhiteSpace(garminUserId) ? string.Empty : garminUserId;
    }

    private void ShowStatus(string message, bool isError)
    {
        StatusBanner.IsVisible = true;
        StatusLabel.Text = message;
        StatusBanner.BackgroundColor = isError ? Color.FromArgb("#7F1D1D") : Color.FromArgb("#064E3B");
        StatusBanner.Stroke = isError ? Color.FromArgb("#EF4444") : Color.FromArgb("#10B981");
        StatusLabel.TextColor = isError ? Color.FromArgb("#FCA5A5") : Color.FromArgb("#A7F3D0");
    }

    private void SetLoading(bool isLoading)
    {
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
        UnlinkedStateLayout.IsEnabled = !isLoading;
        LinkedStateLayout.IsEnabled = !isLoading;
        SubmitButton.IsEnabled = !isLoading;
        OAuthButton.IsEnabled = !isLoading;
        UploadGpxButton.IsEnabled = !isLoading;
    }
}
