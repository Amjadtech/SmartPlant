
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System.Globalization;
using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class PlantSettingsTests : SeleniumTestBase
    {
        private WebDriverWait CreateWait(int seconds = 20)
        {
            return new WebDriverWait(
                _driver,
                TimeSpan.FromSeconds(seconds));
        }

        private void OpenDashboard()
        {
            _driver.Navigate().GoToUrl(BaseUrl);

            // Vent til Vue har indlæst indstillingerne
            CreateWait().Until(driver =>
            {
                var button = driver.FindElement(
                    By.Id("save-settings-button"));

                var input = driver.FindElement(
                    By.Id("moisture-threshold-input"));

                return button.Enabled &&
                       input.Displayed &&
                       double.TryParse(
                           input.GetAttribute("value"),
                           NumberStyles.Float,
                           CultureInfo.InvariantCulture,
                           out _);
            });
        }

        private IWebElement GetThresholdInput()
        {
            return _driver.FindElement(
                By.Id("moisture-threshold-input"));
        }

        // Opdater inputfeltet og udløs Vue-events
        private void EnterThreshold(string value)
        {
            var input = GetThresholdInput();

            ((IJavaScriptExecutor)_driver).ExecuteScript(
                """
                const input = arguments[0];
                const value = arguments[1];

                input.scrollIntoView({
                    block: 'center'
                });

                const setter =
                    Object.getOwnPropertyDescriptor(
                        HTMLInputElement.prototype,
                        'value'
                    ).set;

                setter.call(input, value);

                input.dispatchEvent(
                    new Event('input', { bubbles: true })
                );

                input.dispatchEvent(
                    new Event('change', { bubbles: true })
                );
                """,
                input,
                value
            );
        }

        // Klik via JavaScript for at undgå,
        // at andre elementer blokerer knappen
        private void Save()
        {
            var button = CreateWait().Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("save-settings-button"));

                return element.Displayed && element.Enabled
                    ? element
                    : null;
            });

            ((IJavaScriptExecutor)_driver).ExecuteScript(
                """
                arguments[0].scrollIntoView({
                    block: 'center'
                });

                arguments[0].click();
                """,
                button
            );
        }

        private string WaitForMessage(string expected)
        {
            return CreateWait().Until(driver =>
            {
                var message = driver.FindElement(
                    By.Id("plant-settings-message")).Text;

                return message.Contains(expected)
                    ? message
                    : null;
            })!;
        }

        // US17 – Vis den gemte grænseværdi
        [Fact]
        public void Settings_ShouldDisplayCurrentThreshold()
        {
            OpenDashboard();

            string value =
                GetThresholdInput().GetAttribute("value")!;

            bool valid = double.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out double threshold);

            Assert.True(valid);
            Assert.InRange(threshold, 0, 100);
        }

        // US17 – Afvis ugyldige værdier
        [Theory]
        [InlineData("-5")]
        [InlineData("120")]
        public void Settings_ShouldRejectInvalidThreshold(
            string invalidValue)
        {
            OpenDashboard();

            EnterThreshold(invalidValue);
            Save();

            string message =
                WaitForMessage("mellem 0 og 100");

            Assert.Contains(
                "mellem 0 og 100",
                message);
        }

        // US17 – Gem værdien og kontrollér efter reload
        [Fact]
        public void Settings_ShouldSaveAndPersistThreshold()
        {
            OpenDashboard();

            string originalValue =
                GetThresholdInput().GetAttribute("value")!;

            string newValue =
                originalValue == "45" ? "50" : "45";

            try
            {
                EnterThreshold(newValue);

                Save();

                WaitForMessage(
                    "Grænseværdien er gemt!");

                // Indlæs siden igen
                _driver.Navigate().Refresh();

                CreateWait().Until(driver =>
                {
                    var input = driver.FindElement(
                        By.Id("moisture-threshold-input"));

                    var button = driver.FindElement(
                        By.Id("save-settings-button"));

                    return input.Displayed &&
                           button.Enabled &&
                           input.GetAttribute("value") == newValue;
                });

                Assert.Equal(
                    newValue,
                    GetThresholdInput().GetAttribute("value"));
            }
            finally
            {
                // Gendan den oprindelige værdi
                OpenDashboard();

                EnterThreshold(originalValue);

                Save();

                WaitForMessage(
                    "Grænseværdien er gemt!");
            }
        }
    }
}
