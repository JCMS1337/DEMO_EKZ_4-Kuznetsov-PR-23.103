using System;
using System.Windows;
using System.Windows.Controls;
using Realisation.Data;
using Realisation.Models;

namespace Realisation.Windows
{
    public partial class UserEditDialog : Window
    {
        private readonly UserRepository _userRepository = new UserRepository();
        private readonly User _editingUser;

        public UserEditDialog(User editingUser)
        {
            InitializeComponent();
            _editingUser = editingUser;
            InitializeForm();
        }

        private void InitializeForm()
        {
            if (_editingUser == null)
            {
                Title = "Добавление пользователя — ООО Молочный комбинат «Полесье»";
                HeaderTextBlock.Text = "Добавление пользователя";
                RoleComboBox.SelectedIndex = 1;
                IsBlockedCheckBox.IsChecked = false;
            }
            else
            {
                Title = "Редактирование пользователя — ООО Молочный комбинат «Полесье»";
                HeaderTextBlock.Text = "Редактирование пользователя";
                PasswordLabelTextBlock.Text = "Новый пароль (оставьте пустым, чтобы не менять)";
                LoginTextBox.Text = _editingUser.Login;
                FullNameTextBox.Text = _editingUser.FIO;
                SelectRole(_editingUser.Rol);
                IsBlockedCheckBox.IsChecked = _editingUser.Zablokirovan;
            }

            LoginTextBox.Focus();
        }

        private void SelectRole(string role)
        {
            foreach (object item in RoleComboBox.Items)
            {
                ComboBoxItem comboItem = item as ComboBoxItem;
                if (comboItem != null && string.Equals(Convert.ToString(comboItem.Content), role, StringComparison.Ordinal))
                {
                    RoleComboBox.SelectedItem = comboItem;
                    return;
                }
            }
            RoleComboBox.SelectedIndex = 1;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordInputBox.Password;
            string fullName = FullNameTextBox.Text.Trim();
            ComboBoxItem selectedRoleItem = RoleComboBox.SelectedItem as ComboBoxItem;
            string role = selectedRoleItem != null ? Convert.ToString(selectedRoleItem.Content) : string.Empty;
            bool isBlocked = IsBlockedCheckBox.IsChecked == true;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(role))
            {
                MessageBox.Show(
                    "Поля «Логин», «ФИО» и «Роль» обязательны для заполнения.",
                    "Ошибка валидации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (_editingUser == null && string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "При создании нового пользователя необходимо указать пароль.",
                    "Ошибка валидации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                int? excludeId = _editingUser != null ? (int?)_editingUser.Id : null;
                if (_userRepository.LoginExists(login, excludeId))
                {
                    MessageBox.Show(
                        "Пользователь с логином «" + login + "» уже существует в базе данных. Укажите другой логин.",
                        "Дублирование логина",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (_editingUser == null)
                {
                    User newUser = new User();
                    newUser.Login = login;
                    newUser.FIO = fullName;
                    newUser.Rol = role;
                    newUser.Zablokirovan = isBlocked;
                    _userRepository.AddUser(newUser, password);
                }
                else
                {
                    _editingUser.Login = login;
                    _editingUser.FIO = fullName;
                    _editingUser.Rol = role;
                    _editingUser.Zablokirovan = isBlocked;
                    _userRepository.UpdateUser(_editingUser, password);
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить данные пользователя:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
