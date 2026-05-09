using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using EventRegistration.AppData;

namespace EventRegistration.Pages
{
    // Модель мероприятия для админки
    public class AdminEventItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Date { get; set; }
        public string Location { get; set; }
        public string Type { get; set; }
        public int MaxParticipants { get; set; }
        public int RegisteredCount { get; set; }
    }

    public partial class AdminEventsPage : Page
    {
        private ObservableCollection<AdminEventItem> _allEvents;
        private ObservableCollection<AdminEventItem> _filteredEvents;

        public AdminEventsPage()
        {
            InitializeComponent();
            LoadEvents();
        }

        private void LoadEvents()
        {
            // Проверка прав доступа
            if (!CurrentUser.IsAuthorized || CurrentUser.User.Role.ToLower() != "admin")
            {
                MessageBox.Show("Ошибка: доступ запрещён! Только для администраторов.",
                    "Доступ запрещён", MessageBoxButton.OK, MessageBoxImage.Error);
                Nav.MainFrame?.Navigate(new MainPage());
                return;
            }

            // 🔹 ТЕСТОВЫЕ ДАННЫЕ (позже заменим на запрос к БД)
            _allEvents = new ObservableCollection<AdminEventItem>
            {
                new AdminEventItem
                {
                    Id = 1,
                    Title = "Конференция по C# и .NET",
                    Description = "Ежегодная конференция для разработчиков.",
                    Date = "15.03.2025",
                    Location = "Москва",
                    Type = "Конференция",
                    MaxParticipants = 100,
                    RegisteredCount = 45
                },
                new AdminEventItem
                {
                    Id = 2,
                    Title = "Тренинг по WPF",
                    Description = "Практический тренинг по WPF.",
                    Date = "20.03.2025",
                    Location = "Онлайн",
                    Type = "Тренинг",
                    MaxParticipants = 30,
                    RegisteredCount = 28
                },
                new AdminEventItem
                {
                    Id = 3,
                    Title = "Корпоративный вечер",
                    Description = "Праздничный вечер для сотрудников.",
                    Date = "01.04.2025",
                    Location = "Ресторан",
                    Type = "Корпоратив",
                    MaxParticipants = 150,
                    RegisteredCount = 89
                }
            };

            _filteredEvents = new ObservableCollection<AdminEventItem>(_allEvents);
            EventsGrid.ItemsSource = _filteredEvents;
            CheckNoEvents();
        }

        // Поиск
        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterEvents();
        }

        // Фильтр по типу
        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            FilterEvents();
        }

        // Фильтрация
        private void FilterEvents()
        {
            if (_allEvents == null) return;

            string searchText = TxtSearch?.Text?.ToLower() ?? "";
            string selectedType = (ComboType?.SelectedItem as ComboBoxItem)?.Content?.ToString();

            var filtered = _allEvents.Where(ev =>
            {
                bool matchesSearch = string.IsNullOrEmpty(searchText) ||
                                     ev.Title.ToLower().Contains(searchText) ||
                                     ev.Description.ToLower().Contains(searchText);

                bool matchesType = selectedType == null ||
                                   selectedType == "Все типы" ||
                                   ev.Type == selectedType;

                return matchesSearch && matchesType;
            });

            _filteredEvents = new ObservableCollection<AdminEventItem>(filtered);
            EventsGrid.ItemsSource = _filteredEvents;
            CheckNoEvents();
        }

        // Сброс фильтров
        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Text = "";
            ComboType.SelectedIndex = 0;
            FilterEvents();
        }

        // Проверка: есть ли мероприятия
        private void CheckNoEvents()
        {
            LblNoEvents.Visibility = (_filteredEvents.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        // Кнопка "Добавить мероприятие"
        private void BtnAddEvent_Click(object sender, RoutedEventArgs e)
        {
            // Открываем окно добавления/редактирования
            var dialog = new AddEditEventDialog(null);
            if (dialog.ShowDialog() == true)
            {
                // Добавляем новое мероприятие в список
                _allEvents.Add(dialog.Event);
                FilterEvents();
                MessageBox.Show("✅ Мероприятие успешно добавлено!",
                    "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Кнопка "Редактировать"
        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            int eventId = (int)button.Tag;

            var eventItem = _allEvents.FirstOrDefault(ev => ev.Id == eventId);
            if (eventItem == null) return;

            // Открываем окно редактирования
            var dialog = new AddEditEventDialog(eventItem);
            if (dialog.ShowDialog() == true)
            {
                // Обновляем данные
                eventItem.Title = dialog.Event.Title;
                eventItem.Description = dialog.Event.Description;
                eventItem.Date = dialog.Event.Date;
                eventItem.Location = dialog.Event.Location;
                eventItem.Type = dialog.Event.Type;
                eventItem.MaxParticipants = dialog.Event.MaxParticipants;

                FilterEvents();
                MessageBox.Show("✅ Мероприятие успешно обновлено!",
                    "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Кнопка "Удалить"
        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            int eventId = (int)button.Tag;

            var eventItem = _allEvents.FirstOrDefault(ev => ev.Id == eventId);
            if (eventItem == null) return;

            // Подтверждение удаления
            var result = MessageBox.Show(
                $"Вы действительно хотите удалить мероприятие:\n\n«{eventItem.Title}»",
                "Удаление мероприятия",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _allEvents.Remove(eventItem);
                FilterEvents();
                MessageBox.Show("🗑️ Мероприятие успешно удалено!",
                    "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Кнопка "Назад"
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Nav.MainFrame?.Navigate(new MainPage());
        }
    }
}