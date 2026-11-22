using AirplaneManager.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Reflection;
using log4net;

namespace AirplaneManager.Managers.Crud
{
    public static class PilotCrudManager
    {
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod()?.DeclaringType ?? typeof(PilotCrudManager));

        #region Методы работы с БД

        // Добавление нового пилота в базу данных
        public static void Add(Pilot pilot)
        {
            log.Debug($"Попытка добавления пилота: ФИО={pilot.FirstName} {pilot.LastName}, лицензия={pilot.LicenseNumber}, ранг={pilot.Rang}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = @"INSERT INTO pilots (first_name, last_name, age, passport, flight_hours, license_number, rang) 
                                   VALUES (@firstName, @lastName, @age, @passport, @flightHours, @licenseNumber, @rang);";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@firstName", pilot.FirstName);
                        cmd.Parameters.AddWithValue("@lastName", pilot.LastName);
                        cmd.Parameters.AddWithValue("@age", pilot.Age);
                        cmd.Parameters.AddWithValue("@passport", pilot.Passport);
                        cmd.Parameters.AddWithValue("@flightHours", pilot.FlightHours);
                        cmd.Parameters.AddWithValue("@licenseNumber", pilot.LicenseNumber);
                        cmd.Parameters.AddWithValue("@rang", pilot.Rang);

                        cmd.ExecuteNonQuery();
                        if (cmd.LastInsertedId > 0)
                        {
                            pilot.Id = (int)cmd.LastInsertedId;
                        }
                    }
                }
                log.Info($"Добавлен новый пилот: ID={pilot.Id}, ФИО={pilot.FirstName} {pilot.LastName}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при добавлении пилота {pilot.FirstName} {pilot.LastName} в БД", ex);
                throw;
            }
        }

        // Получение полного списка всех пилотов
        public static List<Pilot> GetAll()
        {
            var pilots = new List<Pilot>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string sql = "SELECT id, first_name, last_name, age, passport, flight_hours, license_number, rang FROM pilots;";

                using (var cmd = new MySqlCommand(sql, connection))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32("id");
                            string firstName = reader.GetString("first_name");
                            string lastName = reader.GetString("last_name");
                            int age = reader.GetInt32("age");
                            string passport = reader.GetString("passport");
                            int flightHours = reader.GetInt32("flight_hours");
                            int licenseNumber = reader.GetInt32("license_number");
                            int rang = reader.GetInt32("rang");

                            pilots.Add(new Pilot(id, firstName, lastName, age, passport, flightHours, licenseNumber, rang));
                        }
                    }
                }
            }

            return pilots;
        }

        // Поиск пилота по первичному ключу ID
        public static Pilot? GetById(int id)
        {
            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string sql = "SELECT id, first_name, last_name, age, passport, flight_hours, license_number, rang FROM pilots WHERE id = @id;";

                using (var cmd = new MySqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@id", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string firstName = reader.GetString("first_name");
                            string lastName = reader.GetString("last_name");
                            int age = reader.GetInt32("age");
                            string passport = reader.GetString("passport");
                            int flightHours = reader.GetInt32("flight_hours");
                            int licenseNumber = reader.GetInt32("license_number");
                            int rang = reader.GetInt32("rang");

                            return new Pilot(id, firstName, lastName, age, passport, flightHours, licenseNumber, rang);
                        }
                    }
                }
            }

            return null;
        }

        // Обновление летных и персональных данных пилота
        public static void Update(Pilot pilot)
        {
            log.Debug($"Попытка обновления пилота ID={pilot.Id}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = @"UPDATE pilots 
                                   SET first_name = @firstName, last_name = @lastName, 
                                       age = @age, passport = @passport, 
                                       flight_hours = @flightHours, license_number = @licenseNumber, rang = @rang 
                                   WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", pilot.Id);
                        cmd.Parameters.AddWithValue("@firstName", pilot.FirstName);
                        cmd.Parameters.AddWithValue("@lastName", pilot.LastName);
                        cmd.Parameters.AddWithValue("@age", pilot.Age);
                        cmd.Parameters.AddWithValue("@passport", pilot.Passport);
                        cmd.Parameters.AddWithValue("@flightHours", pilot.FlightHours);
                        cmd.Parameters.AddWithValue("@licenseNumber", pilot.LicenseNumber);
                        cmd.Parameters.AddWithValue("@rang", pilot.Rang);

                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            log.Warn($"Запись для обновления не найдена: пилот ID={pilot.Id}");
                        }
                    }
                }
                log.Info($"Обновлены данные пилота ID={pilot.Id} (ФИО={pilot.FirstName} {pilot.LastName})");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при обновлении пилота ID={pilot.Id}", ex);
                throw;
            }
        }

        // Удаление пилота по ID
        public static void Delete(int pilotId)
        {
            log.Debug($"Попытка удаления пилота ID={pilotId}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = "DELETE FROM pilots WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", pilotId);
                        cmd.ExecuteNonQuery();
                    }
                }
                log.Info($"Удален пилот с ID={pilotId}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при удалении пилота ID={pilotId}", ex);
                throw;
            }
        }

        #endregion
    }
}
