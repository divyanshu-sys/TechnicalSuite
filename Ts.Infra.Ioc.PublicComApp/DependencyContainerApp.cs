using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Timeout;
using System.Net;
using Ts.Client.HttpClientServices;
using Ts.DotCom.Client.AutoMapper;
using Ts.DotCom.Client.Resilience;
using WebMarkupMin.AspNetCore8;
namespace Ts.Infra.Ioc.PublicComApp
{
    public static class DependencyContainerApp
    {
        public static void AddServicesForRazorPagesApp(this IServiceCollection services, IConfiguration configuration, IWebHostEnvironment env)
        {
            #region Set MaxRequestBodySize
            var AllowedFormSize = Convert.ToInt32(configuration["AllowedFormSize"]);
            services.Configure<IISServerOptions>(options =>
            {
                options.MaxRequestBodySize = AllowedFormSize;
            });
            services.Configure<KestrelServerOptions>(options =>
            {
                options.Limits.MaxRequestBodySize = AllowedFormSize; // if not set then default value is: 30 MB
            });
            services.Configure<FormOptions>(x =>
            {
                x.ValueLengthLimit = AllowedFormSize;
                x.MultipartBodyLengthLimit = AllowedFormSize;
                x.MultipartHeadersLengthLimit = AllowedFormSize;
            });
            #endregion

            #region Lowercasing URL
            services.AddRouting(options =>
            {
                options.LowercaseUrls = true;
                options.LowercaseQueryStrings = true;
            });
            #endregion

            #region Register RazorPages
            services.AddRazorPages().AddRazorPagesOptions(config =>
            {

            }).AddXmlSerializerFormatters().AddXmlDataContractSerializerFormatters();
            #endregion

            #region Registering for Compressing Html, Css, Js
            services.AddWebMarkupMin(options =>
            {
                options.AllowMinificationInDevelopmentEnvironment = true;
                options.AllowCompressionInDevelopmentEnvironment = true;
                options.DisablePoweredByHttpHeaders = true;
            }).AddHtmlMinification(options =>
            {
                options.MinificationSettings.RemoveOptionalEndTags = false;
                options.MinificationSettings.AttributeQuotesRemovalMode = WebMarkupMin.Core.HtmlAttributeQuotesRemovalMode.KeepQuotes;
                options.MinificationSettings.EmptyTagRenderMode = WebMarkupMin.Core.HtmlEmptyTagRenderMode.SpaceAndSlash;
                options.MinificationSettings.WhitespaceMinificationMode = WebMarkupMin.Core.WhitespaceMinificationMode.Aggressive;
                options.MinificationSettings.MinifyEmbeddedJsCode = true;
                options.MinificationSettings.MinifyEmbeddedCssCode = true;
            }).AddHttpCompression();
            #endregion

            #region Configure Antiforgery
            services.AddAntiforgery(o =>
            {
                o.HeaderName = "XSRF-TOKEN";
                o.Cookie.Domain = configuration["Domain"];
                o.Cookie.HttpOnly = true;
                o.Cookie.IsEssential = true;
                o.Cookie.Name = configuration["AntiforgeryName"];
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                o.Cookie.Path = "/";
                o.Cookie.SameSite = SameSiteMode.None;
            });
            #endregion

            #region Register AutoMapper
            services.AddSingleton(AutoMapperConfigurationApp.RegisterAutoMapperProfilesApp().CreateMapper());
            #endregion

            #region Register HttpClient
            services.AddHttpContextAccessor();
            services.Configure<DotComResilienceSetting>(configuration.GetSection(nameof(DotComResilienceSetting)));
            services.AddHttpClient<IHttpPublicService, HttpPublicService>().AddResilience();
            #endregion
        }

        private static IHttpClientBuilder AddResilience(this IHttpClientBuilder httpClientBuilder)
        {
            httpClientBuilder.AddResilienceHandler("webapi-request", static (builder, context) =>
            {
                var policy = context.ServiceProvider.GetRequiredService<IOptions<DotComResilienceSetting>>().Value.Rest.WebApi;

                var logger = context.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Resilience.WebApi");

                // Outer: Retry
                builder.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = policy.RetryCount,
                    Delay = TimeSpan.FromSeconds(policy.RetryDelayInSeconds),
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    ShouldHandle = static args => ValueTask.FromResult(ShouldHandleOutcomeRetry(args.Outcome)),
                    OnRetry = args =>
                    {
                        logger.LogWarning($"WebApi request RETRYING. Attempt: {args.AttemptNumber + 1}. Reason: {args.Outcome.Exception?.Message ?? args.Outcome.Result?.StatusCode.ToString()}");
                        return ValueTask.CompletedTask;
                    }
                });

                // Inner: Circuit Breaker (closer to the actual HTTP call)
                builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = policy.FailureRatio,
                    MinimumThroughput = policy.MinimumThroughput,
                    SamplingDuration = TimeSpan.FromSeconds(policy.SamplingDurationSeconds),
                    BreakDuration = TimeSpan.FromSeconds(policy.BreakDurationSeconds),
                    ShouldHandle = static args => ValueTask.FromResult(ShouldHandleOutcomeCircuitBreaker(args.Outcome)),
                    OnOpened = args =>
                    {
                        logger.LogWarning(
                            $"WebApi circuit OPENED for {args.BreakDuration}. Reason: {args.Outcome.Exception?.Message ?? args.Outcome.Result?.StatusCode.ToString()}");
                        return ValueTask.CompletedTask;
                    },
                    OnHalfOpened = _ =>
                    {
                        logger.LogWarning("WebApi circuit is HALF-OPEN (testing).");
                        return ValueTask.CompletedTask;
                    },
                    OnClosed = _ =>
                    {
                        logger.LogInformation("WebApi circuit CLOSED (service recovered).");
                        return ValueTask.CompletedTask;
                    }
                });
            });

            return httpClientBuilder;
        }

        private static bool ShouldHandleOutcomeCircuitBreaker(Outcome<HttpResponseMessage> outcome)
        {
            if (outcome.Exception is HttpRequestException or TimeoutRejectedException)
                return true;

            if (outcome.Result is not { } response)
                return false;

            var status = response.StatusCode;
            return status == HttpStatusCode.RequestTimeout
                || status == HttpStatusCode.TooManyRequests
                || (int)status >= 500;
        }

        private static bool ShouldHandleOutcomeRetry(Outcome<HttpResponseMessage> outcome)
        {
            if (outcome.Result is not { } response)
                return false;

            var status = response.StatusCode;
            return status == HttpStatusCode.TooManyRequests
                || (int)status >= 500;
        }
    }
}