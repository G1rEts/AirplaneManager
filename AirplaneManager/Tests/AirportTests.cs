using System;
using AirplaneManager.Models;
using NUnit.Framework;

namespace AirplaneManager.Tests
{
    // Модульные тесты для модели аэропорта (Airport)
    [TestFixture]
    public class AirportTests
    {
        // Проверка требования к длине IATA-кода аэропорта ровно в 3 символа
        [Test]
        public void Code_InvalidLength_ThrowsArgumentException()
        {
            var airport = new Airport("Пулково", "LED", "Санкт-Петербург", "Россия");

            Assert.Throws<ArgumentException>(() =>
            {
                airport.Code = "LE";
            });

            Assert.Throws<ArgumentException>(() =>
            {
                airport.Code = "LEDS";
            });

            Assert.Throws<ArgumentException>(() =>
            {
                airport.Code = "";
            });
        }

        // Проверка автоматического приведения кода аэропорта к верхнему регистру
        [Test]
        public void Code_ConvertsToUpperCase()
        {
            var airport = new Airport("Пулково", "led", "Санкт-Петербург", "Россия");

            Assert.That(airport.Code, Is.EqualTo("LED"));
        }

        // Проверка запрета пустого названия аэропорта
        [Test]
        public void Name_NullOrWhitespace_ThrowsArgumentException()
        {
            var airport = new Airport("Пулково", "LED", "Санкт-Петербург", "Россия");

            Assert.Throws<ArgumentException>(() =>
            {
                airport.Name = "   ";
            });
        }

        // Позитивная проверка создания объекта аэропорта
        [Test]
        public void Airport_ValidParameters_SuccessfullyCreated()
        {
            var airport = new Airport(1, "Шереметьево", "svo", "Москва", "Россия");

            Assert.That(airport.Id, Is.EqualTo(1));
            Assert.That(airport.Name, Is.EqualTo("Шереметьево"));
            Assert.That(airport.Code, Is.EqualTo("SVO"));
            Assert.That(airport.City, Is.EqualTo("Москва"));
            Assert.That(airport.Country, Is.EqualTo("Россия"));
        }
    }
}
