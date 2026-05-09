using System.Windows;
using System.Windows.Controls;
using EventRegistration.AppData;

namespace EventRegistration.Pages
{
    public partial class MainPage : Page
    {
        public MainPage()
        {
            InitializeComponent();
            LoadUserInfo();
        }

        private void LoadUserInfo()
        {
            if (CurrentUser.IsAuthorized)
            {
                // Приветствие
                TxtWelcome.Text = $"Добрый день, {CurrentUser.User.FullName}!";
                TxtRole.Text = $"Роль: {GetRoleName(CurrentUser.User.Role)}";

                // Показываем панели в зависимости от роли
                string role = CurrentUser.User.Role.ToLower();

                if (role == "admin")
                {
                    AdminPanel.Visibility = Visibility.Visible;
                    ManagerPanel.Visibility = Visibility.Visible;
                }
                else if (role == "manager")
                {
                    ManagerPanel.Visibility = Visibility.Visible;
                }
                // Для обычных сотрудников показываем только основное меню
            }
        }

        private string GetRoleName(string role)
        {
            switch (role.ToLower())
            {
                case "admin": return "Администратор";
                case "manager": return "Руководитель";
                case "employee": return "Сотрудник";
                default: return role;
            }
        }

        // Кнопки навигации
        private void BtnEvents_Click(object sender, RoutedEventArgs e)
        {
            Nav.MainFrame?.Navigate(new EventsPage());
        }

        private void BtnRequests_Click(object sender, RoutedEventArgs e)
        {
            Nav.MainFrame?.Navigate(new MyRequestsPage());
        }

        private void BtnAddEvent_Click(object sender, RoutedEventArgs e)
        {
            Nav.MainFrame?.Navigate(new AdminEventsPage());
        }

        private void BtnAllRequests_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Все заявки сотрудников\n(В разработке)", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnUsers_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Управление пользователями\n(В разработке)", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnApproveRequests_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Одобрение заявок\n(В разработке)", "Информация",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы действительно хотите выйти из системы?",
                "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                CurrentUser.Logout();
                Nav.MainFrame?.Navigate(new AuthorizationPage());
            }
        }
    }
}