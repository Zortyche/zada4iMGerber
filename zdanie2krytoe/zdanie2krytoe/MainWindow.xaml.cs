using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;

namespace zdanie2krytoe
{
    public partial class MainWindow : Window
    {
        Database db;
        List<string[]> pages = new List<string[]>();
        List<Control> inputs = new List<Control>();
        List<string> roles = new List<string>();
        string table;
        string[] fields;
        string id;
        string oldStatus;

        public MainWindow()
        {
            InitializeComponent();
            try
            {
                string folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                db = new Database(Path.Combine(folder, "GerberFactory.db"));
                Closed += (s, e) => db.Close();
                if (db.Query("SELECT ID FROM [User]").Rows.Count == 0)
                {
                    CreateUser("admin", "admin123", "1");
                    CreateUser("sklad", "sklad123", "2");
                    CreateUser("master", "master123", "3");
                }
                Hint.Text = "Учебный вход: admin / admin123\nСклад: sklad / sklad123\nПроизводство: master / master123";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                Close();
            }
        }

        string Hash(string password, byte[] salt)
        {
            using (var key = new Rfc2898DeriveBytes(password, salt, 100000, HashAlgorithmName.SHA256))
                return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(key.GetBytes(32));
        }

        string NewPassword(string password)
        {
            byte[] salt = new byte[16];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);
            return Hash(password, salt);
        }

        void CreateUser(string login, string password, string role)
        {
            db.Query("INSERT OR IGNORE INTO [User](Логин,Пароль) VALUES (?,?)", login, NewPassword(password));
            db.Query("INSERT OR IGNORE INTO UserRole(Пользователь,Роль) SELECT ID,? FROM [User] WHERE Логин=?", role, login);
        }

        void SignIn(object sender, RoutedEventArgs e)
        {
            var users = db.Query("SELECT * FROM [User] WHERE Логин=?", Login.Text.Trim());
            string password = Password.Password;
            Password.Clear();
            if (users.Rows.Count == 0) { MessageBox.Show("Проверьте логин и пароль"); return; }
            string saved = users.Rows[0]["Пароль"].ToString();
            if (Hash(password, Convert.FromBase64String(saved.Split(':')[0])) != saved)
            {
                MessageBox.Show("Проверьте логин и пароль");
                return;
            }

            roles.Clear();
            var access = db.Query("SELECT Роль FROM UserRole WHERE Пользователь=?", users.Rows[0]["ID"].ToString());
            foreach (DataRow row in access.Rows) roles.Add(row[0].ToString());
            if (roles.Count == 0) { MessageBox.Show("Обратитесь к администратору за ролью"); return; }

            string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fields.txt");
            foreach (string line in File.ReadAllLines(file))
            {
                string[] page = line.Split(' ');
                if (!Allowed(page[0])) continue;
                pages.Add(page);
                Pages.Items.Add(page[1]);
            }
            Account.Text = Login.Text;
            LoginPanel.Visibility = Visibility.Collapsed;
            Workspace.Visibility = Visibility.Visible;
            Pages.SelectedIndex = 0;
        }

        bool Allowed(string name)
        {
            if (roles.Contains("1")) return true;
            string[] warehouse = { "Material", "Supplier", "Warehouse", "PurchaseOrder", "PurchaseReceipt", "StockBalance" };
            string[] factory = { "Product", "Material", "Employee", "Equipment", "TechRoute", "TechOperation",
                "BillOfMaterials", "ProductionOrder", "ProductionStage", "QualityDefect", "WorkLog", "EquipmentUsageLog", "StockBalance" };
            return roles.Contains("2") && warehouse.Contains(name) || roles.Contains("3") && factory.Contains(name);
        }

        void SignOut(object sender, RoutedEventArgs e)
        {
            Pages.Items.Clear();
            pages.Clear();
            roles.Clear();
            Login.Clear();
            Workspace.Visibility = Visibility.Collapsed;
            LoginPanel.Visibility = Visibility.Visible;
        }

