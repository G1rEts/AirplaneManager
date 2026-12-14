using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using AirplaneManager.Exceptions;
using AirplaneManager.Managers;
using AirplaneManager.Managers.Crud;
using AirplaneManager.Models;

namespace AirplaneManager.UI
{
    // Универсальная форма создания, редактирования и просмотра сущностей системы
    public class EntityEditForm : Form
    {
        private readonly EntityType _entityType;
        private readonly int? _editId;
        private readonly bool _isReadOnly;

        private TableLayoutPanel _fieldsGrid = null!;
        private Panel? _readOnlyDetailsPanel;
        private DataGridView? _gridPrimaryDetails;
        private DataGridView? _gridSecondaryDetails;
        private Label? _lblPrimarySection;
        private Label? _lblSecondarySection;
        private Label _lblValidationStatus = null!;
        private Button _btnSave = null!;

        // Поля ввода для разных сущностей
        private TextBox _txt1 = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private TextBox _txt2 = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private TextBox _txt3 = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private TextBox _txt4 = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private TextBox _txtAge = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private TextBox _txtNum1 = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private TextBox _txtNum2 = new TextBox { Width = 250, Font = new Font("Arial", 11) };
        private NumericUpDown _num3 = new NumericUpDown { Width = 250, Font = new Font("Arial", 11), Minimum = 1, Maximum = 2, ReadOnly = true, BackColor = Color.White };

        private ComboBox _cmb1 = new ComboBox { Width = 250, Font = new Font("Arial", 11), DropDownStyle = ComboBoxStyle.DropDownList };
        private ComboBox _cmb2 = new ComboBox { Width = 250, Font = new Font("Arial", 11), DropDownStyle = ComboBoxStyle.DropDownList };

        private CheckBox _chkAssignPlane = new CheckBox { Text = "Назначить самолет на рейс", AutoSize = true, Font = new Font("Arial", 10, FontStyle.Bold), Checked = true };
        private TextBox _txtFlightDate = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Arial", 11), MaxLength = 10 };
        private TextBox _txtFlightTime = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Arial", 11), MaxLength = 5 };
        private Button _btnPickDate = null!;
        private Button _btnPickTime = null!;
        private Panel _pnlFlightDateTime = null!;

        // Идентификаторы выбранного персонала и пассажиров для рейса
        private List<int> _selectedPilotIds = new List<int>();
        private List<int> _selectedAttendantIds = new List<int>();
        private List<int> _selectedPassengerIds = new List<int>();
        private HashSet<string> _existingRouteNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Кнопки открытия модальных окон выбора
        private Button _btnSelectPilots = null!;
        private Button _btnSelectAttendants = null!;
        private Button _btnSelectPassengers = null!;

        // Конструктор формы: принимает тип сущности, ID записи и флаг режима просмотра
        public EntityEditForm(EntityType entityType, int? editId = null, bool isReadOnly = false)
        {
            _entityType = entityType;
            _editId = editId;
            _isReadOnly = isReadOnly;

            BuildFormUi();

            if (!_isReadOnly)
            {
                SetupReactiveEvents();
            }

            if (_editId.HasValue)
            {
                LoadExistingData(_editId.Value);
            }

            if (_isReadOnly)
            {
                ApplyReadOnlyState();
            }
            else
            {
                this.Shown += (s, e) => ValidateFormInputs();
                ValidateFormInputs();
            }
        }

