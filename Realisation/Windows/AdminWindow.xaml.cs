using System;
using System.Windows;
using Realisation.Data;
using Realisation.Models;

namespace Realisation.Windows
{
    public partial class AdminWindow : Window
    {
        private readonly User _currentUser;
        private readonly UserRepository _userRepository = new UserRepository();
        private readonly OrderRepository _orderRepository = new OrderRepository();

        public AdminWindow(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            WelcomeTextBlock.Text = "Администратор: " + _currentUser.FIO;
            LoadUsers();
            LoadOrders();
        }

        private void LoadUsers()
        {
            try
            {
                UsersDataGrid.ItemsSource = _userRepository.GetAllUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить список пользователей:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadOrders()
        {
            try
            {
                OrdersDataGrid.ItemsSource = _orderRepository.GetOrderCosts();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить заказы:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            UserEditDialog dialog = new UserEditDialog(null);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                LoadUsers();
            }
        }

        private void EditUserButton_Click(object sender, RoutedEventArgs e)
        {
            User selected = UsersDataGrid.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show(
                    "Выберите пользователя в таблице для редактирования.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            UserEditDialog dialog = new UserEditDialog(selected);
            dialog.Owner = this;
            if (dialog.ShowDialog() == true)
            {
                LoadUsers();
            }
        }

        private void UnblockUserButton_Click(object sender, RoutedEventArgs e)
        {
            User selected = UsersDataGrid.SelectedItem as User;
            if (selected == null)
            {
                MessageBox.Show(
                    "Выберите пользователя в таблице для снятия блокировки.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (!selected.Zablokirovan && selected.NeudachnyePopytki == 0)
            {
                MessageBox.Show(
                    "Выбранный пользователь не заблокирован.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                _userRepository.UnblockUser(selected.Id);
                LoadUsers();
                MessageBox.Show(
                    "Блокировка пользователя «" + selected.Login + "» снята.",
                    "Готово",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось снять блокировку:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshUsersButton_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        private void RefreshOrdersButton_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }
    }
}