        void ChangePage(object sender, SelectionChangedEventArgs e)
        {
            if (Pages.SelectedIndex < 0) return;
            string[] page = pages[Pages.SelectedIndex];
            table = page[0];
            Heading.Text = page[1];
            fields = page.Skip(2).ToArray();
            LoadPage();
        }

        // Название поля идёт до специального символа в Fields.txt.
        string NameOf(string field)
        {
            return field.Split(':', '=', '#', '+', '~', '!', '@')[0];
        }

        void LoadPage()
        {
            id = null;
            string columns = table == "User" ? "ID,Логин" : "*";
            Table.ItemsSource = db.Query("SELECT " + columns + " FROM [" + table + "] ORDER BY ID DESC").DefaultView;
            bool readOnly = table == "StockBalance" || table == "Role";
            Editor.Visibility = readOnly ? Visibility.Collapsed : Visibility.Visible;
            Note.Text = readOnly ? "Только просмотр" : "Заполните форму для добавления записи.";
            if (CanEdit()) Note.Text += " Выберите строку для изменения.";
            if (table == "PurchaseReceipt") Note.Text = "Принято — только годные материалы. Брак вводится отдельно.";
            if (table == "User") Note.Text = "После создания пользователя назначьте роль в разделе «Доступ».";
            if (table == "ProductionOrder") Note.Text = "Выберите заказ для смены статуса. Новый заказ всегда запланирован.";
            ShowForm(null);
        }

        bool CanEdit()
        {
            return new[] { "Product", "Material", "Supplier", "Employee", "Equipment", "ProductionOrder", "ProductionStage" }.Contains(table);
        }

        void SelectRow(object sender, SelectionChangedEventArgs e)
        {
            var row = Table.SelectedItem as DataRowView;
            if (row != null && CanEdit()) ShowForm(row);
        }

