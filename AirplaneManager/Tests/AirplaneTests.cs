using System;
using AirplaneManager.Models;
using NUnit.Framework;

namespace AirplaneManager.Tests
{
    // Модульные тесты для модели самолета (Airplane)
    [TestFixture]
    public class AirplaneTests
    {
        // Проверка запрета неположительной вместимости самолета
        [Test]
        public void Capacity_ZeroOrNegative_ThrowsArgumentOutOfRangeException()
        {
            var airplane = new Airplane("Boeing 737", 180);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                airplane.Capacity = 0;
            });

            Assert.Throws<ArgumentOutOfRangeException>(() =>
            {
                airplane.Capacity = -10;
            });
        }

        // Проверка запрета пустого названия модели
        [Test]
        public void Model_NullOrWhitespace_ThrowsArgumentException()
        {
            var airplane = new Airplane("Boeing 737", 180);

            Assert.Throws<ArgumentException>(() =>
            {
                airplane.Model = "";
            });

            Assert.Throws<ArgumentException>(() =>
            {
                airplane.Model = "    ";
            });
        }

        // Проверка удаления лишних концевых пробелов из модели
        [Test]
        public void Model_TrimsWhitespace()
        {
            var airplane = new Airplane("  Airbus A320  ", 150);

            Assert.That(airplane.Model, Is.EqualTo("Airbus A320"));
        }

        // Позитивная проверка создания объекта самолета
        [Test]
        public void Airplane_ValidParameters_SuccessfullyCreated()
        {
            var airplane = new Airplane(5, "Superjet 100", 98);

            Assert.That(airplane.Id, Is.EqualTo(5));
            Assert.That(airplane.Model, Is.EqualTo("Superjet 100"));
            Assert.That(airplane.Capacity, Is.EqualTo(98));
            Assert.That(airplane.ToString(), Is.EqualTo("Superjet 100 (98 мест)"));
        }
    }
}
