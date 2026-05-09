using EventRegistration.AppData;
using System;
using System.Windows;
using System.Windows.Controls;
//using EventRegistration.AppData;

namespace EventRegistration.Pages
{
    public partial class AuthorizationPage : Page
    {
        public AuthorizationPage()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = TxtPassword.Password;

            // 🔹 Простая валидация
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                ShowError("Введите логин и пароль");
                return;
            }

            // 🔹 Проверка учетных данных
            // Для теста используем AuthenticateMock, позже замените на Authenticate
            User user = Connect.Authenticate(login, password);
            // User user = Connect.Authenticate(login, password); // ← Раскомментируйте при подключении БД

            if (user != null)
            {
                // ✅ Успешный вход
                CurrentUser.User = user;

                // Запись в лог (опционально)
                // LogAction(user.Id, "Вход в систему");

                // Переход на главную страницу
                Nav.MainFrame?.Navigate(new MainPage());
            }
            else
            {
                // ❌ Ошибка авторизации
                ShowError("Неверный логин или пароль");

                // Очистить пароль для повторной попытки
                TxtPassword.Password = string.Empty;
                TxtPassword.Focus();
            }
        }

        // Показать сообщение об ошибке
        private void ShowError(string message)
        {
            LblError.Text = message;
            LblError.Visibility = Visibility.Visible;

            // Скрыть сообщение через 3 секунды
            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3)
            };
            timer.Tick += (s, args) =>
            {
                LblError.Visibility = Visibility.Collapsed;
                timer.Stop();
            };
            timer.Start();
        }

        // Обработка нажатия Enter в полях ввода
        private void TxtLogin_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                TxtPassword.Focus();
        }

        private void TxtPassword_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
                BtnLogin_Click(this, null);
        }
    }
}