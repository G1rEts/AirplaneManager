using System;
using AirplaneManager.Managers;
using AirplaneManager.Models;
using NUnit.Framework;

namespace AirplaneManager.Tests
{
    // Модульные тесты для менеджера сущностей в оперативной памяти (AirplaneManagerClass)
    [TestFixture]
    public class AirplaneManagerTests
    {
        private AirplaneManagerClass _manager = null!;

        [SetUp]
        public void Setup()
        {
            _manager = new AirplaneManagerClass();
        }

        // Проверка успешного добавления рейса в коллекцию
        [Test]
        public void AddFlight_ValidFlight_IncreasesCount()
        {
            var dep = new Airport(1, "Пулково", "LED", "Санкт-Петербург", "Россия");
            var arr = new Airport(2, "Шереметьево", "SVO", "Москва", "Россия");
            var route = new Route("SU-001", 1.5, dep, arr);
            var flight = new Flight(1, DateTime.Now, route);

            _manager.AddFlight(flight);

            Assert.That(_manager.Flights.Count, Is.EqualTo(1));
            Assert.That(_manager.Flights[0], Is.SameAs(flight));
        }

        // Проверка игнорирования передачи null при добавлении рейса
        [Test]
        public void AddFlight_NullFlight_DoesNotIncreaseCount()
        {
            _manager.AddFlight(null!);

            Assert.That(_manager.Flights.Count, Is.EqualTo(0));
        }

        // Проверка добавления самолета в список
        [Test]
        public void AddAirplane_ValidAirplane_IncreasesCount()
        {
            var airplane = new Airplane("Boeing 777", 350);

            _manager.AddAirplane(airplane);

            Assert.That(_manager.Airplanes.Count, Is.EqualTo(1));
            Assert.That(_manager.Airplanes[0].Model, Is.EqualTo("Boeing 777"));
        }

        // Проверка игнорирования передачи null при добавлении самолета
        [Test]
        public void AddAirplane_NullAirplane_DoesNotIncreaseCount()
        {
            _manager.AddAirplane(null!);

            Assert.That(_manager.Airplanes.Count, Is.EqualTo(0));
        }

        // Проверка добавления маршрута в список
        [Test]
        public void AddRoute_ValidRoute_IncreasesCount()
        {
            var dep = new Airport(1, "Пулково", "LED", "Санкт-Петербург", "Россия");
            var arr = new Airport(2, "Сочи", "AER", "Сочи", "Россия");
            var route = new Route("SU-300", 3.5, dep, arr);

            _manager.AddRoute(route);

            Assert.That(_manager.Routes.Count, Is.EqualTo(1));
            Assert.That(_manager.Routes[0].RouteNumber, Is.EqualTo("SU-300"));
        }
    }
}
