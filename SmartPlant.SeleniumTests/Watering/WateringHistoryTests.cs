
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using System.Text.RegularExpressions;
using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class WateringHistoryTests : SeleniumTestBase
    {
        private void OpenDashboard()
        {
            _driver.Navigate().GoToUrl(BaseUrl);
        }

        private IReadOnlyCollection<IWebElement> WaitForEvents()
        {
            var wait = new WebDriverWait(
                _driver,
                TimeSpan.FromSeconds(20));

            return wait.Until(driver =>
            {
                var events = driver.FindElements(
                    By.CssSelector(
                        "#watering-history [data-watering-event]"));

                return events.Count > 0 ? events : null;
            })!;
        }

        // US15 – Gemte vandinger vises på dashboardet
        [Fact]
        public void History_ShouldDisplayWateringEvents()
        {
            OpenDashboard();

            var events = WaitForEvents();

            Assert.NotEmpty(events);
            Assert.Contains("Varighed:", events.First().Text);
        }

        // US15 – Dato, tidspunkt og type vises
        [Fact]
        public void History_ShouldDisplayWateringDetails()
        {
            OpenDashboard();

            var events = WaitForEvents();
            var first = events.First();

            Assert.Contains("Automatisk", first.Text);

            var timestamp = first.FindElement(
                By.TagName("strong")).Text;

            Assert.Matches(
                @"\d{2}\.\d{2}\.\d{4},?\s+\d{2}[.:]\d{2}[.:]\d{2}",
                timestamp);
        }

        // US15 – Nyeste vanding vises først
        [Fact]
        public void History_ShouldShowNewestFirst()
        {
            OpenDashboard();

            var events = WaitForEvents();

            var timestamps = events
                .Select(e => e.FindElement(
                    By.TagName("strong")).Text)
                .ToList();

            string SortKey(string value)
            {
                var match = Regex.Match(value,
                    @"(?<day>\d{2})\.(?<month>\d{2})\.(?<year>\d{4}),?\s+" +
                    @"(?<hour>\d{2})[.:](?<min>\d{2})[.:](?<sec>\d{2})");

                Assert.True(match.Success,
                    $"Ugyldigt tidspunkt: {value}");

                return
                    match.Groups["year"].Value +
                    match.Groups["month"].Value +
                    match.Groups["day"].Value +
                    match.Groups["hour"].Value +
                    match.Groups["min"].Value +
                    match.Groups["sec"].Value;
            }

            var actual = timestamps.Select(SortKey).ToList();
            var expected = actual
                .OrderByDescending(x => x)
                .ToList();

            Assert.Equal(expected, actual);
        }
    }
}
