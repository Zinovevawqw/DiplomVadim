using EventRegistration.AppData;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EventRegistration.Pages
{
    // Модель заявки для отображения
    public class RequestItem
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public int UserId { get; set; }
        public string EventTitle { get; set; }
        public string EventDate { get; set; }
        public string EventLocation { get; set; }
        public string RequestDate { get; set; }
        public string StatusName { get; set; } // "На рассмотрении", "Одобрена", "Отклонена"
        public string ManagerComment { get; set; }

        // Цвет статуса
        public Brush StatusColor
        {
            get
            {
                switch (StatusName)
                {
                    case "На рассмотрении": return new SolidColorBrush(Color.FromRgb(243, 156, 18));
                    case "Одобрена": return new SolidColorBrush(Color.FromRgb(39, 174, 96));
                    case "Отклонена": return new SolidColorBrush(Color.FromRgb(231, 76, 60));
                    default: return new SolidColorBrush(Color.FromRgb(149, 165, 166));
                }
            }
        }

        // Видимость кнопки отмены
        public Visibility CancelVisibility => StatusName == "На рассмотрении" ? Visibility.Visible : Visibility.Collapsed;

        // Видимость сообщения "Заявка обработана"
        public Visibility ProcessedVisibility => StatusName != "На рассмотрении" ? Visibility.Visible : Visibility.Collapsed;

        // Видимость комментария
        public Visibility CommentVisibility => !string.IsNullOrEmpty(ManagerComment) ? Visibility.Visible : Visibility.Collapsed;
    }

    public partial class MyRequestsPage : Page
    {
        private ObservableCollection<RequestItem> _requests;

        public MyRequestsPage()
        {
            InitializeComponent();
            LoadRequests();
        }

        private void LoadRequests()
        {
            if (!CurrentUser.IsAuthorized)
            {
                MessageBox.Show("Ошибка: пользователь не авторизован!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Nav.MainFrame?.Navigate(new AuthorizationPage());
                return;
            }

            _requests = new ObservableCollection<RequestItem>();
            int currentUserId = CurrentUser.User.Id;

            try
            {
                using (var conn = Connect.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT r.Id, r.EventId, r.RequestDate, rs.Name as StatusName, r.ManagerComment,
                                    e.Title as EventTitle, e.StartDate as EventDate, l.Name as EventLocation
                             FROM Requests r
                             JOIN Events e ON r.EventId = e.Id
                             JOIN Locations l ON e.LocationId = l.Id
                             JOIN RequestStatuses rs ON r.StatusId = rs.Id
                             WHERE r.UserId = @UserId
                             ORDER BY r.RequestDate DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", currentUserId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                _requests.Add(new RequestItem
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    EventId = reader.GetInt32(reader.GetOrdinal("EventId")),
                                    UserId = currentUserId,
                                    EventTitle = reader.GetString(reader.GetOrdinal("EventTitle")),
                                    EventDate = reader.GetDateTime(reader.GetOrdinal("EventDate")).ToString("dd.MM.yyyy HH:mm"),
                                    EventLocation = reader.GetString(reader.GetOrdinal("EventLocation")),
                                    RequestDate = reader.GetDateTime(reader.GetOrdinal("RequestDate")).ToString("dd.MM.yyyy HH:mm"),
                                    StatusName = reader.GetString(reader.GetOrdinal("StatusName")),
                                    ManagerComment = reader.IsDBNull(reader.GetOrdinal("ManagerComment"))
                                        ? ""
                                        : reader.GetString(reader.GetOrdinal("ManagerComment"))
                                });
                            }
                        }
                    }
                }

                Console.WriteLine($"✓ Загружено {_requests.Count} заявок из БД");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заявок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            RequestsList.ItemsSource = _requests;
            UpdateStatistics();
            CheckNoRequests();
        }

        // Обновление статистики
        private void UpdateStatistics()
        {
            LblTotal.Text = _requests.Count.ToString();
            LblPending.Text = _requests.Count(r => r.StatusName == "На рассмотрении").ToString();
            LblApproved.Text = _requests.Count(r => r.StatusName == "Одобрена").ToString();
            LblRejected.Text = _requests.Count(r => r.StatusName == "Отклонена").ToString();
        }

        // Проверка: есть ли заявки
        private void CheckNoRequests()
        {
            LblNoRequests.Visibility = (_requests.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        // Кнопка "Отменить заявку"
        // Кнопка "Отменить заявку"
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            int requestId = (int)button.Tag;

            var request = _requests.FirstOrDefault(r => r.Id == requestId);
            if (request == null) return;

            var result = MessageBox.Show(
                $"Вы действительно хотите отменить заявку на мероприятие:\n\n«{request.EventTitle}»",
                "Отмена заявки",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                // 🔹 УДАЛЯЕМ ИЗ БАЗЫ ДАННЫХ
                try
                {
                    using (var conn = Connect.GetConnection())
                    {
                        conn.Open();
                        string query = "DELETE FROM Requests WHERE Id = @RequestId";

                        using (var cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@RequestId", requestId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    // Удаляем из списка
                    _requests.Remove(request);

                    MessageBox.Show("✅ Заявка успешно отменена!",
                        "Отмена заявки", MessageBoxButton.OK, MessageBoxImage.Information);

                    UpdateStatistics();
                    CheckNoRequests();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка отмены заявки: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Кнопка "Назад"
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Nav.MainFrame?.Navigate(new MainPage());
        }
    }
}