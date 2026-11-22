using System;
using System.Collections.Generic;
using System.IO;
using AirplaneManager.Models;
using AirplaneManager.XmlManager;
using NUnit.Framework;

namespace AirplaneManager.Tests
{
    // Модульные тесты для менеджера экспорта и импорта XML (FlightXmlManager)
    [TestFixture]
    public class FlightXmlManagerTests
    {
        private string _tempXmlPath = string.Empty;

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempXmlPath) && File.Exists(_tempXmlPath))
            {
                try
                {
                    File.Delete(_tempXmlPath);
                }
                catch
                {
                }
            }
        }

        // Проверка генерации FileNotFoundException при чтении несуществующего файла
        [Test]
        public void ImportFlights_FileNotFound_ThrowsFileNotFoundException()
        {
            string nonExistentPath = Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid():N}.xml");

            Assert.Throws<FileNotFoundException>(() =>
            {
                FlightXmlManager.ImportFlights(nonExistentPath);
            });
        }

        // Проверка целостности данных при сквозном экспорте и импорте XML
        [Test]
        public void ExportAndImport_ValidFlights_DataMatchesOriginal()
        {
            _tempXmlPath = Path.Combine(Path.GetTempPath(), $"flights_test_{Guid.NewGuid():N}.xml");

            var depAirport = new Airport(1, "Пулково", "LED", "Санкт-Петербург", "Россия");
            var arrAirport = new Airport(2, "Шереметьево", "SVO", "Москва", "Россия");
            var route = new Route(10, "SU-015", 1.5, depAirport, arrAirport);
            var airplane = new Airplane(3, "Airbus A320", 150);

            var pilots = new List<Pilot>
            {
                new Pilot(1, "Иван", "Иванов", 38, "1234 567890", 2500, 123456, 1)
            };

            var passengers = new List<Passenger>
            {
                new Passenger(1, "Сергей", "Смирнов", 29, "9876 543210", 1200)
            };

            var attendants = new List<FlightAttendant>
            {
                new FlightAttendant(1, "Анна", "Петрова", 25, "1122 334455", 2, new List<string> { "Английский" })
            };

            var originalFlight = new Flight(
                100,
                new DateTime(2026, 12, 1, 14, 30, 0),
                route,
                airplane,
                passengers,
                pilots,
                attendants
            );

            // Экспорт в XML
            FlightXmlManager.ExportFlights(_tempXmlPath, new List<Flight> { originalFlight });

            Assert.That(File.Exists(_tempXmlPath), Is.True, "XML-файл должен быть успешно создан на диске.");

            // Импорт из XML
            var importedList = FlightXmlManager.ImportFlights(_tempXmlPath);

            Assert.That(importedList.Count, Is.EqualTo(1));
            var importedFlight = importedList[0];

            Assert.That(importedFlight.Id, Is.EqualTo(100));
            Assert.That(importedFlight.Route, Is.Not.Null);
            Assert.That(importedFlight.Route.RouteNumber, Is.EqualTo("SU-015"));
            Assert.That(importedFlight.Route.DepartureAirport.Code, Is.EqualTo("LED"));
            Assert.That(importedFlight.Route.ArrivalAirport.Code, Is.EqualTo("SVO"));
            Assert.That(importedFlight.Airplane, Is.Not.Null);
            Assert.That(importedFlight.Airplane!.Model, Is.EqualTo("Airbus A320"));
            Assert.That(importedFlight.Airplane.Capacity, Is.EqualTo(150));
            Assert.That(importedFlight.Pilots.Count, Is.EqualTo(1));
            Assert.That(importedFlight.Pilots[0].LastName, Is.EqualTo("Иванов"));
            Assert.That(importedFlight.Passengers.Count, Is.EqualTo(1));
            Assert.That(importedFlight.Passengers[0].Bonus, Is.EqualTo(1200));
        }
    }
}
