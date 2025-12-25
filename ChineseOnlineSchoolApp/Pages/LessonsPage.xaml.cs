using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ChineseOnlineSchoolApp.Models;
using ChineseOnlineSchoolApp.WindowsHomePage;

namespace ChineseOnlineSchoolApp.Pages
{
    /// <summary>
    /// Логика взаимодействия для LessonsPage.xaml
    /// </summary>
    public partial class LessonsPage : Page, INotifyPropertyChanged
    {
        private readonly ObservableCollection<LessonRow> _lessons = new ObservableCollection<LessonRow>();
        private readonly ICollectionView _lessonsView;
        private LessonRow _selectedLesson;
        private string _lessonSearch = string.Empty;
        private string _lessonStatusFilter;
        private DateTime? _selectedDate;

        public ObservableCollection<string> LessonStatusOptions { get; }
        public ICollectionView LessonsView => _lessonsView;

        public LessonRow SelectedLesson
        {
            get => _selectedLesson;
            set
            {
                _selectedLesson = value;
                OnPropertyChanged();
            }
        }

        public string LessonSearch
        {
            get => _lessonSearch;
            set
            {
                _lessonSearch = value;
                OnPropertyChanged();
                _lessonsView.Refresh();
            }
        }

        public string LessonStatusFilter
        {
            get => _lessonStatusFilter;
            set
            {
                _lessonStatusFilter = value;
                OnPropertyChanged();
                _lessonsView.Refresh();
            }
        }

        public DateTime? SelectedDate
        {
            get => _selectedDate;
            set
            {
                _selectedDate = value;
                OnPropertyChanged();
                _lessonsView.Refresh();
            }
        }

        public string NextLessonTime
        {
            get
            {
                var next = _lessons
                    .Where(l => l.LessonDate >= DateTime.Now)
                    .OrderBy(l => l.LessonDate)
                    .FirstOrDefault();

                return next == null ? "нет в расписании" : next.LessonDate.ToString("dd MMM, HH:mm");
            }
        }

        public string NextLessonTitle
        {
            get
            {
                var next = _lessons
                    .Where(l => l.LessonDate >= DateTime.Now)
                    .OrderBy(l => l.LessonDate)
                    .FirstOrDefault();

                return next == null ? "Свободное окно" : $"{next.Topic} • {next.StudentName}";
            }
        }

        public int LessonsThisWeek => _lessons.Count(l => IsInCurrentWeek(l.LessonDate));
        public string HoursThisWeek => $"{LessonsThisWeek} ч";

        public LessonsPage()
        {
            InitializeComponent();
            DataContext = this;

            LessonStatusOptions = new ObservableCollection<string>(new[] { "Любой статус", "Запланировано", "Проведен" });
            _lessonStatusFilter = LessonStatusOptions.First();

            _lessonsView = CollectionViewSource.GetDefaultView(_lessons);
            _lessonsView.Filter = LessonFilter;

            LoadLessons();
        }

        private void LoadLessons()
        {
            try
            {
                using (var context = new ChineseSchoolEntities())
                {
                    var data = context.Schedule
                        .Include(s => s.Students)
                        .OrderByDescending(s => s.LessonDate)
                        .ToList();

                    _lessons.Clear();
                    foreach (var schedule in data)
                    {
                        _lessons.Add(new LessonRow
                        {
                            Id = schedule.Id,
                            LessonDate = schedule.LessonDate,
                            Topic = schedule.Topic ?? "—",
                            StudentName = schedule.Students?.FullName ?? "—",
                            Level = schedule.Students?.Level ?? "Не указан",
                            Status = schedule.LessonDate < DateTime.Now ? "Проведен" : "Запланировано",
                            Duration = TimeSpan.FromMinutes(60)
                        });
                    }
                }

                SelectedLesson = _lessons.FirstOrDefault();
                _lessonsView.Refresh();

                OnPropertyChanged(nameof(NextLessonTime));
                OnPropertyChanged(nameof(NextLessonTitle));
                OnPropertyChanged(nameof(LessonsThisWeek));
                OnPropertyChanged(nameof(HoursThisWeek));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке уроков: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool LessonFilter(object obj)
        {
            if (!(obj is LessonRow lesson))
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(LessonSearch) ||
                                lesson.StudentName.IndexOf(LessonSearch, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                lesson.Topic.IndexOf(LessonSearch, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesStatus = LessonStatusFilter == "Любой статус" || lesson.Status == LessonStatusFilter;

            var matchesDate = !SelectedDate.HasValue || lesson.LessonDate.Date == SelectedDate.Value.Date;

            return matchesSearch && matchesStatus && matchesDate;
        }

        private void AddLesson_Click(object sender, RoutedEventArgs e)
        {
            var scheduleWindow = new ScheduleWindow();
            if (scheduleWindow.ShowDialog() == true && scheduleWindow.HasChanges)
            {
                LoadLessons();
            }
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            LessonSearch = string.Empty;
            LessonStatusFilter = LessonStatusOptions.First();
            SelectedDate = null;
        }

        private void CompleteLesson_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedLesson == null)
            {
                MessageBox.Show("Выберите урок для завершения.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            using (var context = new ChineseSchoolEntities())
            {
                var schedule = context.Schedule.FirstOrDefault(s => s.Id == SelectedLesson.Id);
                if (schedule == null)
                {
                    MessageBox.Show("Не удалось найти запись расписания.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                schedule.LessonDate = DateTime.Now.AddMinutes(-5);
                context.SaveChanges();
            }

            LoadLessons();
        }

        private void RescheduleLesson_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedLesson == null)
            {
                MessageBox.Show("Выберите урок для переноса.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var scheduleWindow = new ScheduleWindow(SelectedLesson.Id);
            if (scheduleWindow.ShowDialog() == true && scheduleWindow.HasChanges)
            {
                LoadLessons();
            }
        }

        private bool IsInCurrentWeek(DateTime date)
        {
            var start = DateTime.Today.StartOfWeek(CultureInfo.CurrentCulture);
            var end = start.AddDays(7);
            return date.Date >= start && date.Date < end;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public class LessonRow
        {
            public int Id { get; set; }
            public DateTime LessonDate { get; set; }
            public string Topic { get; set; }
            public string StudentName { get; set; }
            public string Level { get; set; }
            public string Status { get; set; }
            public TimeSpan Duration { get; set; }
        }
    }

    internal static class DateTimeExtensions
    {
        public static DateTime StartOfWeek(this DateTime date, CultureInfo cultureInfo)
        {
            var diff = (7 + (date.DayOfWeek - cultureInfo.DateTimeFormat.FirstDayOfWeek)) % 7;
            return date.AddDays(-1 * diff).Date;
        }
    }
}
