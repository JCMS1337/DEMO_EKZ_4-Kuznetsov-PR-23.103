using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Realisation.Data;
using Realisation.Models;

namespace Realisation.Windows
{
    public partial class LoginWindow : Window
    {
        private readonly UserRepository _userRepository = new UserRepository();
        private readonly Random _random = new Random();
        private readonly BitmapImage[] _pieceImages = new BitmapImage[4];
        private readonly int[] _currentOrder = new int[4];
        private int _selectedSlotIndex = -1;

        public LoginWindow()
        {
            InitializeComponent();
            LoadPuzzleImages();
            ShufflePuzzle();
            LoginTextBox.Focus();
        }

        private void LoadPuzzleImages()
        {
            for (int i = 0; i < 4; i++)
            {
                string uriPath = "pack://application:,,,/Assets/" + (i + 1) + ".png";
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri(uriPath, UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.EndInit();
                _pieceImages[i] = image;
            }
        }

        private void ShufflePuzzle()
        {
            for (int i = 0; i < 4; i++)
            {
                _currentOrder[i] = i;
            }

            do
            {
                for (int i = _currentOrder.Length - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    int temp = _currentOrder[i];
                    _currentOrder[i] = _currentOrder[j];
                    _currentOrder[j] = temp;
                }
            }
            while (IsPuzzleSolved());

            _selectedSlotIndex = -1;
            RenderPuzzle();
        }

        private bool IsPuzzleSolved()
        {
            for (int i = 0; i < 4; i++)
            {
                if (_currentOrder[i] != i)
                {
                    return false;
                }
            }
            return true;
        }

        private void RenderPuzzle()
        {
            Image[] imageControls = new Image[] { TileImage0, TileImage1, TileImage2, TileImage3 };
            Button[] tileButtons = new Button[] { TileButton0, TileButton1, TileButton2, TileButton3 };

            for (int i = 0; i < 4; i++)
            {
                int pieceIndex = _currentOrder[i];
                imageControls[i].Source = _pieceImages[pieceIndex];

                if (i == _selectedSlotIndex)
                {
                    tileButtons[i].BorderBrush = new SolidColorBrush(Color.FromRgb(29, 78, 216));
                    tileButtons[i].BorderThickness = new Thickness(3);
                }
                else
                {
                    tileButtons[i].BorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));
                    tileButtons[i].BorderThickness = new Thickness(1);
                }
            }

            if (IsPuzzleSolved())
            {
                CaptchaStatusTextBlock.Text = "Капча собрана верно. Можно выполнить вход.";
                CaptchaStatusTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(21, 128, 61));
            }
            else
            {
                CaptchaStatusTextBlock.Text = "Соберите пазл 2×2: кликайте по двум фрагментам для обмена.";
                CaptchaStatusTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105));
            }
        }

        private void TileButton_Click(object sender, RoutedEventArgs e)
        {
            Button clickedButton = sender as Button;
            if (clickedButton == null)
            {
                return;
            }

            int slotIndex = Convert.ToInt32(clickedButton.Tag);
            if (_selectedSlotIndex == -1)
            {
                _selectedSlotIndex = slotIndex;
            }
            else if (_selectedSlotIndex == slotIndex)
            {
                _selectedSlotIndex = -1;
            }
            else
            {
                int temp = _currentOrder[_selectedSlotIndex];
                _currentOrder[_selectedSlotIndex] = _currentOrder[slotIndex];
                _currentOrder[slotIndex] = temp;
                _selectedSlotIndex = -1;
            }

            RenderPuzzle();
        }

        private void ShuffleCaptchaButton_Click(object sender, RoutedEventArgs e)
        {
            ShufflePuzzle();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordInputBox.Password;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Пожалуйста, заполните обязательные поля «Логин» и «Пароль».",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                User user = _userRepository.GetByLogin(login);
                if (user == null)
                {
                    MessageBox.Show(
                        "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные",
                        "Ошибка авторизации",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (user.Zablokirovan)
                {
                    MessageBox.Show(
                        "Вы заблокированы. Обратитесь к администратору",
                        "Доступ запрещен",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                bool passwordValid = SecurityHelper.VerifyPassword(password, user.Parol);
                bool captchaValid = IsPuzzleSolved();

                if (!passwordValid || !captchaValid)
                {
                    int attempts = _userRepository.RegisterFailedAttempt(user.Id);
                    if (attempts >= 3)
                    {
                        MessageBox.Show(
                            "Вы заблокированы. Обратитесь к администратору",
                            "Учетная запись заблокирована",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                    else
                    {
                        MessageBox.Show(
                            "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные",
                            "Ошибка авторизации",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                    return;
                }

                _userRepository.ResetFailedAttempts(user.Id);

                MessageBox.Show(
                    "Вы успешно авторизовались",
                    "Авторизация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Window nextWindow;
                if (string.Equals(user.Rol, "Администратор", StringComparison.Ordinal))
                {
                    nextWindow = new AdminWindow(user);
                }
                else
                {
                    nextWindow = new UserWindow(user);
                }

                nextWindow.Show();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка при обращении к базе данных:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
