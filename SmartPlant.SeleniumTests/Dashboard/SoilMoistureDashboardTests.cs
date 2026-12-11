
using System.Drawing;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class SoilMoistureDashboardTests : SeleniumTestBase
    {
        private void OpenDashboard()
        {
            _driver.Navigate().GoToUrl(BaseUrl);
        }

        private IWebElement WaitForMoisture()
        {
            return _wait.Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("soil-moisture-value"));

                var text = element.Text.Trim();

                return Regex.IsMatch(
                    text, @"^\d+([,.]\d+)?\s*%$")
                    ? element
                    : null;
            })!;
        }

        // US07 - Jordfugtighed vises i procent
        [Fact]
        public void Dashboard_ShouldDisplaySoilMoisture()
        {
            OpenDashboard();

            var moisture = WaitForMoisture();

            Assert.True(moisture.Displayed);
            Assert.Contains("%", moisture.Text);
            Assert.DoesNotContain("—", moisture.Text);
        }

        // US07 - Tidspunkt for seneste måling vises
        [Fact]
        public void Dashboard_ShouldDisplayMoistureTimestamp()
        {
            OpenDashboard();

            WaitForMoisture();

            var timestamp = _wait.Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("soil-moisture-timestamp"));

                return element.Text.StartsWith("Målt:")
                    ? element
                    : null;
            });

            Assert.NotNull(timestamp);
            Assert.True(timestamp.Displayed);
        }

        // US07 - Dashboard fungerer på mobilskærm
        [Fact]
        public void Dashboard_ShouldBeResponsive()
        {
            _driver.Manage().Window.Size =
                new Size(390, 844);

            OpenDashboard();

            var moisture = WaitForMoisture();

            Assert.True(moisture.Displayed);

            var fitsScreen = (bool)(
                (IJavaScriptExecutor)_driver
            ).ExecuteScript(
                "return document.documentElement.scrollWidth " +
                "<= window.innerWidth + 2;"
            )!;

            Assert.True(
                fitsScreen,
                "Dashboardet har vandret overflow på mobil.");
        }
    }
}
