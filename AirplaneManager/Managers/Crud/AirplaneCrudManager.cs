using AirplaneManager.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Reflection;
using log4net;

namespace AirplaneManager.Managers.Crud
{
    public static class AirplaneCrudManager
    {
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod()?.DeclaringType ?? typeof(AirplaneCrudManager));

        #region Методы работы с БД

        // Добавление нового самолета в базу данных
        public static void Add(Airplane airplane)
        {
            log.Debug($"Попытка добавления самолета: модель={airplane.Model}, вместимость={airplane.Capacity}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = "INSERT INTO airplanes (model, capacity) VALUES (@model, @capacity);";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@model", airplane.Model);
                        cmd.Parameters.AddWithValue("@capacity", airplane.Capacity);
                        cmd.ExecuteNonQuery();
                        if (cmd.LastInsertedId > 0)
                        {
                            airplane.Id = (int)cmd.LastInsertedId;
                        }
                    }
                }
                log.Info($"Добавлен новый самолет: ID={airplane.Id}, Модель={airplane.Model}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при добавлении самолета {airplane.Model} в БД", ex);
                throw;
            }
        }

        // Получение полного списка всех самолетов
        public static List<Airplane> GetAll()
        {
            var airplanes = new List<Airplane>();

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string sql = "SELECT id, model, capacity FROM airplanes;";

                using (var cmd = new MySqlCommand(sql, connection))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int id = reader.GetInt32("id");
                            string model = reader.GetString("model");
                            int capacity = reader.GetInt32("capacity");

                            airplanes.Add(new Airplane(id, model, capacity));
                        }
                    }
                }
            }

            return airplanes;
        }

        // Поиск самолета по первичному ключу ID
        public static Airplane? GetById(int id)
        {
            Airplane? airplane = null;

            using (var connection = DatabaseHelper.GetConnection())
            {
                connection.Open();
                string sql = "SELECT id, model, capacity FROM airplanes WHERE id = @id;";

                using (var cmd = new MySqlCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@id", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string model = reader.GetString("model");
                            int capacity = reader.GetInt32("capacity");

                            airplane = new Airplane(id, model, capacity);
                        }
                    }
                }
            }

            return airplane;
        }

        // Обновление данных самолета
        public static void Update(Airplane airplane)
        {
            log.Debug($"Попытка обновления самолета ID={airplane.Id}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = "UPDATE airplanes SET model = @model, capacity = @capacity WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", airplane.Id);
                        cmd.Parameters.AddWithValue("@model", airplane.Model);
                        cmd.Parameters.AddWithValue("@capacity", airplane.Capacity);
                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected == 0)
                        {
                            log.Warn($"Запись для обновления не найдена: самолет ID={airplane.Id}");
                        }
                    }
                }
                log.Info($"Обновлены данные самолета ID={airplane.Id} (Модель={airplane.Model})");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при обновлении самолета ID={airplane.Id}", ex);
                throw;
            }
        }

        // Удаление самолета по ID
        public static void Delete(int airplaneId)
        {
            log.Debug($"Попытка удаления самолета ID={airplaneId}");
            try
            {
                using (var connection = DatabaseHelper.GetConnection())
                {
                    connection.Open();
                    string sql = "DELETE FROM airplanes WHERE id = @id;";

                    using (var cmd = new MySqlCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", airplaneId);
                        cmd.ExecuteNonQuery();
                    }
                }
                log.Info($"Удален самолет с ID={airplaneId}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при удалении самолета ID={airplaneId}", ex);
                throw;
            }
        }

        #endregion
    }
}
