using System;
using System.Linq;
using System.Windows;
using ChineseOnlineSchoolApp.Helpers;
using ChineseOnlineSchoolApp.Models;

namespace ChineseOnlineSchoolApp
{
    /// <summary>
    /// Логика взаимодействия для RegWindow.xaml
    /// </summary>
    public partial class RegWindow : Window
    {
        private readonly ChineseSchoolEntities _context = new ChineseSchoolEntities();

        public RegWindow()
        {
            InitializeComponent();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            AuthWindow auth = new AuthWindow();
            auth.Show();
            this.Close();
        }

        private void BtnReg_Click(object sender, RoutedEventArgs e)
        {
            string name = TBName.Text?.Trim();
            string phone = TBPhone.Text?.Trim();
            string login = TBLogin.Text?.Trim();
            string firstPassword = TBFirstPassword.Password?.Trim();
            string secondPassword = TBSecondPassword.Password?.Trim();

            if (string.IsNullOrEmpty(login) ||
                string.IsNullOrEmpty(firstPassword) ||
                string.IsNullOrEmpty(secondPassword) ||
                string.IsNullOrEmpty(name) ||
                string.IsNullOrEmpty(phone))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (firstPassword.Length < 6)
            {
                MessageBox.Show("Пароль должен быть длиннее 6 символов", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!string.Equals(firstPassword, secondPassword, StringComparison.Ordinal))
            {
                MessageBox.Show("Пароли не совпадают", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                if (_context.Administration.Any(a => a.Login == login))
                {
                    MessageBox.Show("Пользователь с таким логином уже существует.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var admin = new Administration
                {
                    Login = login,
                    FullName = name,
                    Password = SecurityHelper.ComputeHash(firstPassword)
                };

                _context.Administration.Add(admin);
                _context.SaveChanges();

                MessageBox.Show("Регистрация прошла успешно. Теперь вы можете войти.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);

                AuthWindow auth = new AuthWindow();
                auth.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при регистрации: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context.Dispose();
        }
    }
}