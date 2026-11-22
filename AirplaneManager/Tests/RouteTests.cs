using System;
using AirplaneManager.Models;
using NUnit.Framework;

namespace AirplaneManager.Tests
{
    // Модульные тесты для бизнес-логики модели маршрута (Route)
    [TestFixture]
    public class RouteTests
    {
        private Airport _departureAirport = null!;
        private Airport _arrivalAirport = null!;

        [SetUp]
        public void Setup()
        {
            _departureAirport = new Airport(1, "Пулково", "LED", "Санкт-Петербург", "Россия");
            _arrivalAirport = new Airport(2, "Шереметьево", "SVO", "Москва", "Россия");
        }

        // Проверка запрета совпадения пунктов вылета и прилета
        [Test]
        public void ArrivalAirport_SameAsDeparture_ThrowsArgumentException()
        {
            var sameAirport = new Airport(3, "Пулково-2", "LED", "Санкт-Петербург", "Россия");
            var route = new Route("SU-100", 1.5, _departureAirport, _arrivalAirport);

            var ex = Assert.Throws<ArgumentException>(() =>
            {
                route.ArrivalAirport = sameAirport;
            });

            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.Message, Does.Contain("не может совпадать"));
        }

        // Проверка запрета передачи null в качестве аэропорта прилета
        [Test]
        public void ArrivalAirport_NullValue_ThrowsArgumentNullException()
        {
            var route = new Route("SU-100", 1.5, _departureAirport, _arrivalAirport);

            Assert.Throws<ArgumentNullException>(() =>
            {
                route.ArrivalAirport = null!;
            });
        }

        // Проверка запрета неположительной длительности полета
        [Test]
        public void FlightDurationHours_ZeroOrNegative_ThrowsArgumentOutOfRangeException()
        {
            var route = new Route("SU-100", 2.0, _departureAirport, _arrivalAirport);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                route.FlightDurationHours = 0;
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                route.FlightDurationHours = -3.5;
            });
        }

        // Проверка запрета пустого номера маршрута
        [Test]
        public void RouteNumber_NullOrWhitespace_ThrowsArgumentException()
        {
            var route = new Route("SU-100", 1.5, _departureAirport, _arrivalAirport);

            Assert.Throws<ArgumentException>(() =>
            {
                route.RouteNumber = "   ";
            });
        }

        // Позитивная проверка инициализации корректного маршрута
        [Test]
        public void Route_ValidParameters_SuccessfullyCreated()
        {
            var route = new Route(10, "SU-505", 2.5, _departureAirport, _arrivalAirport);

            Assert.That(route.Id, Is.EqualTo(10));
            Assert.That(route.RouteNumber, Is.EqualTo("SU-505"));
            Assert.That(route.FlightDurationHours, Is.EqualTo(2.5));
            Assert.That(route.DepartureAirport.Code, Is.EqualTo("LED"));
            Assert.That(route.ArrivalAirport.Code, Is.EqualTo("SVO"));
        }
    }
}
