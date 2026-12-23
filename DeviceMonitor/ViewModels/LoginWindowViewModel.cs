using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DeviceMonitor1.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DeviceMonitor1.ViewModels
{
    public partial class LoginWindowViewModel:ObservableObject
    {
        private readonly AuthService _auth;

        public LoginWindowViewModel(AuthService auth)
        {
            _auth = auth;
        }

        public event Action? LoginSucceeded;

        [ObservableProperty] private int selectedIndex = 0;
        [ObservableProperty] private string userName = string.Empty;
        [ObservableProperty] private string password = string.Empty;
        [ObservableProperty] private bool rememberPassword;
        [ObservableProperty] private string regUserName = string.Empty;
        [ObservableProperty] private string regEmail = string.Empty;
        [ObservableProperty] private string regPassword = string.Empty;
        [ObservableProperty] private string regConfirmPassword = string.Empty;
        [ObservableProperty] private string errorMessage = string.Empty;
        [ObservableProperty] private bool isBusy;

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));
        partial void OnUserNameChanged(string value) => ErrorMessage = string.Empty;
        partial void OnPasswordChanged(string value) => ErrorMessage = string.Empty;
        partial void OnRegUserNameChanged(string value) => ErrorMessage = string.Empty;
        partial void OnRegPasswordChanged(string value) => ErrorMessage = string.Empty;
        partial void OnRegConfirmPasswordChanged(string value) => ErrorMessage = string.Empty;

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (IsBusy) return;
            ErrorMessage = (string?)null ?? string.Empty;

            if (string.IsNullOrWhiteSpace(UserName)) { ErrorMessage = "请输入账号"; return; }
            if (string.IsNullOrEmpty(Password)) { ErrorMessage = "请输入密码"; return; }

            IsBusy = true;
            try
            {
                var user = await _auth.LoginAsync(UserName.Trim(), Password);
                if (user is null) { ErrorMessage = "账号或密码错误"; return; }

                Password = string.Empty;
                ErrorMessage = string.Empty;
                LoginSucceeded?.Invoke();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"登录失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void ShowRegister()
        {
            ErrorMessage = string.Empty;
            SelectedIndex = 1;
        }

        [RelayCommand]
        private void ShowLogin()
        {
            ErrorMessage = string.Empty;
            SelectedIndex = 0;
        }

        [RelayCommand]
        private async Task RegisterAsync()
        {
            if (IsBusy) return;
            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(RegUserName)) { ErrorMessage = "请输入账号"; return; }
            if (RegUserName.Trim().Length > 20) { ErrorMessage = "账号长度不能超过 20 位"; return; }
            if (RegPassword.Length < 6) { ErrorMessage = "密码长度不能少于 6 位"; return; }
            if (RegPassword != RegConfirmPassword) { ErrorMessage = "两次输入的密码不一致"; return; }

            IsBusy = true;
            try
            {
                var (success, message) = await _auth.RegisterAsync(RegUserName.Trim(), RegEmail, RegPassword);
                if (!success) { ErrorMessage = message; return; }

                string regName = RegUserName.Trim();
                RegUserName = string.Empty;
                RegEmail = string.Empty;
                RegPassword = string.Empty;
                RegConfirmPassword = string.Empty;

                UserName = regName;
                Password = string.Empty;
                ErrorMessage = string.Empty;
                SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ErrorMessage = $"注册失败：{ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
