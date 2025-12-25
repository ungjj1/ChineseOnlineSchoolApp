using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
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
    /// Логика взаимодействия для CoursesPage.xaml
    /// </summary>
    public partial class CoursesPage : Page, INotifyPropertyChanged
    {
        private readonly ObservableCollection<CourseViewModel> _courses = new ObservableCollection<CourseViewModel>();
        private readonly ICollectionView _coursesView;
        private string _searchText = string.Empty;
        private string _levelFilter;
        private string _statusFilter;
        private CourseViewModel _selectedCourse;
        private decimal _revenue30Days;

        public ObservableCollection<string> LevelOptions { get; }
        public ObservableCollection<string> StatusOptions { get; }

        public ICollectionView CoursesView => _coursesView;

        public CourseViewModel SelectedCourse
        {
            get => _selectedCourse;
            set
            {
                _selectedCourse = value;
                OnPropertyChanged();
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                _coursesView.Refresh();
            }
        }

        public string LevelFilter
        {
            get => _levelFilter;
            set
            {
                _levelFilter = value;
                OnPropertyChanged();
                _coursesView.Refresh();
            }
        }

        public string StatusFilter
        {
            get => _statusFilter;
            set
            {
                _statusFilter = value;
                OnPropertyChanged();
                _coursesView.Refresh();
            }
        }

        public int TotalCourses => _courses.Count;
        public int ActiveCourses => _courses.Count(c => c.Status == "Активен");
        public int StudentsInCourses => _courses.Sum(c => c.StudentsCount);
        public string AvgStudentsPerCourse => TotalCourses == 0 ? "0" : (_courses.Average(c => c.StudentsCount)).ToString("0.0");
        public decimal Revenue30Days => _revenue30Days;
        public int NewCoursesCount => _courses.Count(c => c.StudentsCount == 0);

        public CoursesPage()
        {
            InitializeComponent();
            DataContext = this;

            LevelOptions = new ObservableCollection<string>(new[] { "Все уровни", "Beginner", "Intermediate", "Advanced", "Не указан" });
            StatusOptions = new ObservableCollection<string>(new[] { "Любой статус", "Активен", "Набор" });

            _levelFilter = LevelOptions.First();
            _statusFilter = StatusOptions.First();

            _coursesView = CollectionViewSource.GetDefaultView(_courses);
            _coursesView.Filter = CourseFilter;

            LoadCourses();
        }

        private void LoadCourses()
        {
            try
            {
                using (var context = new ChineseSchoolEntities())
                {
                    var data = context.Courses
                        .Include(c => c.StudentCourses)
                        .Include(c => c.Lessons)
                        .ToList();

                    var threshold = DateTime.Today.AddDays(-30);
                    _revenue30Days = context.Payments
                        .Where(p => p.PaymentDate.HasValue && p.PaymentDate >= threshold)
                        .Select(p => (decimal?)p.Amount)
                        .Sum() ?? 0;

                    _courses.Clear();
                    foreach (var course in data)
                    {
                        _courses.Add(BuildCourseViewModel(course));
                    }
                }

                SelectedCourse = _courses.FirstOrDefault();
                _coursesView.Refresh();

                OnPropertyChanged(nameof(TotalCourses));
                OnPropertyChanged(nameof(ActiveCourses));
                OnPropertyChanged(nameof(StudentsInCourses));
                OnPropertyChanged(nameof(AvgStudentsPerCourse));
                OnPropertyChanged(nameof(Revenue30Days));
                OnPropertyChanged(nameof(NewCoursesCount));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке курсов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private CourseViewModel BuildCourseViewModel(Courses course)
        {
            var studentLevels = course.StudentCourses?
                .Where(sc => sc.Students != null)
                .Select(sc => sc.Students.Level)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList() ?? new List<string>();

            var level = studentLevels
                .GroupBy(l => l)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefault() ?? "Не указан";

            var lessons = course.Lessons?.ToList() ?? Enumerable.Empty<Lessons>();
            var description = lessons.Any()
                ? $"Последняя тема: {lessons.OrderByDescending(l => l.Id).First().Title}"
                : "Темы занятий будут добавлены.";

            var durationWeeks = Math.Max(lessons.Count(), 4);

            return new CourseViewModel
            {
                Id = course.Id,
                Title = course.Name,
                Description = description,
                Price = course.Price ?? 0,
                StudentsCount = course.StudentCourses?.Count ?? 0,
                LessonsCount = lessons.Count(),
                Level = level,
                Status = (course.StudentCourses?.Any() ?? false) ? "Активен" : "Набор",
                StartDate = DateTime.Today,
                DurationWeeks = durationWeeks
            };
        }

        private bool CourseFilter(object obj)
        {
            if (!(obj is CourseViewModel course))
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(SearchText) ||
                                course.Title.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                course.Description.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesLevel = LevelFilter == "Все уровни" || course.Level == LevelFilter;
            var matchesStatus = StatusFilter == "Любой статус" || course.Status == StatusFilter;

            return matchesSearch && matchesLevel && matchesStatus;
        }

        private void CreateCourse_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddCourseWindow();
            if (window.ShowDialog() == true)
            {
                LoadCourses();
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadCourses();
        }

        private void EditCourse_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedCourse == null)
            {
                MessageBox.Show("Выберите курс для редактирования.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBox.Show($"Редактирование курса \"{SelectedCourse.Title}\" пока недоступно.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DuplicateCourse_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedCourse == null)
            {
                MessageBox.Show("Выберите курс для дублирования.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            using (var context = new ChineseSchoolEntities())
            {
                var source = context.Courses.FirstOrDefault(c => c.Id == SelectedCourse.Id);
                if (source == null)
                {
                    MessageBox.Show("Не удалось найти выбранный курс.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var duplicate = new Courses
                {
                    Name = $"{source.Name} (копия)",
                    Price = source.Price
                };
                context.Courses.Add(duplicate);
                context.SaveChanges();
            }

            LoadCourses();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            var handler = PropertyChanged;
            handler?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public class CourseViewModel : INotifyPropertyChanged
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Description { get; set; }
            public decimal Price { get; set; }
            public int LessonsCount { get; set; }
            public int StudentsCount { get; set; }
            public string Level { get; set; }
            public string Status { get; set; }
            public DateTime StartDate { get; set; }
            public int DurationWeeks { get; set; }

            public event PropertyChangedEventHandler PropertyChanged;

            protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
            {
                var handler = PropertyChanged;
                handler?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
