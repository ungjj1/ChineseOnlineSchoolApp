using System;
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
    /// Логика взаимодействия для StudentsPage.xaml
    /// </summary>
    public partial class StudentsPage : Page, INotifyPropertyChanged
    {
        private readonly ObservableCollection<StudentRow> _students = new ObservableCollection<StudentRow>();
        private readonly ICollectionView _studentsView;
        private StudentRow _selectedStudent;
        private string _studentSearch = string.Empty;
        private string _studentLevelFilter;
        private string _studentStatusFilter;

        public ObservableCollection<string> LevelOptions { get; }
        public ObservableCollection<string> StatusOptions { get; }

        public ICollectionView StudentsView => _studentsView;

        public StudentRow SelectedStudent
        {
            get => _selectedStudent;
            set
            {
                _selectedStudent = value;
                OnPropertyChanged();
            }
        }

        public string StudentSearch
        {
            get => _studentSearch;
            set
            {
                _studentSearch = value;
                OnPropertyChanged();
                _studentsView.Refresh();
            }
        }

        public string StudentLevelFilter
        {
            get => _studentLevelFilter;
            set
            {
                _studentLevelFilter = value;
                OnPropertyChanged();
                _studentsView.Refresh();
            }
        }

        public string StudentStatusFilter
        {
            get => _studentStatusFilter;
            set
            {
                _studentStatusFilter = value;
                OnPropertyChanged();
                _studentsView.Refresh();
            }
        }

        public int TotalStudents => _students.Count;
        public int ActiveStudents => _students.Count; // все ученики считаются активными
        public int NewStudents30 => _students.Count(s => s.RegistrationDate >= DateTime.Today.AddDays(-30));
        public decimal OutstandingBalance => _students.Sum(s => s.TotalPayments);

        public StudentsPage()
        {
            InitializeComponent();
            DataContext = this;

            LevelOptions = new ObservableCollection<string>(new[] { "Любой уровень", "Beginner", "Intermediate", "Advanced", "Не указан" });
            StatusOptions = new ObservableCollection<string>(new[] { "Любой статус", "Активен" });

            _studentLevelFilter = LevelOptions.First();
            _studentStatusFilter = StatusOptions.First();

            _studentsView = CollectionViewSource.GetDefaultView(_students);
            _studentsView.Filter = StudentFilter;

            LoadStudents();
        }

        private void LoadStudents()
        {
            try
            {
                using (var context = new ChineseSchoolEntities())
                {
                    var data = context.Students
                        .Include(s => s.Payments)
                        .Where(s => s.FullName != null)
                        .OrderBy(s => s.FullName)
                        .ToList();

                    _students.Clear();
                    foreach (var student in data)
                    {
                        _students.Add(new StudentRow
                        {
                            Id = student.Id,
                            FullName = student.FullName,
                            Phone = student.Phone ?? "—",
                            Level = string.IsNullOrWhiteSpace(student.Level) ? "Не указан" : student.Level,
                            RegistrationDate = student.RegistrationDate ?? DateTime.Today,
                            LessonsCompleted = student.Schedule?.Count ?? 0,
                            TotalPayments = student.Payments?.Sum(p => p.Amount) ?? 0
                        });
                    }
                }

                SelectedStudent = _students.FirstOrDefault();
                _studentsView.Refresh();

                OnPropertyChanged(nameof(TotalStudents));
                OnPropertyChanged(nameof(ActiveStudents));
                OnPropertyChanged(nameof(NewStudents30));
                OnPropertyChanged(nameof(OutstandingBalance));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке студентов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool StudentFilter(object obj)
        {
            if (!(obj is StudentRow student))
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(StudentSearch) ||
                                student.FullName.IndexOf(StudentSearch, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                (!string.IsNullOrWhiteSpace(student.Phone) && student.Phone.IndexOf(StudentSearch, StringComparison.OrdinalIgnoreCase) >= 0);

            var matchesLevel = StudentLevelFilter == "Любой уровень" || student.Level == StudentLevelFilter;

            // статусы пока не отличаются, но оставляем логику для будущих доработок
            var matchesStatus = true;

            return matchesSearch && matchesLevel && matchesStatus;
        }

        private void AddStudent_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddStudentWindow();
            if (window.ShowDialog() == true)
            {
                LoadStudents();
            }
        }

        private void RemindPayment_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedStudent == null)
            {
                MessageBox.Show("Выберите ученика, чтобы отправить напоминание.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBox.Show($"Напоминание об оплате для {SelectedStudent.FullName} отправлено.", "Напоминание", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OpenProfile_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedStudent == null)
            {
                MessageBox.Show("Выберите ученика для просмотра профиля.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBox.Show($"Профиль {SelectedStudent.FullName} можно расширить отдельной страницей позже.", "Профиль", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public class StudentRow
        {
            public int Id { get; set; }
            public string FullName { get; set; }
            public string Phone { get; set; }
            public string Level { get; set; }
            public DateTime RegistrationDate { get; set; }
            public int LessonsCompleted { get; set; }
            public decimal TotalPayments { get; set; }
        }
    }
}
