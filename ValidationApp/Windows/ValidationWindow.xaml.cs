using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Xml.Linq;

namespace ValidationApp.Windows
{
    public partial class ValidationWindow : Window
    {
        private const string LocalUrl = "http://localhost:4444/TransferSimulator/fullName";
        private const string FallbackUrl = "http://prb.sylas.ru/TransferSimulator/fullName";
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

        private string _receivedFullName;
        private Process _emulatorProcess;

        public ValidationWindow()
        {
            InitializeComponent();
            Closed += (s, e) => StopEmulator();
        }

        private async void FetchDataButton_Click(object sender, RoutedEventArgs e)
        {
            FetchDataButton.IsEnabled = false;
            ReceivedFullNameTextBlock.Text = "Загрузка...";

            try
            {
                _receivedFullName = await GetFullNameAsync();
                ReceivedFullNameTextBlock.Text = _receivedFullName;
            }
            catch (Exception ex)
            {
                _receivedFullName = null;
                ReceivedFullNameTextBlock.Text = "Ошибка получения данных";
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                FetchDataButton.IsEnabled = true;
            }
        }

        private void ValidateAndSaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_receivedFullName))
            {
                MessageBox.Show("Сначала нажмите «Получить данные».", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Проверка двух критериев: 1) отсутствие спецсимволов, 2) отсутствие цифр
                bool hasSpecialChars = Regex.IsMatch(_receivedFullName, @"[^а-яА-ЯёЁa-zA-Z0-9\s\-]");
                bool hasDigits = Regex.IsMatch(_receivedFullName, @"\d");
                bool passed = !hasSpecialChars && !hasDigits;

                ValidationResultTextBlock.Text = passed
                    ? "Валидация пройдена успешно"
                    : "ФИО содержит запрещенные символы";

                WriteResultsToDocx(!hasSpecialChars, !hasDigits);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при записи в ТестКейс.docx:\n" + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task<string> GetFullNameAsync()
        {
            string json = await TryGetJsonAsync(LocalUrl) ?? await TryGetJsonAsync(FallbackUrl);

            if (string.IsNullOrWhiteSpace(json) && StartLocalEmulator())
            {
                for (int i = 0; i < 30 && string.IsNullOrWhiteSpace(json); i++)
                {
                    await Task.Delay(400);
                    json = await TryGetJsonAsync(LocalUrl);
                }
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidOperationException("Не удалось получить данные от эмулятора TransferSimulator.");
            }

            var data = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            if (data != null && data.ContainsKey("value") && data["value"] != null)
            {
                return Convert.ToString(data["value"]);
            }

            throw new InvalidOperationException("В ответе эмулятора отсутствует поле 'value'.");
        }

        private static async Task<string> TryGetJsonAsync(string url)
        {
            try
            {
                using (HttpResponseMessage response = await Http.GetAsync(url))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        return null;
                    }
                    byte[] bytes = await response.Content.ReadAsByteArrayAsync();
                    return Encoding.UTF8.GetString(bytes);
                }
            }
            catch
            {
                return null;
            }
        }

        private bool StartLocalEmulator()
        {
            if (_emulatorProcess != null && !_emulatorProcess.HasExited)
            {
                return true;
            }

            string jarPath = FindProjectFile(@"ПУ\Модуль 6\Прил_4_ОЗ_КОД 09.02.07-5-2026-М6\TransferSimulator.jar");
            if (jarPath == null)
            {
                return false;
            }

            _emulatorProcess = Process.Start(new ProcessStartInfo
            {
                FileName = "java",
                Arguments = "-jar \"" + jarPath + "\"",
                WorkingDirectory = Path.GetDirectoryName(jarPath),
                UseShellExecute = false,
                CreateNoWindow = true
            });
            return _emulatorProcess != null;
        }

        private void StopEmulator()
        {
            try
            {
                if (_emulatorProcess != null && !_emulatorProcess.HasExited)
                {
                    _emulatorProcess.Kill();
                }
            }
            catch { }
        }

        private static void WriteResultsToDocx(bool noSpecialChars, bool noDigits)
        {
            string docxPath = FindProjectFile(@"ПУ\Модуль 6\Прил_4_ОЗ_КОД 09.02.07-5-2026-М6\ТестКейс.docx")
                              ?? FindProjectFile(@"Docs\ТестКейс.docx");

            if (docxPath == null)
            {
                throw new FileNotFoundException("Файл ТестКейс.docx не найден.");
            }

            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            using (ZipArchive archive = ZipFile.Open(docxPath, ZipArchiveMode.Update))
            {
                ZipArchiveEntry entry = archive.GetEntry("word/document.xml");
                XDocument doc;
                using (StreamReader reader = new StreamReader(entry.Open(), Encoding.UTF8))
                {
                    doc = XDocument.Parse(reader.ReadToEnd());
                }

                SetBookmarkText(doc, w, "СпецСимвол1", noSpecialChars ? "Успешно" : "Не успешно");
                SetBookmarkText(doc, w, "СпецСимвол2", noDigits ? "Успешно" : "Не успешно");

                entry.Delete();
                ZipArchiveEntry updated = archive.CreateEntry("word/document.xml");
                using (StreamWriter writer = new StreamWriter(updated.Open(), new UTF8Encoding(false)))
                {
                    writer.Write(doc.ToString(SaveOptions.DisableFormatting));
                }
            }
        }

        private static void SetBookmarkText(XDocument doc, XNamespace w, string bookmarkName, string text)
        {
            XElement bookmark = doc.Descendants(w + "bookmarkStart")
                .FirstOrDefault(x => (string)x.Attribute(w + "name") == bookmarkName);
            if (bookmark == null || bookmark.Parent == null)
            {
                return;
            }

            foreach (XElement run in bookmark.Parent.Elements(w + "r").ToList())
            {
                run.Remove();
            }

            bookmark.AddAfterSelf(new XElement(w + "r", new XElement(w + "t", text)));
        }

        private static string FindProjectFile(string relativeFromRoot)
        {
            string root = Path.GetDirectoryName(typeof(ValidationWindow).Assembly.Location);
            for (int i = 0; i < 6 && !string.IsNullOrEmpty(root); i++)
            {
                string candidate = Path.Combine(root, relativeFromRoot);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
                root = Path.GetDirectoryName(root);
            }
            return null;
        }
    }
}
