using AirplaneManager.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Reflection;
using log4net;

namespace AirplaneManager.Managers.Crud
{
    public static class FlightAttendantCrudManager
    {
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod()?.DeclaringType ?? typeof(FlightAttendantCrudManager));

        #region Методы работы с БД 

        // Добавление бортпроводника и сохранение списка языков в базу данных
        public static void Add(FlightAttendant attendant)
        {
            log.Debug($"Попытка добавления бортпроводника: ФИО={attendant.FirstName} {attendant.LastName}, стаж={attendant.Service}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // 1. Вставляем стюардессу и получаем её ID
                    string sqlAttendant = @"INSERT INTO flight_attendants (first_name, last_name, age, passport, service) 
                                           VALUES (@firstName, @lastName, @age, @passport, @service);
                                           SELECT LAST_INSERT_ID();";

                    long attendantId;
                    using (var cmd = new MySqlCommand(sqlAttendant, connection))
                    {
                        cmd.Parameters.AddWithValue("@firstName", attendant.FirstName);
                        cmd.Parameters.AddWithValue("@lastName", attendant.LastName);
                        cmd.Parameters.AddWithValue("@age", attendant.Age);
                        cmd.Parameters.AddWithValue("@passport", attendant.Passport);
                        cmd.Parameters.AddWithValue("@service", attendant.Service);

                        attendantId = Convert.ToInt64(cmd.ExecuteScalar());
                    }

                    // 2. Вставляем языки в связующую таблицу
                    if (attendant.Languages != null && attendant.Languages.Count > 0)
                    {
                        string sqlLanguage = @"INSERT INTO flight_attendant_languages (flight_attendant_id, language) 
                                               VALUES (@attendantId, @language);";

                        foreach (var lang in attendant.Languages)
                        {
                            using (var cmdLang = new MySqlCommand(sqlLanguage, connection))
                            {
                                cmdLang.Parameters.AddWithValue("@attendantId", attendantId);
                                cmdLang.Parameters.AddWithValue("@language", lang);
                                cmdLang.ExecuteNonQuery();
                            }
                        }
                    }

                    log.Info($"Добавлен новый бортпроводник: ID={attendantId}, ФИО={attendant.FirstName} {attendant.LastName}");
                }
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при добавлении бортпроводника {attendant.FirstName} {attendant.LastName} в БД", ex);
                throw;
            }
        }

        // Получение полного списка всех бортпроводников с языками через LEFT JOIN
        public static List<FlightAttendant> GetAll()
        {
            var attendants = new Dictionary<int, FlightAttendant>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                // Используем LEFT JOIN, чтобы забрать стюардесс и их языки за один запрос без конфликтов DataReader
                string sql = @"SELECT f.id, f.first_name, f.last_name, f.age, f.passport, f.service, l.language 
                               FROM flight_attendants f 
                               LEFT JOIN flight_attendant_languages l ON f.id = l.flight_attendant_id;";

                using (var cmd = new MySqlCommand(sql, connection))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32("id");

                            if (!attendants.ContainsKey(id))
                            {
                                string firstName = reader.GetString("first_name");
                                string lastName = reader.GetString("last_name");
                                int age = reader.GetInt32("age");
                                string passport = reader.GetString("passport");
                                int service = reader.GetInt32("service");

                                attendants[id] = new FlightAttendant(id, firstName, lastName, age, passport, service, new List<string>());
                            }

                            // Если у стюардессы есть язык (не NULL в левом соединении)
                            if (!reader.IsDBNull(reader.GetOrdinal("language")))
                            {
                                string lang = reader.GetString("language");
                                attendants[id].Languages.Add(lang);
                            }
                        }
                    }
                }
            }

            return new List<FlightAttendant>(attendants.Values);
        }

        // Получение бортпроводника по первичному ключу ID вместе с его языками
        public static FlightAttendant? GetById(int id)
        {
            FlightAttendant? attendant = null;

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                // Запрос бортпроводника и его языков с объединением таблиц
                string sql = @"SELECT f.id, f.first_name, f.last_name, f.age, f.passport, f.service, l.language 
                               FROM flight_attendants f 
                               LEFT JOIN flight_attendant_languages l ON f.id = l.flight_attendant_id 
                               WHERE f.id = @id;";

                using (var cmd = new MySqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@id", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Инициализация объекта при первом чтении строки
                            if (attendant == null)
                            {
                                string firstName = reader.GetString("first_name");
                                string lastName = reader.GetString("last_name");
                                int age = reader.GetInt32("age");
                                string passport = reader.GetString("passport");
                                int service = reader.GetInt32("service");

                                attendant = new FlightAttendant(id, firstName, lastName, age, passport, service, new List<string>());
                            }

                            // Добавление языка в список если значение не NULL
                            if (!reader.IsDBNull(reader.GetOrdinal("language")))
                            {
                                string lang = reader.GetString("language");
                                attendant.Languages.Add(lang);
                            }
                        }
                    }
                }
            }

            return attendant;
        }

        // Обновление персональных данных и перезапись списка языков бортпроводника
        public static void Update(FlightAttendant attendant)
        {
            log.Debug($"Попытка обновления бортпроводника ID={attendant.Id}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Обновление основных полей бортпроводника
                    string sql = @"UPDATE flight_attendants 
                                   SET first_name = @firstName, last_name = @lastName, 
                                       age = @age, passport = @passport, service = @service 
                                   WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", attendant.Id);
                        cmd.Parameters.AddWithValue("@firstName", attendant.FirstName);
                        cmd.Parameters.AddWithValue("@lastName", attendant.LastName);
                        cmd.Parameters.AddWithValue("@age", attendant.Age);
                        cmd.Parameters.AddWithValue("@passport", attendant.Passport);
                        cmd.Parameters.AddWithValue("@service", attendant.Service);

                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            log.Warn($"Запись для обновления не найдена: бортпроводник ID={attendant.Id}");
                        }
                    }

                    // Очистка старых записей языков бортпроводника
                    string sqlDeleteLangs = "DELETE FROM flight_attendant_languages WHERE flight_attendant_id = @id;";
                    using (var cmdDel = new MySqlCommand(sqlDeleteLangs, connection))
                    {
                        cmdDel.Parameters.AddWithValue("@id", attendant.Id);
                        cmdDel.ExecuteNonQuery();
                    }

                    // Вставка актуального набора языков
                    if (attendant.Languages != null && attendant.Languages.Count > 0)
                    {
                        string sqlInsertLang = @"INSERT INTO flight_attendant_languages (flight_attendant_id, language) 
                                                 VALUES (@attendantId, @language);";

                        foreach (var lang in attendant.Languages)
                        {
                            using (var cmdLang = new MySqlCommand(sqlInsertLang, connection))
                            {
                                cmdLang.Parameters.AddWithValue("@attendantId", attendant.Id);
                                cmdLang.Parameters.AddWithValue("@language", lang);
                                cmdLang.ExecuteNonQuery();
                            }
                        }
                    }
                }
                log.Info($"Обновлены данные бортпроводника ID={attendant.Id} (ФИО={attendant.FirstName} {attendant.LastName})");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при обновлении бортпроводника ID={attendant.Id}", ex);
                throw;
            }
        }

        // Удаление бортпроводника и всех связанных с ним языков
        public static void Delete(int attendantId)
        {
            log.Debug($"Попытка удаления бортпроводника ID={attendantId}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();

                    // Удаление связей с языками для поддержания целостности внешних ключей
                    string sqlDelLangs = "DELETE FROM flight_attendant_languages WHERE flight_attendant_id = @id;";
                    using (var cmdLangs = new MySqlCommand(sqlDelLangs, connection))
                    {
                        cmdLangs.Parameters.AddWithValue("@id", attendantId);
                        cmdLangs.ExecuteNonQuery();
                    }

                    // Удаление записи самого бортпроводника
                    string sql = "DELETE FROM flight_attendants WHERE id = @id;";
                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", attendantId);
                        cmd.ExecuteNonQuery();
                    }
                }
                log.Info($"Удален бортпроводник с ID={attendantId}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при удалении бортпроводника ID={attendantId}", ex);
                throw;
            }
        }

        // Загрузка списка языков бортпроводника из базы данных
        private static List<string> GetLanguagesForAttendant(int attendantId, MySqlConnection connection)
        {
            var languages = new List<string>();
            string sql = "SELECT language FROM flight_attendant_languages WHERE flight_attendant_id = @id;";

            using (var cmd = new MySqlCommand(sql, connection))
            {
                cmd.Parameters.AddWithValue("@id", attendantId);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        languages.Add(reader.GetString("language"));
                    }
                }
            }

            return languages;
        }

        #endregion
    }
}
