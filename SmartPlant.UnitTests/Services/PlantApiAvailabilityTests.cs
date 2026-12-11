
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Services
{
    public class PlantApiAvailabilityTests
    {
        // US22 - Perenual svarer korrekt
        [Fact]
        public async Task ValidResponse_ShouldReturnTrue()
        {
            using var client = CreateClient(
                () => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "{\"data\":[]}"
                    )
                }
            );

            var service = new PlantApiService(
                client,
                CreateConfiguration("test-key")
            );

            bool result =
                await service.CheckAvailabilityAsync();

            Assert.True(result);
        }

        // US22 - Perenual returnerer en HTTP-fejl
        [Theory]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        public async Task HttpError_ShouldReturnFalse(
            HttpStatusCode statusCode)
        {
            using var client = CreateClient(
                () => new HttpResponseMessage(statusCode)
            );

            var service = new PlantApiService(
                client,
                CreateConfiguration("test-key")
            );

            bool result =
                await service.CheckAvailabilityAsync();

            Assert.False(result);
        }

        // US22 - Ugyldigt JSON-svar
        [Fact]
        public async Task InvalidJson_ShouldReturnFalse()
        {
            using var client = CreateClient(
                () => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "{\"unexpected\":true}"
                    )
                }
            );

            var service = new PlantApiService(
                client,
                CreateConfiguration("test-key")
            );

            bool result =
                await service.CheckAvailabilityAsync();

            Assert.False(result);
        }

        // US22 - API-nøglen mangler
        [Fact]
        public async Task MissingApiKey_ShouldReturnFalse()
        {
            using var client = CreateClient(
                () => new HttpResponseMessage(HttpStatusCode.OK)
            );

            var service = new PlantApiService(
                client,
                CreateConfiguration(null)
            );

            bool result =
                await service.CheckAvailabilityAsync();

            Assert.False(result);
        }

        // US22 - Netværksfejl
        [Fact]
        public async Task NetworkError_ShouldReturnFalse()
        {
            using var client = CreateClient(
                () => throw new HttpRequestException(
                    "Simuleret netværksfejl"
                )
            );

            var service = new PlantApiService(
                client,
                CreateConfiguration("test-key")
            );

            bool result =
                await service.CheckAvailabilityAsync();

            Assert.False(result);
        }

        // Opret testkonfiguration uden rigtig API-nøgle
        private static IConfiguration CreateConfiguration(
            string? apiKey)
        {
            var values = new Dictionary<string, string?>();

            if (apiKey != null)
            {
                values["Perenual:ApiKey"] = apiKey;
            }

            return new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();
        }

        // Opret en HttpClient uden internetforbindelse
        private static HttpClient CreateClient(
            Func<HttpResponseMessage> responseFactory)
        {
            return new HttpClient(
                new FakeHttpMessageHandler(responseFactory)
            );
        }

        private sealed class FakeHttpMessageHandler
            : HttpMessageHandler
        {
            private readonly Func<HttpResponseMessage>
                _responseFactory;

            public FakeHttpMessageHandler(
                Func<HttpResponseMessage> responseFactory)
            {
                _responseFactory = responseFactory;
            }

            protected override Task<HttpResponseMessage>
                SendAsync(
                    HttpRequestMessage request,
                    CancellationToken cancellationToken)
            {
                return Task.FromResult(_responseFactory());
            }
        }
    }
}