        void ShowForm(DataRowView row)
        {
            Fields.Children.Clear();
            inputs.Clear();
            id = row == null ? null : row["ID"].ToString();
            SaveButton.Content = id == null ? "Добавить" : "Сохранить";
            foreach (string field in fields)
            {
                string name = NameOf(field);
                string value = row == null ? "" : row[name].ToString();
                string label = name.Replace('_', ' ');
                if (field.EndsWith("@")) label += " (гггг-мм-дд)";
                Fields.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 6, 0, 4) });

                Control input;
                if (field.Contains(":"))
                {
                    string other = field.Split(':')[1];
                    var list = new ComboBox();
                    string columns = other == "User" ? "ID,Логин" : "*";
                    foreach (DataRow item in db.Query("SELECT " + columns + " FROM [" + other + "]").Rows)
                    {
                        string text = string.Join(" · ", item.ItemArray.Take(4));
                        list.Items.Add(new ComboBoxItem { Content = text, Tag = item[0] });
                        if (item[0].ToString() == value) list.SelectedIndex = list.Items.Count - 1;
                    }
                    input = list;
                }
                else if (field.Contains("="))
                {
                    string[] options = field.Split('=')[1].Replace('_', ' ').Split('/');
                    var list = new ComboBox { ItemsSource = options, SelectedIndex = 0 };
                    if (row != null) list.SelectedItem = value;
                    if (table == "ProductionOrder" && name == "Статус")
                    {
                        oldStatus = value;
                        list.IsEnabled = row != null;
                    }
                    input = list;
                }
                else if (name == "Пароль") input = new PasswordBox();
                else
                {
                    if (row == null && field.EndsWith("@")) value = DateTime.Today.ToString("yyyy-MM-dd");
                    input = new TextBox { Text = value };
                }
                if (row != null && (table == "ProductionOrder" || table == "ProductionStage") && name != "Статус")
                    input.IsEnabled = false;
                inputs.Add(input);
                Fields.Children.Add(input);
            }
        }

        bool CanMove(string next)
        {
            if (oldStatus == "Отгружен" || oldStatus == "Отменён") return false;
            if (next == "Отменён" || next == "Приостановлен") return true;
            switch (oldStatus)
            {
                case "Запланирован":
                case "Приостановлен":
                case "Возврат на доработку": return next == "В работе";
                case "В работе": return next == "На контроле качества";
                case "На контроле качества": return next == "Готов к отгрузке" || next == "Возврат на доработку";
                case "Готов к отгрузке": return next == "Отгружен" || next == "Возврат на доработку";
                default: return false;
            }
        }

        string ReadValue(int i)
        {
            string field = fields[i];
            string value = "";
            if (inputs[i] is TextBox box) value = box.Text.Trim();
            if (inputs[i] is PasswordBox password) value = password.Password;
            if (inputs[i] is ComboBox list && list.SelectedItem != null)
            {
                if (list.SelectedItem is ComboBoxItem item) value = item.Tag.ToString();
                else value = list.SelectedItem.ToString();
            }
            if (string.IsNullOrWhiteSpace(value)) throw new Exception("Заполните поле " + NameOf(field));
            if (field.EndsWith("#") && (!int.TryParse(value, out int count) || count <= 0))
                throw new Exception("Введите целое число больше нуля");
            if (field.EndsWith("+") || field.EndsWith("~"))
            {
                value = value.Replace(',', '.');
                if (!decimal.TryParse(value, System.Globalization.NumberStyles.AllowDecimalPoint,
                    System.Globalization.CultureInfo.InvariantCulture, out decimal number) || number == 0 && field.EndsWith("+"))
                    throw new Exception("Проверьте число в поле " + NameOf(field));
            }
            if (field.EndsWith("@") && !DateTime.TryParseExact(value, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
                throw new Exception("Введите дату в формате гггг-мм-дд");
            if (field == "Пароль") return NewPassword(value);
            return value;
        }

        void Save(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!Allowed(table) || table == "StockBalance" || table == "Role") return;
                var names = new List<string>();
                var values = new List<string>();
                for (int i = 0; i < fields.Length; i++)
                {
                    names.Add(NameOf(fields[i]));
                    values.Add(ReadValue(i));
                }

                if (table == "PurchaseOrder")
                {
                    var culture = System.Globalization.CultureInfo.InvariantCulture;
                    if (decimal.Parse(values[2], culture) < decimal.Parse(values[5], culture))
                        throw new Exception("Заказ меньше минимальной партии");
                    if (decimal.Parse(values[4], culture) > 100) throw new Exception("Скидка не может превышать 100%");
                }

                if (id == null)
                {
                    string marks = string.Join(",", names.Select(n => "?"));
                    db.Query("INSERT INTO [" + table + "] (" + string.Join(",", names) + ") VALUES (" + marks + ")", values.ToArray());
                }
                else if (table == "ProductionOrder")
                {
                    string next = values.Last();
                    if (!CanMove(next)) throw new Exception("Недопустимый переход из статуса «" + oldStatus + "»");
                    db.Query("UPDATE ProductionOrder SET Статус=? WHERE ID=? AND Статус=?", next, id, oldStatus);
                    if (db.Query("SELECT changes()").Rows[0][0].ToString() == "0")
                        throw new Exception("Заказ изменён. Обновите таблицу.");
                }
                else if (CanEdit())
                {
                    string changes = string.Join(",", names.Select(n => n + "=?"));
                    values.Add(id);
                    db.Query("UPDATE [" + table + "] SET " + changes + " WHERE ID=?", values.ToArray());
                }
                LoadPage();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message.Contains("UNIQUE") ? "Такая запись уже существует" : ex.Message);
            }
        }

        void Clear(object sender, RoutedEventArgs e)
        {
            Table.UnselectAll();
            ShowForm(null);
        }

        void RefreshPage(object sender, RoutedEventArgs e)
        {
            LoadPage();
        }
    }
}
