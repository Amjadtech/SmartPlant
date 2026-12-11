
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class LightLevelChartTests : SeleniumTestBase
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
                        'light-level-chart'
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

        // US14 – Historiske lysmålinger vises
        [Fact]
        public void Chart_ShouldDisplayHistoricalLightLevels()
        {
            OpenDashboard();
            WaitForChartWithData();

            var canvas = _driver.FindElement(
                By.Id("light-level-chart"));

            Assert.True(canvas.Displayed);
        }

        // US14 – Grafen har tidsakse
        [Fact]
        public void Chart_ShouldDisplayTimeAxis()
        {
            OpenDashboard();
            WaitForChartWithData();

            var js = (IJavaScriptExecutor)_driver;

            var axisTitle = js.ExecuteScript(@"
                const chart = Chart.getChart(
                    document.getElementById('light-level-chart')
                );

                return chart.options.scales.x.title.text;
            ");

            Assert.Equal("Tidspunkt", axisTitle);
        }

        // US14 – Besked når der ikke findes data
        [Fact]
        public void Chart_ShouldDisplayMessage_WhenNoData()
        {
            OpenDashboard();

            var js = (IJavaScriptExecutor)_driver;

            // Vælg en periode uden målinger
            js.ExecuteScript(@"
                const values = [
                    ['light-history-from', '2099-01-01'],
                    ['light-history-to', '2099-01-02']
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
                By.Id("light-history-load"));

            // Samme løsning som vi brugte i US13
            // for at undgå ElementClickInterceptedException.
            js.ExecuteScript(
                "arguments[0].scrollIntoView({block: 'center'});",
                button
            );

            CreateWait().Until(driver =>
                button.Displayed && button.Enabled
            );

            js.ExecuteScript(
                "arguments[0].click();",
                button
            );

            var message = CreateWait().Until(driver =>
            {
                var element = driver.FindElement(
                    By.Id("light-level-no-data"));

                return element.Displayed
                    ? element
                    : null;
            });

            Assert.NotNull(message);

            Assert.Contains(
                "Ingen historiske lysmålinger",
                message.Text);
        }
    }
}
