
namespace TheWindCorner.Services.Tests.Utilities
{
    using System.ComponentModel.DataAnnotations;

    using Services.Common.Utilities;


    [TestFixture]
    public class BasicModelValidatorTests
    {
        private class TestModel
        {
            [Required]
            public string? Name { get; set; }
        }


        [Test]
        public void IsValid_WithNullModel_ReturnsFalse()
        {
            // Arrange
            object? model = null;

            // Act
            bool result = BasicModelValidator.IsValid(model);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public void IsValid_WithValidModel_ReturnsTrue()
        {
            // Arrange
            TestModel model = new()
            {
                Name = "Valid name"
            };

            // Act
            bool result = BasicModelValidator.IsValid(model);

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public void IsValid_WithMissingRequiredProperty_ReturnsFalse()
        {
            // Arrange
            TestModel model = new();

            // Act
            bool result = BasicModelValidator.IsValid(model);

            // Assert
            Assert.That(result, Is.False);
        }

    }
}
