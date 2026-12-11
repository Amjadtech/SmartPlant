
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

using Xunit;

namespace SmartPlant.SeleniumTests.Dashboard
{
    public class WaterTankAlertTests
    {
        private const string ApiUrl =
            "https://localhost:7246";

        private const string FrontendUrl =
            "http://127.0.0.1:5501/index.html";

        // ==========================================
        // US24 - Test tom og fyldt vandbeholder
        // ==========================================
        [Fact]
        public async Task WaterTankAlert_ShouldHandleAllStates()
        {
            // Kun til lokal test med udviklingscertifikat
            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback =
                    HttpClientHandler
                        .DangerousAcceptAnyServerCertificateValidator
            };

            using var client = new HttpClient(handler)
            {
                BaseAddress = new Uri(ApiUrl)
            };

            var options = new ChromeOptions();

            options.AddArgument(
                "--disable-background-timer-throttling");

            options.AddArgument(
                "--disable-backgrounding-occluded-windows");

            options.AddArgument(
                "--disable-renderer-backgrounding");

            using var driver = new ChromeDriver(options);

            var wait = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(45)
            );

            wait.PollingInterval =
                TimeSpan.FromMilliseconds(500);

            try
            {
                // ==================================
                // TEST 1 - Vandbeholderen er tom
                // ==================================
                await SendWaterTankStatusAsync(client, true);

                await WaitForApiStatusAsync(client, true);

                driver.Navigate().GoToUrl(FrontendUrl);

                bool alertVisible = wait.Until(browser =>
                    IsWaterTankAlertVisible(browser)
                );

                Assert.True(
                    alertVisible,
                    "US24: Advarslen skal vises ved tom vandbeholder."
                );

                // ==================================
                // TEST 2 - Vandbeholderen har vand
                // ==================================
                await SendWaterTankStatusAsync(client, false);

                await WaitForApiStatusAsync(client, false);

                // Kontrollér at Vue skjuler advarslen.
                // Vi genindlæser IKKE hjemmesiden.
                bool alertHidden = false;

                try
                {
                    alertHidden = wait.Until(browser =>
                        AreAllWaterTankAlertsHidden(browser)
                    );
                }
                catch (WebDriverTimeoutException)
                {
                    // Hent diagnosticering nedenfor
                }

                if (!alertHidden)
                {
                    string backend =
                        await client.GetStringAsync("/api/status");

                    string browserInfo = Convert.ToString(
                        ((IJavaScriptExecutor)driver)
                            .ExecuteScript(@"
                                const elements =
                                    Array.from(
                                        document.querySelectorAll(
                                            '#water-tank-alert'
                                        )
                                    );

                                return JSON.stringify(
                                    elements.map(element => ({
                                        display:
                                            getComputedStyle(element).display,
                                        visibility:
                                            getComputedStyle(element).visibility,
                                        rectangles:
                                            element.getClientRects().length
                                    }))
                                );
                            ")
                    ) ?? "";

                    Assert.True(
                        false,
                        "US24: Advarslen blev ikke skjult.\n" +
                        "Backend: " + backend + "\n" +
                        "Browser: " + browserInfo
                    );
                }

                Assert.True(
                    alertHidden,
                    "US24: Vandbeholderadvarslen skal forsvinde."
                );
            }
            finally
            {
                // Gendan status efter testen
                await SendWaterTankStatusAsync(client, false);
            }
        }

        // ==========================================
        // Er advarslen synlig i browseren?
        // ==========================================
        private static bool IsWaterTankAlertVisible(
            IWebDriver driver)
        {
            var javascript = (IJavaScriptExecutor)driver;

            return (bool)javascript.ExecuteScript(@"
                const elements = Array.from(
                    document.querySelectorAll(
                        '#water-tank-alert'
                    )
                );

                return elements.some(element => {
                    const style = getComputedStyle(element);

                    return style.display !== 'none'
                        && style.visibility !== 'hidden'
                        && element.getClientRects().length > 0;
                });
            ");
        }

        // ==========================================
        // Er alle vandbeholderadvarsler skjult?
        // ==========================================
        private static bool AreAllWaterTankAlertsHidden(
            IWebDriver driver)
        {
            var javascript = (IJavaScriptExecutor)driver;

            return (bool)javascript.ExecuteScript(@"
                const elements = Array.from(
                    document.querySelectorAll(
                        '#water-tank-alert'
                    )
                );

                if (elements.length === 0) {
                    return false;
                }

                return elements.every(element => {
                    const style = getComputedStyle(element);

                    return style.display === 'none'
                        || style.visibility === 'hidden'
                        || element.getClientRects().length === 0;
                });
            ");
        }

        // ==========================================
        // Send status til C# REST API
        // ==========================================
        private static async Task SendWaterTankStatusAsync(
            HttpClient client,
            bool isEmpty)
        {
            var status = new
            {
                isWaterTankEmpty = isEmpty,
                isPumpRunning = false,
                isGrowLightOn = false,
                isSoilSensorConnected = true,
                isLightSensorConnected = true,
                updatedAt = DateTimeOffset.UtcNow
            };

            using var response = await client.PostAsJsonAsync(
                "/api/devicestatus",
                status
            );

            response.EnsureSuccessStatusCode();
        }

        // ==========================================
        // Vent på at backend har korrekt status
        // ==========================================
        private static async Task WaitForApiStatusAsync(
            HttpClient client,
            bool expected)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                using var response =
                    await client.GetAsync("/api/status");

                response.EnsureSuccessStatusCode();

                using var document =
                    JsonDocument.Parse(
                        await response.Content.ReadAsStringAsync()
                    );

                var value = document.RootElement
                    .GetProperty("isWaterTankEmpty");

                bool matches = expected
                    ? value.ValueKind == JsonValueKind.True
                    : value.ValueKind == JsonValueKind.False;

                if (matches)
                {
                    return;
                }

                await Task.Delay(500);
            }

            Assert.True(
                false,
                $"US24: Backend returnerede ikke " +
                $"isWaterTankEmpty = {expected}."
            );
        }
    }
}
