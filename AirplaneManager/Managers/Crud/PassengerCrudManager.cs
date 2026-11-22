using AirplaneManager.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Reflection;
using log4net;

namespace AirplaneManager.Managers.Crud
{
    public static class PassengerCrudManager
    {
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod()?.DeclaringType ?? typeof(PassengerCrudManager));

        #region Методы работы с БД

        // Добавление нового пассажира в базу данных
        public static void Add(Passenger passenger)
        {
            log.Debug($"Попытка добавления пассажира: имя={passenger.FirstName} {passenger.LastName}, паспорт={passenger.Passport}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = @"INSERT INTO passengers (first_name, last_name, age, passport, bonus) 
                                   VALUES (@firstName, @lastName, @age, @passport, @bonus);";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@firstName", passenger.FirstName);
                        cmd.Parameters.AddWithValue("@lastName", passenger.LastName);
                        cmd.Parameters.AddWithValue("@age", passenger.Age);
                        cmd.Parameters.AddWithValue("@passport", passenger.Passport);
                        cmd.Parameters.AddWithValue("@bonus", passenger.Bonus);

                        cmd.ExecuteNonQuery();
                        if (cmd.LastInsertedId > 0)
                        {
                            passenger.Id = (int)cmd.LastInsertedId;
                        }
                    }
                }
                log.Info($"Добавлен новый пассажир: ID={passenger.Id}, ФИО={passenger.FirstName} {passenger.LastName}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при добавлении пассажира {passenger.FirstName} {passenger.LastName} в БД", ex);
                throw;
            }
        }

        // Получение полного списка всех пассажиров
        public static List<Passenger> GetAll()
        {
            var passengers = new List<Passenger>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string sql = "SELECT id, first_name, last_name, age, passport, bonus FROM passengers;";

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
                            int bonus = reader.GetInt32("bonus");

                            passengers.Add(new Passenger(id, firstName, lastName, age, passport, bonus));
                        }
                    }
                }
            }

            return passengers;
        }

        // Поиск пассажира по первичному ключу ID
        public static Passenger? GetById(int id)
        {
            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string sql = "SELECT id, first_name, last_name, age, passport, bonus FROM passengers WHERE id = @id;";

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
                            int bonus = reader.GetInt32("bonus");

                            return new Passenger(id, firstName, lastName, age, passport, bonus);
                        }
                    }
                }
            }

            return null;
        }

        // Обновление персональных данных и бонусных миль пассажира
        public static void Update(Passenger passenger)
        {
            log.Debug($"Попытка обновления пассажира ID={passenger.Id}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = @"UPDATE passengers 
                                   SET first_name = @firstName, last_name = @lastName, 
                                       age = @age, passport = @passport, bonus = @bonus 
                                   WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", passenger.Id);
                        cmd.Parameters.AddWithValue("@firstName", passenger.FirstName);
                        cmd.Parameters.AddWithValue("@lastName", passenger.LastName);
                        cmd.Parameters.AddWithValue("@age", passenger.Age);
                        cmd.Parameters.AddWithValue("@passport", passenger.Passport);
                        cmd.Parameters.AddWithValue("@bonus", passenger.Bonus);

                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            log.Warn($"Запись для обновления не найдена: пассажир ID={passenger.Id}");
                        }
                    }
                }
                log.Info($"Обновлены данные пассажира ID={passenger.Id}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при обновлении пассажира ID={passenger.Id}", ex);
                throw;
            }
        }

        // Удаление пассажира по ID
        public static void Delete(int passengerId)
        {
            log.Debug($"Попытка удаления пассажира ID={passengerId}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = "DELETE FROM passengers WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", passengerId);
                        cmd.ExecuteNonQuery();
                    }
                }
                log.Info($"Удален пассажир с ID={passengerId}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при удалении пассажира ID={passengerId}", ex);
                throw;
            }
        }

        #endregion
    }
}
