using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using AirplaneManager.Managers;
using AirplaneManager.Managers.Crud;
using AirplaneManager.Reports;
using AirplaneManager.UI;
using AirplaneManager.XmlManager;
using log4net;
using log4net.Core;
using log4net.Repository.Hierarchy;
using MySql.Data.MySqlClient;

namespace AirplaneManager
{
    // Наследование от Form и вся логика работы
    public partial class MainForm : Form
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(MainForm));

        private Button? _currentActiveButton = null;
        private EntityType _currentEntity = EntityType.Route;
        private List<object> _currentDataList = new List<object>();
        private string _currentSortColumn = "Id";
        private bool _isSortAscending = true;

        // Конструктор главной формы
        public MainForm()
        {
            this.DoubleBuffered = true;
            BuildUiElements();
            log.Debug("Инициализация компонентов MainForm завершена");
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            log.Info("Открытие главной экранной формы MainForm");
        }

        // Метод, вызываемый кнопкой настроек из MainForm.Layout.cs
        private void OpenSettingsDialog()
        {
            log.Info("Открытие окна настроек логирования");

            var hierarchy = (Hierarchy)LogManager.GetRepository();

            using (var settingsForm = new Form())
            {
                settingsForm.Text = "Настройки логирования";
                settingsForm.Size = new Size(380, 200);
                settingsForm.StartPosition = FormStartPosition.CenterParent;
                settingsForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                settingsForm.MaximizeBox = false;
                settingsForm.MinimizeBox = false;

                var lblLevel = new Label { Text = "Уровень логирования:", Location = new Point(20, 25), AutoSize = true };
                var cmbLevel = new ComboBox
                {
                    Location = new Point(170, 22),
                    Width = 170,
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                cmbLevel.Items.AddRange(new object[] { "DEBUG", "INFO", "WARN", "ERROR", "FATAL" });
                cmbLevel.SelectedItem = hierarchy.Root.Level?.Name ?? "DEBUG";

                var btnApply = new Button { Text = "Применить", Location = new Point(20, 75), Width = 140, Height = 32 };
                var btnOpenLog = new Button { Text = "Открыть файл логов", Location = new Point(180, 75), Width = 160, Height = 32 };

                btnApply.Click += (s, e) =>
                {
                    string selected = cmbLevel.SelectedItem?.ToString() ?? "DEBUG";
                    hierarchy.Root.Level = hierarchy.LevelMap[selected];
                    hierarchy.RaiseConfigurationChanged(EventArgs.Empty);

                    log.Info($"Уровень логирования изменен пользователем на: {selected}");
                    MessageBox.Show($"Уровень логирования изменен на {selected}", "Настройки", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                btnOpenLog.Click += (s, e) =>
                {
                    string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "myproject.log");
                    log.Info($"Запрошено открытие файла логов: {logPath}");

                    if (File.Exists(logPath))
                    {
                        Process.Start(new ProcessStartInfo(logPath) { UseShellExecute = true });
                    }
                    else
                    {
                        log.Warn($"Файл логов пока не создан по пути: {logPath}");
                        MessageBox.Show("Файл логов еще не создан.", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };

                settingsForm.Controls.AddRange(new Control[] { lblLevel, cmbLevel, btnApply, btnOpenLog });
                settingsForm.ShowDialog(this);
            }
        }

        // Обработчик загрузки формы
        private async void MainForm_Load(object? sender, EventArgs e)
        {
            await RunStartupSequence();
        }

        // Запуск заставки и асинхронная проверка связи с базой данных
        private async Task RunStartupSequence()
        {
            ShowView(AppView.Splash);

            var dbTask = Task.Run(() => DatabaseHelper.TestConnection());

            string[] dots = { "Загрузка.", "Загрузка..", "Загрузка..." };
            for (int i = 0; i < 5; i++)
            {
                lblLoadingDots.Text = dots[i % 3];
                await Task.Delay(500);
            }

            bool isConnected = await dbTask;

            if (isConnected)
            {
                ShowView(AppView.Success);
                await Task.Delay(1500);
                ShowView(AppView.Dashboard);
                OnSidebarButtonClick(btnFlights, EntityType.Flight);
            }
            else
            {
                ShowView(AppView.DbError);
            }
        }

        // Переключение отображаемого экрана (заставка, ошибка, успех, дашборд)
        private void ShowView(AppView view)
        {
            this.SuspendLayout();
            pnlSplash.Visible = (view == AppView.Splash);
            pnlDbError.Visible = (view == AppView.DbError);
            pnlSuccess.Visible = (view == AppView.Success);
            pnlDashboard.Visible = (view == AppView.Dashboard);
            this.ResumeLayout();
        }

        private enum AppView { Splash, DbError, Success, Dashboard }

        // Обработка клика по кнопке бокового меню и выбор сущности
        private void OnSidebarButtonClick(Button clickedButton, EntityType entity)
        {
            log.Info($"Выбран раздел: {entity} ({clickedButton.Text})");

            if (_currentActiveButton != null)
            {
                _currentActiveButton.BackColor = UiStyleHelper.SidebarBtnDefault;
                _currentActiveButton.ForeColor = Color.Black;
            }

            _currentActiveButton = clickedButton;
            _currentActiveButton.BackColor = UiStyleHelper.SidebarBtnActive;
            _currentActiveButton.ForeColor = Color.White;

            _currentEntity = entity;

            if (entity != EntityType.Flight)
            {
                OpenTableView(true);
                return;
            }

            this.SuspendLayout();

            pnlEntityTableContainer.Visible = false;
            pnlBottomActions.Visible = false;
            btnBackHeader.Visible = false;
            pnlEntityChoice.Visible = true;

            btnExportXml.Visible = true;
            btnImportXml.Visible = true;

            this.ResumeLayout();

            txtSearch.Visible = false;
        }

        // Открытие табличного режима и загрузка данных
        private void OpenTableView(bool reloadFromDb = true)
        {
            this.SuspendLayout();

            pnlEntityChoice.Visible = false;
            pnlBottomActions.Visible = true;
            pnlEntityTableContainer.Visible = true;
            btnBackHeader.Visible = (_currentEntity == EntityType.Flight);

            _currentSortColumn = "Id";
            _isSortAscending = true;
            txtSearch.Text = "";

            if (reloadFromDb)
            {
                LoadEntityData(_currentEntity);
            }

            ApplyColumnSorting();
            UpdateSearchPlaceholder();
            gridMain.ClearSelection();
            UpdateRowActionButtonsState();

            this.ResumeLayout();

            txtSearch.Visible = true;
        }

        // Включение кнопок действий над строкой только при наличии выделенной записи
        private void UpdateRowActionButtonsState()
        {
            bool hasSelection = gridMain.SelectedRows.Count > 0;
            if (btnViewRow != null) btnViewRow.Enabled = hasSelection;
            if (btnUpdateRow != null) btnUpdateRow.Enabled = hasSelection;
            if (btnDeleteRow != null) btnDeleteRow.Enabled = hasSelection;
        }

        // Загрузка списка сущностей из базы данных
        private void LoadEntityData(EntityType entity)
        {
            try
            {
                _currentDataList = entity switch
                {
                    EntityType.Passenger => PassengerCrudManager.GetAll().Cast<object>().ToList(),
                    EntityType.Pilot => PilotCrudManager.GetAll().Cast<object>().ToList(),
                    EntityType.FlightAttendant => FlightAttendantCrudManager.GetAll().Cast<object>().ToList(),
                    EntityType.Airplane => AirplaneCrudManager.GetAll().Cast<object>().ToList(),
                    EntityType.Airport => AirportCrudManager.GetAll().Cast<object>().ToList(),
                    EntityType.Route => RouteCrudManager.GetAll().Cast<object>().ToList(),
                    EntityType.Flight => FlightCrudManager.GetAll().Cast<object>().ToList(),
                    _ => new List<object>()
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки таблицы: {ex.Message}", "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Сортировка по нажатию на заголовок столбца таблицы
        private void GridMain_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= gridMain.Columns.Count) return;

            string clickedProp = gridMain.Columns[e.ColumnIndex].DataPropertyName;
            if (string.IsNullOrEmpty(clickedProp))
                clickedProp = gridMain.Columns[e.ColumnIndex].Name;

            if (_currentSortColumn == clickedProp)
            {
                _isSortAscending = !_isSortAscending;
            }
            else
            {
                _currentSortColumn = clickedProp;
                _isSortAscending = true;
            }

            UpdateSearchPlaceholder();
            ApplyColumnSorting();
        }

        // Фокусировка поиска на столбце выбранной ячейки
        public void OnCellClickedColumn(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= gridMain.Columns.Count) return;

            string propName = gridMain.Columns[columnIndex].DataPropertyName;
            if (string.IsNullOrEmpty(propName))
                propName = gridMain.Columns[columnIndex].Name;

            if (_currentSortColumn != propName)
            {
                _currentSortColumn = propName;
                UpdateSearchPlaceholder();
                if (!string.IsNullOrWhiteSpace(txtSearch.Text))
                {
                    ApplyColumnSorting();
                }
            }
        }

        // Обновление подсказки в строке поиска
        private void UpdateSearchPlaceholder()
        {
            if (txtSearch == null) return;

            string headerText = _currentSortColumn;
            if (gridMain.Columns.Contains(_currentSortColumn))
            {
                var col = gridMain.Columns[_currentSortColumn];
                if (col != null) headerText = col.HeaderText;
            }

            txtSearch.PlaceholderText = $"Поиск по столбцу «{headerText}»...";
        }

        // Реактивная фильтрация и сортировка строк таблицы
        private void ApplyColumnSorting()
        {
            // Очистка таблицы при отсутствии записей
            if (_currentDataList.Count == 0)
            {
                gridMain.DataSource = null;
                UpdateRowActionButtonsState();
                return;
            }

            // Получение типа сущности и рефлексивного описания свойства столбца
            Type itemType = _currentDataList[0].GetType();
            PropertyInfo? prop = itemType.GetProperty(_currentSortColumn);

            // Фильтрация списка объектов по тексту в поисковой строке
            IEnumerable<object> filtered = _currentDataList;
            if (txtSearch != null && !string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                string q = txtSearch.Text.Trim().ToLowerInvariant();

                // Фильтрация строго по выбранному столбцу
                if (prop != null)
                {
                    filtered = _currentDataList.Where(item =>
                    {
                        var val = prop.GetValue(item);
                        return val != null && val.ToString()!.ToLowerInvariant().Contains(q);
                    });
                }
                else
                {
                    // Резервный поиск по всем свойствам объекта
                    filtered = _currentDataList.Where(item =>
                        item.GetType().GetProperties().Any(p =>
                            (p.GetValue(item)?.ToString() ?? "").ToLowerInvariant().Contains(q)));
                }
            }

            // Сортировка отфильтрованного списка по возрастанию или убыванию
            IEnumerable<object> sorted = filtered;
            if (prop != null)
            {
                sorted = _isSortAscending
                    ? filtered.OrderBy(x => GetComparableValue(prop.GetValue(x)))
                    : filtered.OrderByDescending(x => GetComparableValue(prop.GetValue(x)));
            }

            // Привязка результирующего списка к компоненту DataGridView
            gridMain.DataSource = sorted.ToList();
            UpdateRowActionButtonsState();

            // Отображение стрелочного маркера направления сортировки в заголовке
            foreach (DataGridViewColumn col in gridMain.Columns)
            {
                col.SortMode = DataGridViewColumnSortMode.Programmatic;
                if (col.DataPropertyName == _currentSortColumn || col.Name == _currentSortColumn)
                {
                    col.HeaderCell.SortGlyphDirection = _isSortAscending ? SortOrder.Ascending : SortOrder.Descending;
                }
                else
                {
                    col.HeaderCell.SortGlyphDirection = SortOrder.None;
                }
            }
        }

        private object? GetComparableValue(object? val)
        {
            if (val == null) return "";
            if (val is IComparable) return val;
            return val.ToString() ?? "";
        }

        // Открытие формы добавления новой записи
        private void btnAdd_Click(object? sender, EventArgs e)
        {
            log.Info($"Нажата кнопка добавления новой записи для сущности: {_currentEntity}");
            using (var form = new EntityEditForm(_currentEntity))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    OpenTableView();
                }
            }
        }

        // Открытие формы просмотра выбранной записи без возможности редактирования
        private void btnView_Click(object? sender, EventArgs e)
        {
            if (gridMain.SelectedRows.Count == 0) return;
            int id = Convert.ToInt32(gridMain.SelectedRows[0].Cells["Id"].Value);
            log.Info($"Нажата кнопка просмотра записи: ID={id}, сущность={_currentEntity}");

            using (var form = new EntityEditForm(_currentEntity, id, isReadOnly: true))
            {
                form.ShowDialog(this);
            }
        }

        // Открытие формы редактирования выбранной записи
        private void btnUpdate_Click(object? sender, EventArgs e)
        {
            if (gridMain.SelectedRows.Count == 0) return;
            int id = Convert.ToInt32(gridMain.SelectedRows[0].Cells["Id"].Value);
            log.Info($"Нажата кнопка обновления записи: ID={id}, сущность={_currentEntity}");

            using (var form = new EntityEditForm(_currentEntity, id))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    LoadEntityData(_currentEntity);
                    ApplyColumnSorting();
                }
            }
        }

        // Удаление выбранной записи с подтверждением
        private void btnDelete_Click(object? sender, EventArgs e)
        {
            if (gridMain.SelectedRows.Count == 0) return;

            int id = Convert.ToInt32(gridMain.SelectedRows[0].Cells["Id"].Value);
            string entityName = _currentActiveButton?.Text ?? "запись";
            log.Debug($"Попытка удаления записи: ID={id}, сущность={_currentEntity}");

            string confirmMessage = $"Вы уверены безвозвратно удалить «{entityName}» с id {id}?";
            DialogResult result = MessageBox.Show(confirmMessage, "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    switch (_currentEntity)
                    {
                        case EntityType.Passenger: PassengerCrudManager.Delete(id); break;
                        case EntityType.Pilot: PilotCrudManager.Delete(id); break;
                        case EntityType.FlightAttendant: FlightAttendantCrudManager.Delete(id); break;
                        case EntityType.Airplane: AirplaneCrudManager.Delete(id); break;
                        case EntityType.Airport: AirportCrudManager.Delete(id); break;
                        case EntityType.Route: RouteCrudManager.Delete(id); break;
                        case EntityType.Flight: FlightCrudManager.Delete(id); break;
                    }

                    log.Info($"Удалена запись ID={id} из сущности {_currentEntity}");
                    MessageBox.Show("Запись успешно удалена!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadEntityData(_currentEntity);
                    ApplyColumnSorting();
                    gridMain.ClearSelection();
                    UpdateRowActionButtonsState();
                }
                catch (MySqlException sqlEx) when (sqlEx.Number == 1451)
                {
                    log.Warn($"Ошибка внешнего ключа при удалении ID={id} из {_currentEntity}", sqlEx);
                    MessageBox.Show(
                        "Невозможно удалить эту запись, так как она используется в других таблицах!\n",
                        "Защита связей базы данных",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    log.Error($"Ошибка при удалении ID={id} из {_currentEntity}", ex);
                    MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // Экспорт списка рейсов в файл XML
        private void btnExportXml_Click(object? sender, EventArgs e)
        {
            log.Info("Нажата кнопка экспорта рейсов в XML");
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Экспорт рейсов в XML";
                sfd.Filter = "XML-файлы (*.xml)|*.xml";
                sfd.FileName = "flights_export.xml";

                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var flights = FlightCrudManager.GetAll();
                        FlightXmlManager.ExportFlights(sfd.FileName, flights);

                        MessageBox.Show(
                            $"Успешно экспортировано {flights.Count} рейсов в XML-файл!",
                            "Экспорт завершен",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при экспорте в XML: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // Импорт списка рейсов из файла XML в базу данных MySQL
        private void btnImportXml_Click(object? sender, EventArgs e)
        {
            log.Info("Нажата кнопка импорта рейсов из XML");
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Импорт рейсов из XML";
                ofd.Filter = "XML-файлы (*.xml)|*.xml";

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        var answer = MessageBox.Show(
                            "Загрузить рейсы из XML напрямую в базу данных MySQL?\n\n" +
                            "• «Да» — заменить существующие рейсы новыми из файла\n" +
                            "• «Нет» — добавить рейсы из файла к существующим\n" +
                            "• «Отмена» — отменить операцию",
                            "Импорт рейсов в БД",
                            MessageBoxButtons.YesNoCancel,
                            MessageBoxIcon.Question);

                        if (answer == DialogResult.Cancel) return;

                        bool clearExisting = (answer == DialogResult.Yes);

                        int count = FlightXmlManager.ImportFlightsToDatabase(ofd.FileName, clearExisting);

                        // Загружаем обновленные рейсы напрямую из базы данных
                        OpenTableView(reloadFromDb: true);

                        MessageBox.Show(
                            $"Успешно импортировано {count} рейсов в базу данных MySQL из файла:\n{ofd.FileName}",
                            "Импорт завершен",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при импорте из XML: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // Экспорт таблицы или комплексного отчета по рейсам в PDF
        private void btnExportTablePdf_Click(object? sender, EventArgs e)
        {
            string entityTitle = _currentActiveButton?.Text ?? "Таблица";
            log.Info($"Нажата кнопка экспорта в PDF для «{entityTitle}» ({_currentEntity})");

            // Для рейсов формируется полный сводный PDF-отчет (Шаблон 1)
            if (_currentEntity == EntityType.Flight)
            {
                var sourceChoice = MessageBox.Show(
                    "Выберите источник данных для построения PDF-отчета по рейсам:\n\n" +
                    "• «Да» — использовать актуальные данные из базы данных MySQL\n" +
                    "• «Нет» — загрузить данные из XML-файла (например, test_flights.xml)\n" +
                    "• «Отмена» — отменить операцию",
                    "Источник данных отчета (PDF)",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (sourceChoice == DialogResult.Cancel) return;

                List<Models.Flight> flights;
                try
                {
                    if (sourceChoice == DialogResult.Yes)
                    {
                        flights = FlightCrudManager.GetAll();
                    }
                    else
                    {
                        using (var ofd = new OpenFileDialog())
                        {
                            ofd.Title = "Выберите XML-файл с рейсами для отчета";
                            ofd.Filter = "XML-файлы (*.xml)|*.xml";
                            if (ofd.ShowDialog(this) != DialogResult.OK) return;
                            flights = FlightXmlManager.ImportFlights(ofd.FileName);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Title = "Сохранение PDF-отчета по рейсам";
                    sfd.Filter = "PDF-документ (*.pdf)|*.pdf";
                    sfd.FileName = $"flights_report_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        try
                        {
                            ReportManager.ExportFlightsToPdf(flights, sfd.FileName);

                            var open = MessageBox.Show(
                                $"PDF-отчет по рейсам успешно сформирован!\n\nФайл: {sfd.FileName}\n\nОткрыть созданный отчет?",
                                "Отчет сформирован",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);

                            if (open == DialogResult.Yes)
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                                {
                                    FileName = sfd.FileName,
                                    UseShellExecute = true
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка формирования PDF-отчета: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                return;
            }

            // Для остальных сущностей — экспортируем текущую таблицу в PDF (Шаблон 2)
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = $"Экспорт таблицы «{entityTitle}» в PDF";
                sfd.Filter = "PDF-документ (*.pdf)|*.pdf";
                sfd.FileName = $"{_currentEntity}_table_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ReportManager.ExportTableToPdf(entityTitle, gridMain, sfd.FileName);
                        var open = MessageBox.Show(
                            $"Таблица «{entityTitle}» успешно экспортирована в PDF!\n\nФайл: {sfd.FileName}\n\nОткрыть файл?",
                            "Экспорт завершен",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);

                        if (open == DialogResult.Yes)
                        {
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = sfd.FileName,
                                UseShellExecute = true
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка экспорта таблицы в PDF: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // Экспорт таблицы или комплексного отчета по рейсам в HTML
        private void btnExportTableHtml_Click(object? sender, EventArgs e)
        {
            string entityTitle = _currentActiveButton?.Text ?? "Таблица";
            log.Info($"Нажата кнопка экспорта в HTML для «{entityTitle}» ({_currentEntity})");

            // Если открыты рейсы — формируем полный сводный HTML-отчет (Шаблон 2 по сложной сущности)
            if (_currentEntity == EntityType.Flight)
            {
                var sourceChoice = MessageBox.Show(
                    "Выберите источник данных для построения HTML-отчета по рейсам:\n\n" +
                    "• «Да» — использовать актуальные данные из базы данных MySQL\n" +
                    "• «Нет» — загрузить данные из XML-файла (например, test_flights.xml)\n" +
                    "• «Отмена» — отменить операцию",
                    "Источник данных отчета (HTML)",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (sourceChoice == DialogResult.Cancel) return;

                List<Models.Flight> flights;
                try
                {
                    if (sourceChoice == DialogResult.Yes)
                    {
                        flights = FlightCrudManager.GetAll();
                    }
                    else
                    {
                        using (var ofd = new OpenFileDialog())
                        {
                            ofd.Title = "Выберите XML-файл с рейсами для отчета";
                            ofd.Filter = "XML-файлы (*.xml)|*.xml";
                            if (ofd.ShowDialog(this) != DialogResult.OK) return;
                            flights = FlightXmlManager.ImportFlights(ofd.FileName);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                using (var sfd = new SaveFileDialog())
                {
                    sfd.Title = "Сохранение HTML-отчета по рейсам";
                    sfd.Filter = "HTML-документ (*.html)|*.html";
                    sfd.FileName = $"flights_report_{DateTime.Now:yyyyMMdd_HHmm}.html";

                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        try
                        {
                            ReportManager.ExportFlightsToHtml(flights, sfd.FileName);

                            var open = MessageBox.Show(
                                $"HTML-отчет по рейсам успешно сформирован!\n\nФайл: {sfd.FileName}\n\nОткрыть созданный отчет в браузере?",
                                "Отчет сформирован",
                                MessageBoxButtons.YesNo,
                                MessageBoxIcon.Information);

                            if (open == DialogResult.Yes)
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                                {
                                    FileName = sfd.FileName,
                                    UseShellExecute = true
                                });
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка формирования HTML-отчета: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                return;
            }

            // Для остальных сущностей — экспортируем текущую таблицу в HTML
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = $"Экспорт таблицы «{entityTitle}» в HTML";
                sfd.Filter = "HTML-документ (*.html)|*.html";
                sfd.FileName = $"{_currentEntity}_table_{DateTime.Now:yyyyMMdd_HHmm}.html";

                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ReportManager.ExportTableToHtml(entityTitle, gridMain, sfd.FileName);
                        var open = MessageBox.Show(
                            $"Таблица «{entityTitle}» успешно экспортирована в HTML!\n\nФайл: {sfd.FileName}\n\nОткрыть файл в браузере?",
                            "Экспорт завершен",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);

                        if (open == DialogResult.Yes)
                        {
                            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                            {
                                FileName = sfd.FileName,
                                UseShellExecute = true
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка экспорта таблицы в HTML: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
