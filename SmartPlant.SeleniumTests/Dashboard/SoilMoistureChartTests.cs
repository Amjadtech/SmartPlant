
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class SoilMoistureChartTests : SeleniumTestBase
    {
        private WebDriverWait CreateWait()
        {
            return new WebDriverWait(
                _driver,
                TimeSpan.FromSeconds(20));
        }

        private void OpenDashboard()
        {
            _driver.Navigate().GoToUrl(BaseUrl);
        }

        private void WaitForChartWithData()
        {
            CreateWait().Until(driver =>
            {
                var js = (IJavaScriptExecutor)driver;

                var result = js.ExecuteScript(@"
                    const canvas = document.getElementById(
                        'soil-moisture-chart'
                    );

                    const chart = canvas && Chart.getChart(canvas);

                    return Boolean(
                        chart &&
                        chart.data.datasets.length > 0 &&
                        chart.data.datasets[0].data.length > 0
                    );
                ");

                return result is bool ready && ready;
            });
        }

        // US13 - Historiske jordfugtighedsmålinger vises
        [Fact]
        public void Chart_ShouldDisplayHistoricalMoisture()
        {
            OpenDashboard();
            WaitForChartWithData();

            var canvas = _driver.FindElement(
                By.Id("soil-moisture-chart"));

            Assert.True(canvas.Displayed);
        }

        // US13 - Grafen har en tidsakse
        [Fact]
        public void Chart_ShouldDisplayTimeAxis()
        {
            OpenDashboard();
            WaitForChartWithData();

            var js = (IJavaScriptExecutor)_driver;

            var axisTitle = js.ExecuteScript(@"
                const chart = Chart.getChart(
                    document.getElementById('soil-moisture-chart')
                );

                return chart.options.scales.x.title.text;
            ");

            Assert.Equal("Tidspunkt", axisTitle);
        }

        // US13 - Vis besked, hvis perioden er uden data
        [Fact]
        public void Chart_ShouldDisplayMessage_WhenNoData()
        {
            OpenDashboard();

            // Vælg en periode langt ude i fremtiden.
            var js = (IJavaScriptExecutor)_driver;

            js.ExecuteScript(@"
                const values = [
                    ['soil-history-from', '2099-01-01'],
                    ['soil-history-to', '2099-01-02']
                ];

                for (const [id, value] of values) {
                    const input = document.getElementById(id);

                    input.value = value;

                    input.dispatchEvent(
                        new Event('input', { bubbles: true })
                    );

                    input.dispatchEvent(
                        new Event('change', { bubbles: true })
                    );
                }
            ");

            var button = _driver.FindElement(
                By.Id("soil-history-load"));

            ((IJavaScriptExecutor)_driver).ExecuteScript(
                "arguments[0].scrollIntoView({block: 'center'});",
                button
            );

            _wait.Until(driver =>
                button.Displayed && button.Enabled
            );

            ((IJavaScriptExecutor)_driver).ExecuteScript(
                  "arguments[0].click();",
                   button
);

            var message = CreateWait().Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("soil-moisture-no-data"));

                return element.Displayed
                    ? element
                    : null;
            });

            Assert.NotNull(message);
            Assert.Contains(
                "Ingen historiske",
                message.Text);
        }
    }
}
