
using System;
using System.Linq;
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
    public class SystemAlertsTests
    {
        private const string ApiUrl =
            "https://localhost:7246";

        private const string FrontendUrl =
            "http://127.0.0.1:5501/index.html";

        // ==========================================
        // US20 - Advarsel vises og forsvinder
        // ==========================================
        [Fact]
        public async Task SoilMoistureAlert_ShouldAppearAndDisappear()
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

            using var driver = new ChromeDriver();

            driver.Navigate().GoToUrl(FrontendUrl);

            var wait = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(25)
            );

            try
            {
                // TEST 1 - Lav jordfugtighed
                await SendSensorReadingAsync(client, 25);

                await WaitForApiStatusAsync(
                    client,
                    true
                );

                bool alertVisible = wait.Until(browser =>
                    browser.FindElements(
                        By.Id("soil-moisture-alert")
                    ).Any(element => element.Displayed)
                );

                Assert.True(
                    alertVisible,
                    "Advarslen skal vises ved 25 % jordfugtighed."
                );

                // TEST 2 - Normal jordfugtighed
                await SendSensorReadingAsync(client, 70);

                await WaitForApiStatusAsync(
                    client,
                    false
                );

                bool alertHidden = wait.Until(browser =>
                    browser.FindElements(
                        By.Id("soil-moisture-alert")
                    ).All(element => !element.Displayed)
                );

                Assert.True(
                    alertHidden,
                    "Advarslen skal forsvinde ved 70 % jordfugtighed."
                );

                bool normalStatusVisible = wait.Until(browser =>
                    browser.FindElements(
                        By.Id("soil-moisture-ok")
                    ).Any(element => element.Displayed)
                );

                Assert.True(
                    normalStatusVisible,
                    "Normal status skal vises ved 70 % jordfugtighed."
                );
            }
            finally
            {
                await SendSensorReadingAsync(client, 70);
            }
        }

        // ==========================================
        // US21 - Mistet sensorforbindelse
        // ==========================================
        [Fact]
        public async Task SensorConnectionAlert_ShouldAppearAndDisappear()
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

            using var driver = new ChromeDriver();

            driver.Navigate().GoToUrl(FrontendUrl);

            var wait = new WebDriverWait(
                driver,
                TimeSpan.FromSeconds(20)
            );

            try
            {
                // ==================================
                // TEST 1 - Sensorforbindelse aktiv
                // ==================================
                await SendSensorReadingAsync(client, 70);

                await WaitForSensorConnectionStatusAsync(
                    client,
                    false,
                    TimeSpan.FromSeconds(10)
                );

                bool alertInitiallyHidden = wait.Until(browser =>
                {
                    var elements = browser.FindElements(
                        By.Id("sensor-connection-alert")
                    );

                    return elements.Count == 1 &&
                           !elements[0].Displayed;
                });

                Assert.True(
                    alertInitiallyHidden,
                    "Sensoradvarslen skal være skjult ved aktiv forbindelse."
                );

                // ==================================
                // TEST 2 - Sensorforbindelse mistet
                // ==================================

                // Vi sender ikke flere målinger.
                // API'et skal opdage, at den seneste
                // måling er blevet for gammel.
                await WaitForSensorConnectionStatusAsync(
                    client,
                    true,
                    TimeSpan.FromSeconds(60)
                );

                bool alertVisible = wait.Until(browser =>
                    browser.FindElements(
                        By.Id("sensor-connection-alert")
                    ).Any(element => element.Displayed)
                );

                Assert.True(
                    alertVisible,
                    "Den røde sensoradvarsel skal vises, når forbindelsen mistes."
                );

                // ==================================
                // TEST 3 - Sensorforbindelse genetableret
                // ==================================
                await SendSensorReadingAsync(client, 70);

                await WaitForSensorConnectionStatusAsync(
                    client,
                    false,
                    TimeSpan.FromSeconds(10)
                );

                bool alertHidden = wait.Until(browser =>
                {
                    var elements = browser.FindElements(
                        By.Id("sensor-connection-alert")
                    );

                    return elements.Count == 1 &&
                           !elements[0].Displayed;
                });

                Assert.True(
                    alertHidden,
                    "Sensoradvarslen skal forsvinde, når forbindelsen genetableres."
                );
            }
            finally
            {
                // Efterlad en frisk sensormåling
                await SendSensorReadingAsync(client, 70);
            }
        }

        // ==========================================
        // Fælles hjælpemetode - Send sensormåling
        // ==========================================
        private static async Task SendSensorReadingAsync(
            HttpClient client,
            double moisture)
        {
            var reading = new
            {
                soilMoisturePercent = moisture,
                lightLevelLux = 1200,
                recordedAt = DateTimeOffset.UtcNow
            };

            using var response = await client.PostAsJsonAsync(
                "/api/sensorreadings",
                reading
            );

            response.EnsureSuccessStatusCode();
        }

        // ==========================================
        // US20 - Vent på jordfugtighedsstatus
        // ==========================================
        private static async Task WaitForApiStatusAsync(
            HttpClient client,
            bool expected)
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                using var response = await client.GetAsync(
                    "/api/status"
                );

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync()
                );

                var status = document.RootElement
                    .GetProperty("isSoilMoistureCritical");

                bool matches = expected
                    ? status.ValueKind == JsonValueKind.True
                    : status.ValueKind == JsonValueKind.False;

                if (matches)
                {
                    return;
                }

                await Task.Delay(250);
            }

            Assert.True(
                false,
                "API'et returnerede ikke den forventede jordfugtighedsstatus."
            );
        }

        // ==========================================
        // US21 - Vent på sensorforbindelsesstatus
        // ==========================================
        private static async Task WaitForSensorConnectionStatusAsync(
            HttpClient client,
            bool expected,
            TimeSpan timeout)
        {
            DateTimeOffset deadline =
                DateTimeOffset.UtcNow.Add(timeout);

            while (DateTimeOffset.UtcNow < deadline)
            {
                using var response = await client.GetAsync(
                    "/api/status"
                );

                response.EnsureSuccessStatusCode();

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync()
                );

                var status = document.RootElement
                    .GetProperty("isSensorConnectionLost");

                bool matches = expected
                    ? status.ValueKind == JsonValueKind.True
                    : status.ValueKind == JsonValueKind.False;

                if (matches)
                {
                    return;
                }

                await Task.Delay(1000);
            }

            Assert.True(
                false,
                $"US21: API'et returnerede ikke isSensorConnectionLost = {expected}."
            );
        }
    }
}
