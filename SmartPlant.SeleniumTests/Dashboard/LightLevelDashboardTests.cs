
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class LightLevelDashboardTests : SeleniumTestBase
    {
        private void OpenDashboard()
        {
            _driver.Navigate().GoToUrl(BaseUrl);
        }

        private IWebElement WaitForLightLevel()
        {
            return _wait.Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("light-level-value"));

                var text = element.Text.Trim();

                return Regex.IsMatch(
                    text, @"^\d+([,.]\d+)?\s*lux$")
                    ? element
                    : null;
            })!;
        }

        // US08 - Lysniveau vises i lux
        [Fact]
        public void Dashboard_ShouldDisplayLightLevel()
        {
            OpenDashboard();

            var lightLevel = WaitForLightLevel();

            Assert.True(lightLevel.Displayed);
            Assert.Contains("lux", lightLevel.Text);
            Assert.DoesNotContain("—", lightLevel.Text);
        }

        // US08 - Lysstatus vises
        [Fact]
        public void Dashboard_ShouldDisplayLightLevelStatus()
        {
            OpenDashboard();

            WaitForLightLevel();

            var status = _wait.Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("light-level-status"));

                var text = element.Text.Trim();

                return text != "Ukendt" &&
                       !string.IsNullOrWhiteSpace(text)
                    ? element
                    : null;
            });

            Assert.NotNull(status);
            Assert.True(status.Displayed);

            var allowedStatuses = new[]
            {
                "Lavt lysniveau",
                "Passende lysniveau",
                "Højt lysniveau",
                "Afventer plantens lysgrænser",
                "Afventer planteindstillinger"
            };

            Assert.Contains(
                status.Text.Trim(),
                allowedStatuses
            );
        }
    }
}