        // Построение элементов интерфейса и полей ввода
        private void BuildFormUi()
        {
            bool hasRichDetails = _isReadOnly && HasRichDetailsView(_entityType);
            string mode = _isReadOnly
                ? $"Просмотр (ID: {_editId})"
                : (_editId.HasValue ? $"Редактирование (ID: {_editId})" : "Добавление новой записи");

            this.Text = $"{mode} — {GetEntityTitle(_entityType)}";
            this.Size = hasRichDetails
                ? new Size(900, _entityType == EntityType.Flight || _entityType == EntityType.Airport ? 680 : 580)
                : new Size(540, _entityType == EntityType.Flight ? 520 : 450);
            this.MinimumSize = hasRichDetails ? new Size(720, 480) : Size.Empty;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = hasRichDetails ? FormBorderStyle.Sizable : FormBorderStyle.FixedDialog;
            this.MaximizeBox = hasRichDetails;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(245, 245, 245);

            _fieldsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(20, 20, 20, 10)
            };
            _fieldsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            _fieldsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));

            switch (_entityType)
            {
                case EntityType.Airport:
                    AddRow("Название аэропорта:", _txt1);
                    AddRow("Код IATA (3 буквы):", _txt2);
                    AddRow("Город:", _txt3);
                    AddRow("Страна:", _txt4);
                    break;

                case EntityType.Airplane:
                    AddRow("Модель самолета:", _txt1);
                    _txtNum1.Text = "150";
                    AddRow("Вместимость (пасс.):", _txtNum1);
                    break;

                case EntityType.Passenger:
                    AddRow("Имя:", _txt1);
                    AddRow("Фамилия:", _txt2);
                    _txtAge.Text = "25";
                    AddRow("Возраст:", _txtAge);
                    AddRow("Паспорт:", _txt3);
                    _txtNum2.Text = "0";
                    AddRow("Бонусные мили:", _txtNum2);
                    break;

                case EntityType.Pilot:
                    AddRow("Имя:", _txt1);
                    AddRow("Фамилия:", _txt2);
                    _txtAge.Text = "30";
                    AddRow("Возраст:", _txtAge);
                    AddRow("Паспорт:", _txt3);
                    _txtNum2.Text = "500";
                    AddRow("Налет часов:", _txtNum2);
                    AddRow("Лицензия (6 цифр):", _txt4);
                    _num3.Minimum = 1; _num3.Maximum = 2; _num3.Value = 1;
                    _num3.ReadOnly = true; _num3.BackColor = Color.White;
                    AddRow("Класс/Ранг пилота:", _num3);
                    break;

                case EntityType.FlightAttendant:
                    AddRow("Имя:", _txt1);
                    AddRow("Фамилия:", _txt2);
                    _txtAge.Text = "23";
                    AddRow("Возраст:", _txtAge);
                    AddRow("Паспорт:", _txt3);
                    _txtNum2.Text = "2";
                    AddRow("Стаж работы (лет):", _txtNum2);
                    AddRow("Языки (через запятую):", _txt4);
                    break;

                case EntityType.Route:
                    AddRow("Номер маршрута (напр. SU-101):", _txt1);
                    AddRow("Длительность (часов):", _txt2);
                    var airports1 = AirportCrudManager.GetAll();
                    var airports2 = AirportCrudManager.GetAll();
                    _cmb1.DataSource = airports1;
                    _cmb2.DataSource = airports2;
                    AddRow("Аэропорт вылета:", _cmb1);
                    AddRow("Аэропорт прилета:", _cmb2);
                    if (!_isReadOnly)
                    {
                        _existingRouteNumbers = RouteCrudManager.GetAll()
                            .Where(r => !_editId.HasValue || r.Id != _editId.Value)
                            .Select(r => r.RouteNumber.Trim())
                            .Where(n => !string.IsNullOrEmpty(n))
                            .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    }
                    break;

                case EntityType.Flight:
                    _pnlFlightDateTime = BuildFlightDateTimePicker(DateTime.Now);
                    AddRow("Дата и время вылета:", _pnlFlightDateTime);
                    _cmb1.DataSource = RouteCrudManager.GetAll();
                    AddRow("Маршрут:", _cmb1);

                    if (_isReadOnly)
                    {
                        AddRow("Вылет:", _txt1);
                        AddRow("Прилет:", _txt2);
                        AddRow("Длительность (ч):", _txt3);
                        _cmb2.DataSource = AirplaneCrudManager.GetAll();
                        AddRow("Самолет:", _cmb2);
                    }
                    else
                    {
                        AddRow("Опция борта:", _chkAssignPlane);
                        _cmb2.DataSource = AirplaneCrudManager.GetAll();
                        AddRow("Самолет:", _cmb2);

                        _btnSelectPilots = CreatePersonnelButton("Пилоты (выбрано: 0)", OnSelectPilotsClick);
                        _btnSelectAttendants = CreatePersonnelButton("Бортпроводники (выбрано: 0)", OnSelectAttendantsClick);
                        _btnSelectPassengers = CreatePersonnelButton("Пассажиры (выбрано: 0)", OnSelectPassengersClick);

                        AddRow("Пилоты:", _btnSelectPilots);
                        AddRow("Бортпроводники:", _btnSelectAttendants);
                        AddRow("Пассажиры:", _btnSelectPassengers);
                    }
                    break;
            }

            _lblValidationStatus = new Label
            {
                Dock = DockStyle.Top,
                Height = 35,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Arial", 10, FontStyle.Bold),
                ForeColor = Color.DarkRed,
                Visible = !_isReadOnly
            };

            var pnlButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 65,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(15, 10, 20, 10),
                BackColor = Color.FromArgb(230, 230, 230)
            };

            var btnCancel = new Button
            {
                Text = _isReadOnly ? "Закрыть" : "Отмена",
                Size = new Size(120, 40),
                Font = new Font("Arial", 11),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White
            };
            btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;

            _btnSave = new Button
            {
                Text = "Сохранить",
                Size = new Size(150, 40),
                Font = new Font("Arial", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 150, 80),
                ForeColor = Color.White,
                Margin = new Padding(0, 0, 10, 0),
                Visible = !_isReadOnly
            };
            _btnSave.Click += BtnSave_Click;

            pnlButtons.Controls.AddRange(new Control[] { btnCancel, _btnSave });

            if (hasRichDetails)
            {
                BuildReadOnlyDetailsPanel();
                this.Controls.Add(_readOnlyDetailsPanel!);
            }

            this.Controls.Add(_lblValidationStatus);
            this.Controls.Add(_fieldsGrid);
            this.Controls.Add(pnlButtons);
        }

        // Создание кнопки выбора членов экипажа или пассажиров
        private Button CreatePersonnelButton(string text, EventHandler onClick)
        {
            var btn = new Button
            {
                Text = text,
                Width = 250,
                Height = 36,
                Font = new Font("Arial", 10, FontStyle.Bold),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 180);
            btn.Click += onClick;
            return btn;
        }

        // Открытие диалогового окна выбора пилотов
        private void OnSelectPilotsClick(object? sender, EventArgs e)
        {
            var items = PilotCrudManager.GetAll().OrderBy(p => p.Rang).ThenBy(p => p.LastName).Select(p => new SelectableItem
            {
                Id = p.Id,
                Title = $"{p.FirstName} {p.LastName}",
                Details = $"Ранг: {p.Rang} | Налет: {p.FlightHours} ч | Лицензия: {p.LicenseNumber}"
            }).ToList();

            using (var dlg = new MultiSelectDialog("Выбор пилотов на рейс", items, _selectedPilotIds))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedPilotIds = dlg.SelectedIds.ToList();
                    UpdatePersonnelButtons();
                    ValidateFormInputs();
                }
            }
        }

        // Открытие диалогового окна выбора бортпроводников
        private void OnSelectAttendantsClick(object? sender, EventArgs e)
        {
            var items = FlightAttendantCrudManager.GetAll().OrderBy(a => a.Service).ThenBy(a => a.LastName).Select(a => new SelectableItem
            {
                Id = a.Id,
                Title = $"{a.FirstName} {a.LastName}",
                Details = $"Стаж: {a.Service} лет | Паспорт: {a.Passport} | Языки: {string.Join(", ", a.Languages)}"
            }).ToList();

            using (var dlg = new MultiSelectDialog("Выбор бортпроводников на рейс", items, _selectedAttendantIds))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedAttendantIds = dlg.SelectedIds.ToList();
                    UpdatePersonnelButtons();
                    ValidateFormInputs();
                }
            }
        }

        // Открытие диалогового окна выбора пассажиров
        private void OnSelectPassengersClick(object? sender, EventArgs e)
        {
            var items = PassengerCrudManager.GetAll().OrderBy(p => p.LastName).ThenBy(p => p.FirstName).Select(pass => new SelectableItem
            {
                Id = pass.Id,
                Title = $"{pass.FirstName} {pass.LastName}",
                Details = $"Возраст: {pass.Age} | Паспорт: {pass.Passport} | Бонусы: {pass.Bonus} миль"
            }).ToList();

            using (var dlg = new MultiSelectDialog("Выбор пассажиров на рейс", items, _selectedPassengerIds))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedPassengerIds = dlg.SelectedIds.ToList();
                    UpdatePersonnelButtons();
                    ValidateFormInputs();
                }
            }
        }

        // Обновление счетчиков на кнопках выбора персонала
        private void UpdatePersonnelButtons()
        {
            if (_btnSelectPilots != null)
                _btnSelectPilots.Text = $"Пилоты (выбрано: {_selectedPilotIds.Count})";
            if (_btnSelectAttendants != null)
                _btnSelectAttendants.Text = $"Бортпроводники (выбрано: {_selectedAttendantIds.Count})";
            if (_btnSelectPassengers != null)
                _btnSelectPassengers.Text = $"Пассажиры (выбрано: {_selectedPassengerIds.Count})";
        }

        // Добавление строки с текстовой подписью и элементом управления
        private void AddRow(string labelText, Control control)
        {
            int row = _fieldsGrid.RowCount++;
            _fieldsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label
            {
                Text = labelText,
                Font = new Font("Arial", 10, FontStyle.Bold),
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(3, 8, 3, 8)
            };
            control.Margin = new Padding(3, 5, 3, 5);
            _fieldsGrid.Controls.Add(lbl, 0, row);
            _fieldsGrid.Controls.Add(control, 1, row);
        }

        // Настройка событий для реактивной валидации при вводе
        private void SetupReactiveEvents()
        {
            // Реактивная валидация при вводе любого текста
            _txt1.TextChanged += (s, e) => ValidateFormInputs();
            _txt2.TextChanged += (s, e) =>
            {
                // Автоматический перевод кода IATA в верхний регистр
                if (_entityType == EntityType.Airport && _txt2.Text != _txt2.Text.ToUpper())
                {
                    int pos = _txt2.SelectionStart;
                    _txt2.Text = _txt2.Text.ToUpper();
                    _txt2.SelectionStart = pos;
                }
                ValidateFormInputs();
            };
            _txt3.TextChanged += (s, e) => ValidateFormInputs();
            _txt4.TextChanged += (s, e) => ValidateFormInputs();
            _txtAge.TextChanged += (s, e) => ValidateFormInputs();
            _txtNum1.TextChanged += (s, e) => ValidateFormInputs();
            _txtNum2.TextChanged += (s, e) => ValidateFormInputs();
            _num3.KeyPress += (s, e) => e.Handled = true;
            _txtFlightDate.TextChanged += (s, e) => ValidateFormInputs();
            _txtFlightTime.TextChanged += (s, e) => ValidateFormInputs();

            _txtFlightTime.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar != ':')
                {
                    e.Handled = true;
                    return;
                }

                if (_txtFlightTime.Text.Length == 2 && !_txtFlightTime.Text.Contains(':') && char.IsDigit(e.KeyChar))
                {
                    _txtFlightTime.Text += ":";
                    _txtFlightTime.SelectionStart = _txtFlightTime.Text.Length;
                }
            };

            // Реактивная проверка совпадения аэропортов при выборе из списка
            _cmb1.SelectedIndexChanged += (s, e) => ValidateFormInputs();
            _cmb2.SelectedIndexChanged += (s, e) => ValidateFormInputs();

            // Реактивное включение/отключение выбора самолета по чекбоксу
            _chkAssignPlane.CheckedChanged += (s, e) =>
            {
                _cmb2.Enabled = _chkAssignPlane.Checked;
                ValidateFormInputs();
            };

            _txt3.KeyPress += (s, e) =>
            {
                if (_entityType != EntityType.Passenger && _entityType != EntityType.Pilot && _entityType != EntityType.FlightAttendant)
                {
                    return;
                }

                // Разрешаем только цифры и клавишу Backspace
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                    return;
                }

                // Автоматическая вставка пробела после 4-й цифры
                string text = _txt3.Text;
                if (text.Length == 4 && !text.EndsWith(" ") && !char.IsControl(e.KeyChar))
                {
                    _txt3.Text = text + " ";
                    _txt3.SelectionStart = _txt3.Text.Length; // Переносим курсор в конец
                }
            };
        }

        // Проверка корректности введенных значений и блокировка кнопки сохранения при ошибке
        private void ValidateFormInputs()
        {
            string error = "";

            switch (_entityType)
            {
                case EntityType.Airport:
                    if (string.IsNullOrWhiteSpace(_txt1.Text)) error = "Введите название аэропорта";
                    else if (_txt2.Text.Trim().Length != 3) error = "Код IATA должен состоять ровно из 3 букв!";
                    else if (string.IsNullOrWhiteSpace(_txt3.Text) || string.IsNullOrWhiteSpace(_txt4.Text)) error = "Заполните город и страну";
                    break;

                case EntityType.Airplane:
                    if (string.IsNullOrWhiteSpace(_txt1.Text))
                        error = "Введите модель самолета";
                    else if (!int.TryParse(_txtNum1.Text.Trim(), out int capacity) || capacity <= 0)
                        error = "Вместимость самолета должна быть больше 0";
                    break;

                case EntityType.Passenger:
                    error = ValidatePersonInputs(requireLicense: false, minAge: 0, maxAge: 120, nonNegativeMetricError: "Неверное количество бонусных миль");
                    break;

                case EntityType.FlightAttendant:
                    error = ValidatePersonInputs(requireLicense: false, minAge: 18, maxAge: 70, nonNegativeMetricError: "Неверный стаж работы");
                    break;

                case EntityType.Pilot:
                    error = ValidatePersonInputs(requireLicense: true, minAge: 18, maxAge: 90, nonNegativeMetricError: "Неверный налет часов");
                    break;

                case EntityType.Route:
                    string routeNumber = _txt1.Text.Trim();
                    if (string.IsNullOrWhiteSpace(routeNumber))
                        error = "Введите номер маршрута";
                    else if (_existingRouteNumbers.Contains(routeNumber))
                        error = "Такой номер маршрута уже существует";
                    else if (!double.TryParse(_txt2.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d) || !double.IsFinite(d) || d <= 0)
                        error = "Введите корректную длительность полета (> 0)";
                    else if (_cmb1.SelectedItem is not Airport depAirport)
                        error = "Выберите аэропорт вылета!";
                    else if (_cmb2.SelectedItem is not Airport arrAirport)
                        error = "Выберите аэропорт прилета!";
                    else if (depAirport.Id == arrAirport.Id || string.Equals(depAirport.Code, arrAirport.Code, StringComparison.OrdinalIgnoreCase))
                        error = "Аэропорт вылета и аэропорт прилета не могут совпадать";
                    break;

                case EntityType.Flight:
                    if (!TryParseFlightDateTime(out _))
                        error = "Введите корректную дату (ГГГГ-ММ-ДД) и время (ЧЧ:ММ)";
                    else if (_cmb1.SelectedIndex < 0 && _cmb1.SelectedItem == null)
                        error = "Выберите маршрут";
                    break;
            }

            if (string.IsNullOrEmpty(error))
            {
                _lblValidationStatus.Text = "Все поля заполнены корректно";
                _lblValidationStatus.ForeColor = Color.FromArgb(40, 140, 60);
                _btnSave.Enabled = true;
                _btnSave.BackColor = Color.FromArgb(60, 150, 80);
            }
            else
            {
                _lblValidationStatus.Text = error;
                _lblValidationStatus.ForeColor = Color.Crimson;
                _btnSave.Enabled = false;
                _btnSave.BackColor = Color.Gray;
            }
        }

        // Проверка общих полей для сущностей, наследуемых от Person
        private string ValidatePersonInputs(bool requireLicense, int minAge, int maxAge, string nonNegativeMetricError)
        {
            string firstName = _txt1.Text.Trim();
            string lastName = _txt2.Text.Trim();

            if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
                return "Заполните имя и фамилию";

            if (firstName.Length < 2 || lastName.Length < 2)
                return "Имя и фамилия должны содержать минимум 2 буквы!";

            if (!Person.IsValidPersonName(firstName) || !Person.IsValidPersonName(lastName))
                return "Имя и фамилия могут содержать только буквы кириллицы или латиницы!";

            if (!int.TryParse(_txtAge.Text.Trim(), out int age) || age < minAge || age > maxAge)
                return "Неверный возраст";

            if (string.IsNullOrWhiteSpace(_txt3.Text) || _txt3.Text.Trim().Length != 11)
                return "Введите паспорт в формате: XXXX XXXXXX";

            if (!int.TryParse(_txtNum2.Text.Trim(), out int metricValue) || metricValue < 0)
                return nonNegativeMetricError;

            if (requireLicense && (!int.TryParse(_txt4.Text, out int lic) || lic < 100000 || lic > 999999))
                return "Лицензия пилота должна состоять ровно из 6 цифр!";

            return string.Empty;
        }

        // Загрузка данных существующей записи из базы данных при редактировании
        private void LoadExistingData(int id)
        {
            switch (_entityType)
            {
                case EntityType.Airport:
                    var ap = AirportCrudManager.GetById(id);
                    if (ap != null)
                    {
                        _txt1.Text = ap.Name; _txt2.Text = ap.Code; _txt3.Text = ap.City; _txt4.Text = ap.Country;
                        if (_isReadOnly) PopulateAirportReadOnlyTables(ap.Id);
                    }
                    break;
                case EntityType.Airplane:
                    var pl = AirplaneCrudManager.GetById(id);
                    if (pl != null)
                    {
                        _txt1.Text = pl.Model; _txtNum1.Text = pl.Capacity.ToString();
                        if (_isReadOnly) PopulateAirplaneReadOnlyTable(pl.Id);
                    }
                    break;
                case EntityType.Passenger:
                    var ps = PassengerCrudManager.GetById(id);
                    if (ps != null) { _txt1.Text = ps.FirstName; _txt2.Text = ps.LastName; _txtAge.Text = ps.Age.ToString(); _txt3.Text = ps.Passport; _txtNum2.Text = ps.Bonus.ToString(); }
                    break;
                case EntityType.Pilot:
                    var pi = PilotCrudManager.GetById(id);
                    if (pi != null) { _txt1.Text = pi.FirstName; _txt2.Text = pi.LastName; _txtAge.Text = pi.Age.ToString(); _txt3.Text = pi.Passport; _txtNum2.Text = pi.FlightHours.ToString(); _txt4.Text = pi.LicenseNumber.ToString(); _num3.Value = pi.Rang; }
                    break;
                case EntityType.FlightAttendant:
                    var fa = FlightAttendantCrudManager.GetById(id);
                    if (fa != null) { _txt1.Text = fa.FirstName; _txt2.Text = fa.LastName; _txtAge.Text = fa.Age.ToString(); _txt3.Text = fa.Passport; _txtNum2.Text = fa.Service.ToString(); _txt4.Text = string.Join(", ", fa.Languages); }
                    break;
                case EntityType.Route:
                    var rt = RouteCrudManager.GetById(id);
                    if (rt != null)
                    {
                        _txt1.Text = rt.RouteNumber;
                        _txt2.Text = rt.FlightDurationHours.ToString(CultureInfo.InvariantCulture);
                        SelectComboById(_cmb1, rt.DepartureAirport.Id);
                        SelectComboById(_cmb2, rt.ArrivalAirport.Id);
                        if (_isReadOnly) PopulateRouteReadOnlyTable(rt.Id);
                    }
                    break;
                case EntityType.Flight:
                    var fl = FlightCrudManager.GetById(id);
                    if (fl != null)
                    {
                        SetFlightDateTime(fl.FlightDate);
                        SelectComboById(_cmb1, fl.Route.Id);
                        if (_isReadOnly)
                        {
                            _txt1.Text = fl.Route.DepartureAirport.ToString();
                            _txt2.Text = fl.Route.ArrivalAirport.ToString();
                            _txt3.Text = fl.Route.FlightDurationHours.ToString(CultureInfo.InvariantCulture);
                            if (fl.Airplane != null)
                            {
                                SelectComboById(_cmb2, fl.Airplane.Id);
                            }
                            else
                            {
                                _cmb2.DataSource = null;
                                _cmb2.Items.Clear();
                                _cmb2.Items.Add("Не назначен");
                                _cmb2.SelectedIndex = 0;
                            }
                            PopulateFlightReadOnlyTables(fl);
                        }
                        else
                        {
                            _chkAssignPlane.Checked = fl.Airplane != null;
                            if (fl.Airplane != null) SelectComboById(_cmb2, fl.Airplane.Id);
                            _selectedPilotIds = fl.Pilots.Select(x => x.Id).ToList();
                            _selectedAttendantIds = fl.FlightAttendants.Select(x => x.Id).ToList();
                            _selectedPassengerIds = fl.Passengers.Select(x => x.Id).ToList();
                            UpdatePersonnelButtons();
                        }
                    }
                    break;
            }
        }

        // Поиск и выбор элемента выпадающего списка по первичному ключу ID
        private void SelectComboById(ComboBox cmb, int id)
        {
            if (cmb.Items.Count == 0 && cmb.DataSource != null)
            {
                cmb.BindingContext = new BindingContext();
            }

            void ApplySelection(object? sender, EventArgs e)
            {
                int index = FindComboIndexById(cmb, id);
                if (index >= 0)
                {
                    cmb.SelectedIndex = index;
                }
            }

            ApplySelection(null, EventArgs.Empty);

            // Гарантируем сохранение выбора после создания дескриптора окна и привязки данных
            void OnFormLoaded(object? sender, EventArgs e)
            {
                this.Load -= OnFormLoaded;
                ApplySelection(sender, e);
            }

            this.Load += OnFormLoaded;
        }

        private static int FindComboIndexById(ComboBox cmb, int id)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                var prop = cmb.Items[i]?.GetType().GetProperty("Id");
                if (prop != null && Convert.ToInt32(prop.GetValue(cmb.Items[i])) == id)
                {
                    return i;
                }
            }
            return -1;
        }

        // Сохранение изменений в базу данных с валидацией бизнес-правил
        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                // Идентификатор записи: извлекаем ID для редактирования либо 0 для новой записи
                int id = _editId ?? 0;

                switch (_entityType)
                {
                    case EntityType.Airport:
                        // Создание объекта аэропорта из текстовых полей
                        var airport = _editId.HasValue
                            ? new Airport(id, _txt1.Text.Trim(), _txt2.Text.Trim(), _txt3.Text.Trim(), _txt4.Text.Trim())
                            : new Airport(_txt1.Text.Trim(), _txt2.Text.Trim(), _txt3.Text.Trim(), _txt4.Text.Trim());

                        // Вызов метода обновления или добавления в таблице airports
                        if (_editId.HasValue) AirportCrudManager.Update(airport);
                        else AirportCrudManager.Add(airport);
                        break;

                    case EntityType.Airplane:
                        // Создание объекта самолета с моделью и вместимостью
                        int capacity = int.Parse(_txtNum1.Text.Trim());
                        var plane = _editId.HasValue
                            ? new Airplane(id, _txt1.Text.Trim(), capacity)
                            : new Airplane(_txt1.Text.Trim(), capacity);

                        // Сохранение самолета в таблице airplanes
                        if (_editId.HasValue) AirplaneCrudManager.Update(plane);
                        else AirplaneCrudManager.Add(plane);
                        break;

                    case EntityType.Passenger:
                        // Создание объекта пассажира с возрастом, паспортом и бонусными милями
                        int passengerAge = int.Parse(_txtAge.Text.Trim());
                        int bonus = int.Parse(_txtNum2.Text.Trim());
                        var pass = _editId.HasValue
                            ? new Passenger(id, _txt1.Text.Trim(), _txt2.Text.Trim(), passengerAge, _txt3.Text.Trim(), bonus)
                            : new Passenger(_txt1.Text.Trim(), _txt2.Text.Trim(), passengerAge, _txt3.Text.Trim(), bonus);

                        // Сохранение пассажира в таблице passengers
                        if (_editId.HasValue) PassengerCrudManager.Update(pass);
                        else PassengerCrudManager.Add(pass);
                        break;

                    case EntityType.Pilot:
                        // Парсинг возраста, налета часов и 6-значного номера летной лицензии
                        int pilotAge = int.Parse(_txtAge.Text.Trim());
                        int flightHours = int.Parse(_txtNum2.Text.Trim());
                        int lic = int.Parse(_txt4.Text.Trim());
                        var pilot = _editId.HasValue
                            ? new Pilot(id, _txt1.Text.Trim(), _txt2.Text.Trim(), pilotAge, _txt3.Text.Trim(), flightHours, lic, (int)_num3.Value)
                            : new Pilot(_txt1.Text.Trim(), _txt2.Text.Trim(), pilotAge, _txt3.Text.Trim(), flightHours, lic, (int)_num3.Value);

                        // Сохранение пилота в таблице pilots
                        if (_editId.HasValue) PilotCrudManager.Update(pilot);
                        else PilotCrudManager.Add(pilot);
                        break;

                    case EntityType.FlightAttendant:
                        // Парсинг возраста, стажа работы и разделение строки языков по запятым
                        int attendantAge = int.Parse(_txtAge.Text.Trim());
                        int service = int.Parse(_txtNum2.Text.Trim());
                        var langs = _txt4.Text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
                        var att = _editId.HasValue
                            ? new FlightAttendant(id, _txt1.Text.Trim(), _txt2.Text.Trim(), attendantAge, _txt3.Text.Trim(), service, langs)
                            : new FlightAttendant(_txt1.Text.Trim(), _txt2.Text.Trim(), attendantAge, _txt3.Text.Trim(), service, langs);

                        // Сохранение бортпроводника в таблице flight_attendants
                        if (_editId.HasValue) FlightAttendantCrudManager.Update(att);
                        else FlightAttendantCrudManager.Add(att);
                        break;

                    case EntityType.Route:
                        // Парсинг длительности перелета в часах с поддержкой точки и запятой
                        double dur = double.Parse(_txt2.Text.Replace(',', '.'), CultureInfo.InvariantCulture);
                        var dep = (Airport)_cmb1.SelectedItem!;
                        var arr = (Airport)_cmb2.SelectedItem!;

                        // Проверка совпадения аэропортов вылета и прилета
                        if (dep.Id == arr.Id)
                        {
                            throw new InvalidRouteException(dep.Name, arr.Name);
                        }

                        var route = _editId.HasValue
                            ? new Route(id, _txt1.Text.Trim(), dur, dep, arr)
                            : new Route(_txt1.Text.Trim(), dur, dep, arr);

                        // Сохранение маршрута в таблице routes
                        if (_editId.HasValue) RouteCrudManager.Update(route);
                        else RouteCrudManager.Add(route);
                        break;

                    case EntityType.Flight:
                        // Получение выбранного маршрута и назначенного самолета
                        var rt = (Route)_cmb1.SelectedItem!;
                        var pln = _chkAssignPlane.Checked ? (Airplane?)_cmb2.SelectedItem : null;

                        // Загрузка полных объектов выбранных пассажиров из базы данных по их ID
                        var passList = _selectedPassengerIds
                            .Select(x => PassengerCrudManager.GetById(x))
                            .Where(x => x != null)
                            .Cast<Passenger>()
                            .ToList();

                        // Проверка ограничения вместимости самолета
                        if (pln != null && passList.Count > pln.Capacity)
                        {
                            throw new FlightCapacityExceededException(pln.Capacity, passList.Count);
                        }

                        DateTime flightDate = TryParseFlightDateTime(out var parsedDt) ? parsedDt : DateTime.Now;
                        var flight = _editId.HasValue
                            ? new Flight(id, flightDate, rt, pln, passList)
                            : new Flight(flightDate, rt, pln, passList);

                        // Сохранение рейса и связывание внешних ключей экипажа в связующих таблицах
                        if (_editId.HasValue) FlightCrudManager.Update(flight, _selectedPilotIds, _selectedAttendantIds);
                        else FlightCrudManager.Add(flight, _selectedPilotIds, _selectedAttendantIds);
                        break;
                }

                // Успешное закрытие модального окна с кодом OK
                this.DialogResult = DialogResult.OK;
            }
            catch (FlightCapacityExceededException ex)
            {
                MessageBox.Show(ex.Message, "Превышение вместимости", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidRouteException ex)
            {
                MessageBox.Show(ex.Message, "Некорректный маршрут", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (MySql.Data.MySqlClient.MySqlException ex)
            {
                MessageBox.Show($"Ошибка базы данных ({ex.Number}): {ex.Message}", "Ошибка СУБД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Непредвиденная ошибка: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Определение необходимости расширенной панели таблиц в режиме просмотра
        private static bool HasRichDetailsView(EntityType entityType) =>
            entityType == EntityType.Flight ||
            entityType == EntityType.Airplane ||
            entityType == EntityType.Airport ||
            entityType == EntityType.Route;

        // Получение отображаемого названия сущности для заголовка формы
        private static string GetEntityTitle(EntityType entityType) => entityType switch
        {
            EntityType.Airport => "Аэропорт",
            EntityType.Airplane => "Самолет",
            EntityType.Passenger => "Пассажир",
            EntityType.Pilot => "Пилот",
            EntityType.FlightAttendant => "Стюардесса",
            EntityType.Route => "Маршрут",
            EntityType.Flight => "Рейс",
            _ => entityType.ToString()
        };

        // Блокировка всех полей ввода при открытии формы в режиме просмотра
        private void ApplyReadOnlyState()
        {
            foreach (var txt in new[] { _txt1, _txt2, _txt3, _txt4, _txtAge, _txtNum1, _txtNum2, _txtFlightDate, _txtFlightTime })
            {
                txt.ReadOnly = true;
                txt.BackColor = Color.White;
            }

            _num3.ReadOnly = true;
            _num3.Increment = 0;
            _num3.Enabled = false;

            _cmb1.Enabled = false;
            _cmb2.Enabled = false;
            _chkAssignPlane.Enabled = false;
            if (_btnPickDate != null) _btnPickDate.Enabled = false;
            if (_btnPickTime != null) _btnPickTime.Enabled = false;
        }

        // Создание составного поля выбора даты и времени вылета с плоской рамкой
        private Panel BuildFlightDateTimePicker(DateTime initialValue)
        {
            var container = new Panel { Width = 250, Height = 30, BackColor = Color.Transparent };

            var dateBox = CreatePickerBox(0, 144, _txtFlightDate, DrawCalendarIcon, OnPickDateClick, out _btnPickDate);
            var timeBox = CreatePickerBox(152, 98, _txtFlightTime, DrawClockIcon, OnPickTimeClick, out _btnPickTime);

            container.Controls.Add(dateBox);
            container.Controls.Add(timeBox);

            SetFlightDateTime(initialValue);
            return container;
        }

        // Создание обрамленного поля с текстовым вводом и кнопкой выпадающего пикера
        private Panel CreatePickerBox(int x, int width, TextBox input, PaintEventHandler iconPainter, EventHandler onButtonClick, out Button pickerButton)
        {
            var box = new Panel
            {
                Location = new Point(x, 0),
                Size = new Size(width, 30),
                BackColor = Color.White
            };
            box.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(180, 180, 180));
                e.Graphics.DrawRectangle(pen, 0, 0, box.Width - 1, box.Height - 1);
            };

            var btn = new Button
            {
                Dock = DockStyle.Right,
                Width = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 246, 248),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(230, 236, 244);
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(212, 224, 238);
            btn.Paint += iconPainter;
            btn.Click += onButtonClick;

            input.Location = new Point(8, 6);
            input.Width = width - 38;
            input.BackColor = Color.White;

            box.Controls.Add(input);
            box.Controls.Add(btn);
            pickerButton = btn;
            return box;
        }

        private void SetFlightDateTime(DateTime value)
        {
            _txtFlightDate.Text = value.ToString("yyyy-MM-dd");
            _txtFlightTime.Text = value.ToString("HH:mm");
        }

        private bool TryParseFlightDateTime(out DateTime result)
        {
            result = DateTime.Now;
            if (!DateTime.TryParseExact(_txtFlightDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var datePart))
                return false;

            if (!TimeSpan.TryParseExact(_txtFlightTime.Text.Trim(), new[] { @"hh\:mm", @"h\:mm" }, CultureInfo.InvariantCulture, out var timePart))
                return false;

            result = datePart.Date.Add(timePart);
            return true;
        }

        // Открытие выпадающего календаря без обрезаемой подписи и яркой системной рамки
        private void OnPickDateClick(object? sender, EventArgs e)
        {
            var dropDown = new ToolStripDropDown { Padding = new Padding(4), BackColor = Color.White };

            var currentDate = DateTime.TryParseExact(_txtFlightDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d : DateTime.Today;

            var calendar = new MonthCalendar
            {
                MaxSelectionCount = 1,
                ShowToday = false,
                ShowTodayCircle = true,
                Font = new Font("Segoe UI", 9.5F),
                SelectionStart = currentDate,
                Location = new Point(0, 0)
            };
            calendar.CreateControl();
            Size monthSize = calendar.SingleMonthSize;

            var btnToday = new Button
            {
                Text = $"Сегодня ({DateTime.Today:dd.MM.yyyy})",
                Dock = DockStyle.Bottom,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                BackColor = Color.FromArgb(240, 244, 249),
                ForeColor = Color.FromArgb(40, 65, 100),
                Cursor = Cursors.Hand
            };
            btnToday.FlatAppearance.BorderSize = 0;

            var panel = new Panel
            {
                Size = new Size(monthSize.Width, monthSize.Height + btnToday.Height + 4),
                BackColor = Color.White
            };
            panel.Controls.Add(calendar);
            panel.Controls.Add(btnToday);

            calendar.DateSelected += (s, args) =>
            {
                _txtFlightDate.Text = args.Start.ToString("yyyy-MM-dd");
                dropDown.Close();
            };
            btnToday.Click += (s, args) =>
            {
                _txtFlightDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
                dropDown.Close();
            };

            dropDown.Items.Add(new ToolStripControlHost(panel) { Margin = Padding.Empty, Padding = Padding.Empty });
            dropDown.Show(_btnPickDate.Parent!, new Point(0, _btnPickDate.Parent!.Height + 2));
        }

        // Открытие выпадающей панели выбора часов и минут
        private void OnPickTimeClick(object? sender, EventArgs e)
        {
            var dropDown = new ToolStripDropDown { Padding = new Padding(6), BackColor = Color.White };

            TimeSpan.TryParseExact(_txtFlightTime.Text.Trim(), new[] { @"hh\:mm", @"h\:mm" }, CultureInfo.InvariantCulture, out var currentTime);
            int selHour = currentTime.Hours;
            int selMinute = currentTime.Minutes;

            var hostPanel = new Panel { Size = new Size(164, 232), BackColor = Color.White };

            var lblHeader = new Label
            {
                Text = "Часы        Минуты",
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 65),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lstHours = CreateTimeColumnList(24, selHour);
            lstHours.Location = new Point(4, 28);

            var lstMinutes = CreateTimeColumnList(60, selMinute);
            lstMinutes.Location = new Point(84, 28);

            void UpdateTimeFromLists()
            {
                int h = lstHours.SelectedIndex >= 0 ? lstHours.SelectedIndex : 0;
                int m = lstMinutes.SelectedIndex >= 0 ? lstMinutes.SelectedIndex : 0;
                _txtFlightTime.Text = $"{h:00}:{m:00}";
            }

            lstHours.SelectedIndexChanged += (s, args) => UpdateTimeFromLists();
            lstMinutes.SelectedIndexChanged += (s, args) => UpdateTimeFromLists();
            lstMinutes.DoubleClick += (s, args) => dropDown.Close();

            var pnlFooter = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 32,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(2, 2, 2, 0)
            };

            var btnOk = CreatePopupFooterButton("ОК", Color.FromArgb(60, 150, 80), Color.White, 54);
            btnOk.Click += (s, args) => dropDown.Close();

            var btnNow = CreatePopupFooterButton("Сейчас", Color.FromArgb(238, 242, 247), Color.FromArgb(40, 65, 100), 74);
            btnNow.Click += (s, args) =>
            {
                var now = DateTime.Now;
                lstHours.SelectedIndex = now.Hour;
                lstMinutes.SelectedIndex = now.Minute;
                UpdateTimeFromLists();
                dropDown.Close();
            };

            pnlFooter.Controls.AddRange(new Control[] { btnOk, btnNow });
            hostPanel.Controls.AddRange(new Control[] { lstHours, lstMinutes, lblHeader, pnlFooter });

            dropDown.Items.Add(new ToolStripControlHost(hostPanel) { Margin = Padding.Empty, Padding = Padding.Empty });
            var parentBox = _btnPickTime.Parent!;
            dropDown.Show(parentBox, new Point(parentBox.Width - dropDown.PreferredSize.Width, parentBox.Height + 2));
        }

        private static ListBox CreateTimeColumnList(int count, int selectedIndex)
        {
            var list = new ListBox
            {
                Size = new Size(74, 166),
                Font = new Font("Segoe UI", 10F),
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 24
            };
            for (int i = 0; i < count; i++) list.Items.Add($"{i:00}");
            list.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                using var bg = new SolidBrush(selected ? Color.FromArgb(224, 235, 248) : Color.White);
                e.Graphics.FillRectangle(bg, e.Bounds);

                string text = list.Items[e.Index]?.ToString() ?? "";
                using var fg = new SolidBrush(selected ? Color.FromArgb(25, 65, 125) : Color.FromArgb(35, 35, 35));
                using var font = new Font("Segoe UI", 10F, selected ? FontStyle.Bold : FontStyle.Regular);
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                e.Graphics.DrawString(text, font, fg, e.Bounds, sf);
            };
            list.SelectedIndex = Math.Clamp(selectedIndex, 0, count - 1);
            list.TopIndex = Math.Max(0, selectedIndex - 2);
            return list;
        }

        private static Button CreatePopupFooterButton(string text, Color backColor, Color foreColor, int width)
        {
            var btn = new Button
            {
                Text = text,
                Size = new Size(width, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                BackColor = backColor,
                ForeColor = foreColor,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private static void DrawCalendarIcon(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(75, 85, 95), 1.4F);
            e.Graphics.DrawRectangle(pen, 7, 8, 13, 12);
            e.Graphics.DrawLine(pen, 7, 12, 20, 12);
            e.Graphics.DrawLine(pen, 10, 6, 10, 9);
            e.Graphics.DrawLine(pen, 17, 6, 17, 9);
        }

        private static void DrawClockIcon(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.FromArgb(75, 85, 95), 1.5F);
            e.Graphics.DrawEllipse(pen, 7, 7, 13, 13);
            e.Graphics.DrawLine(pen, 13.5F, 13.5F, 13.5F, 9.5F);
            e.Graphics.DrawLine(pen, 13.5F, 13.5F, 16.5F, 15F);
        }

        // Построение нижней области со связанными таблицами для режима просмотра
        private void BuildReadOnlyDetailsPanel()
        {
            _readOnlyDetailsPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 4, 20, 12),
                BackColor = Color.FromArgb(245, 245, 245)
            };

            bool hasTwoSections = _entityType == EntityType.Flight || _entityType == EntityType.Airport;
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = hasTwoSections ? 2 : 1
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            if (hasTwoSections)
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

                (_lblPrimarySection, _gridPrimaryDetails) = CreateSectionPanel(layout, 0);
                (_lblSecondarySection, _gridSecondaryDetails) = CreateSectionPanel(layout, 1);
            }
            else
            {
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
                (_lblPrimarySection, _gridPrimaryDetails) = CreateSectionPanel(layout, 0);
            }

            _readOnlyDetailsPanel.Controls.Add(layout);
        }

        // Создание секции с заголовком и таблицей внутри макета просмотра
        private static (Label Title, DataGridView Grid) CreateSectionPanel(TableLayoutPanel parent, int rowIndex)
        {
            var section = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 4, 0, 4)
            };

            var lbl = new Label
            {
                Dock = DockStyle.Top,
                Height = 24,
                Font = new Font("Arial", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 40),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 30,
                RowTemplate = { Height = 26 }
            };
            UiStyleHelper.EnableDoubleBuffering(grid);

            section.Controls.Add(grid);
            section.Controls.Add(lbl);
            parent.Controls.Add(section, 0, rowIndex);

            return (lbl, grid);
        }

        // Настройка колонок таблицы для режима просмотра
        private static void ConfigureColumns(DataGridView grid, params (string Name, string Header, int Width, bool Fill)[] columns)
        {
            grid.Columns.Clear();
            foreach (var col in columns)
            {
                var dgvCol = new DataGridViewTextBoxColumn
                {
                    Name = col.Name,
                    HeaderText = col.Header,
                    ReadOnly = true,
                    AutoSizeMode = col.Fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None
                };
                if (!col.Fill)
                {
                    dgvCol.Width = col.Width;
                }
                grid.Columns.Add(dgvCol);
            }
        }

        // Заполнение таблиц экипажа и пассажиров выбранного рейса
        private void PopulateFlightReadOnlyTables(Flight flight)
        {
            if (_gridPrimaryDetails == null || _gridSecondaryDetails == null) return;

            var crew = new List<(string Role, string FullName, int Age, string Passport, string Details)>();
            foreach (var p in flight.Pilots)
            {
                crew.Add(("Пилот", $"{p.LastName} {p.FirstName}", p.Age, p.Passport,
                    $"Ранг: {p.Rang}, Налёт: {p.FlightHours} ч, Лицензия: {p.LicenseNumber}"));
            }
            foreach (var a in flight.FlightAttendants)
            {
                string langs = a.Languages.Count > 0 ? $", Языки: {string.Join(", ", a.Languages)}" : "";
                crew.Add(("Стюардесса", $"{a.LastName} {a.FirstName}", a.Age, a.Passport,
                    $"Стаж: {a.Service} лет{langs}"));
            }

            _lblPrimarySection!.Text = $"Экипаж рейса (пилотов: {flight.Pilots.Count}, стюардесс: {flight.FlightAttendants.Count}):";
            ConfigureColumns(_gridPrimaryDetails,
                ("Role", "Должность", 110, false),
                ("FullName", "ФИО", 190, false),
                ("Age", "Возраст", 70, false),
                ("Passport", "Паспорт", 110, false),
                ("Details", "Сведения", 100, true));

            _gridPrimaryDetails.Rows.Clear();
            foreach (var member in crew)
            {
                _gridPrimaryDetails.Rows.Add(member.Role, member.FullName, member.Age, member.Passport, member.Details);
            }

            _lblSecondarySection!.Text = $"Пассажиры рейса (всего: {flight.Passengers.Count}):";
            ConfigureColumns(_gridSecondaryDetails,
                ("Id", "ID", 55, false),
                ("FullName", "ФИО", 220, true),
                ("Age", "Возраст", 80, false),
                ("Passport", "Паспорт", 130, false),
                ("Bonus", "Бонусы (миль)", 120, false));

            _gridSecondaryDetails.Rows.Clear();
            foreach (var pass in flight.Passengers)
            {
                _gridSecondaryDetails.Rows.Add(pass.Id, $"{pass.LastName} {pass.FirstName}", pass.Age, pass.Passport, pass.Bonus);
            }
        }

        // Заполнение таблицы экипажей, назначенных на выбранный самолет по рейсам
        private void PopulateAirplaneReadOnlyTable(int airplaneId)
        {
            if (_gridPrimaryDetails == null) return;

            var flights = FlightCrudManager.GetAll()
                .Where(f => f.Airplane != null && f.Airplane.Id == airplaneId)
                .OrderBy(f => f.FlightDate)
                .ToList();

            ConfigureColumns(_gridPrimaryDetails,
                ("Role", "Должность", 105, false),
                ("FullName", "ФИО", 170, false),
                ("Flight", "Рейс и маршрут", 190, false),
                ("Date", "Дата вылета", 125, false),
                ("Details", "Сведения", 100, true));

            _gridPrimaryDetails.Rows.Clear();
            int crewCount = 0;

            foreach (var f in flights)
            {
                string routeText = f.Route?.ToString() ?? $"Рейс #{f.Id}";
                string dateText = f.FlightDate.ToString("dd.MM.yyyy HH:mm");

                foreach (var p in f.Pilots)
                {
                    _gridPrimaryDetails.Rows.Add("Пилот", $"{p.LastName} {p.FirstName}", routeText, dateText,
                        $"Ранг: {p.Rang}, Налёт: {p.FlightHours} ч, Лицензия: {p.LicenseNumber}");
                    crewCount++;
                }

                foreach (var a in f.FlightAttendants)
                {
                    _gridPrimaryDetails.Rows.Add("Стюардесса", $"{a.LastName} {a.FirstName}", routeText, dateText,
                        $"Стаж: {a.Service} лет");
                    crewCount++;
                }
            }

            _lblPrimarySection!.Text = $"Назначенные пилоты и стюардессы (назначений: {crewCount}, рейсов самолета: {flights.Count}):";
        }

        // Заполнение таблиц вылетающих и прибывающих маршрутов для выбранного аэропорта
        private void PopulateAirportReadOnlyTables(int airportId)
        {
            if (_gridPrimaryDetails == null || _gridSecondaryDetails == null) return;

            var allRoutes = RouteCrudManager.GetAll();
            var departing = allRoutes.Where(r => r.DepartureAirport.Id == airportId).ToList();
            var arriving = allRoutes.Where(r => r.ArrivalAirport.Id == airportId).ToList();

            _lblPrimarySection!.Text = $"Маршруты, отправляющиеся из этого аэропорта ({departing.Count}):";
            ConfigureColumns(_gridPrimaryDetails,
                ("Id", "ID", 55, false),
                ("Number", "Номер маршрута", 140, false),
                ("Target", "Аэропорт прилета", 240, true),
                ("Duration", "Длительность (ч)", 130, false));

            _gridPrimaryDetails.Rows.Clear();
            foreach (var r in departing)
            {
                _gridPrimaryDetails.Rows.Add(r.Id, r.RouteNumber, r.ArrivalAirport.ToString(), r.FlightDurationHours);
            }

            _lblSecondarySection!.Text = $"Маршруты, прибывающие в этот аэропорт ({arriving.Count}):";
            ConfigureColumns(_gridSecondaryDetails,
                ("Id", "ID", 55, false),
                ("Number", "Номер маршрута", 140, false),
                ("Source", "Аэропорт вылета", 240, true),
                ("Duration", "Длительность (ч)", 130, false));

            _gridSecondaryDetails.Rows.Clear();
            foreach (var r in arriving)
            {
                _gridSecondaryDetails.Rows.Add(r.Id, r.RouteNumber, r.DepartureAirport.ToString(), r.FlightDurationHours);
            }
        }

        // Заполнение таблицы рейсов и назначенных самолетов для выбранного маршрута
        private void PopulateRouteReadOnlyTable(int routeId)
        {
            if (_gridPrimaryDetails == null) return;

            var flights = FlightCrudManager.GetAll()
                .Where(f => f.Route != null && f.Route.Id == routeId)
                .OrderBy(f => f.FlightDate)
                .ToList();

            _lblPrimarySection!.Text = $"Рейсы и назначенные самолеты по маршруту (всего рейсов: {flights.Count}):";
            ConfigureColumns(_gridPrimaryDetails,
                ("Id", "ID рейса", 75, false),
                ("Date", "Дата и время", 140, false),
                ("Airplane", "Назначенный самолет", 240, true),
                ("Crew", "Экипаж", 110, false),
                ("Passengers", "Пассажиров", 110, false));

            _gridPrimaryDetails.Rows.Clear();
            foreach (var f in flights)
            {
                string planeText = f.Airplane != null ? f.Airplane.ToString() : "Не назначен";
                string crewText = $"{f.Pilots.Count} п. / {f.FlightAttendants.Count} бп.";
                _gridPrimaryDetails.Rows.Add(f.Id, f.FlightDate.ToString("dd.MM.yyyy HH:mm"), planeText, crewText, f.Passengers.Count);
            }
        }
    }
}
