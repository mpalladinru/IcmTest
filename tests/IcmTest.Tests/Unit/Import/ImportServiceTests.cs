using System.Net;
using IcmTest.Application;
using IcmTest.Application.Features.Import;
using IcmTest.Application.Health;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;

namespace IcmTest.Tests.Unit.Import;

public class ImportServiceTests
{
	private static ImportSettings CreateSettings(string[] blockChains, int maxBatchSize = 10, Dictionary<TimeSpan, int>? rateLimits = null) => new()
	{
		BlockChains = blockChains,
		MaxBatchSize = maxBatchSize,
		RateLimits = rateLimits ?? new Dictionary<TimeSpan, int> { [TimeSpan.FromMilliseconds(20)] = 1 },
	};

	private static Mock<IMediator> CreateMediatorMock(IList<CommonBlockData>? historyResult = null)
	{
		var mediatorMock = new Mock<IMediator>();
		mediatorMock
			.Setup(m => m.Send(It.IsAny<GetBlockHistoryQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(historyResult ?? []);
		mediatorMock
			.Setup(m => m.Send(It.IsAny<SaveBlockCommand>(), It.IsAny<CancellationToken>()))
			.Returns(Task.CompletedTask);
		return mediatorMock;
	}

	private static Mock<HttpMessageHandler> CreateHandlerMock(Func<HttpRequestMessage, HttpResponseMessage> responseFactory, List<string>? capturedRequestUris = null)
	{
		var handlerMock = new Mock<HttpMessageHandler>();
		handlerMock
			.Protected()
			.Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
			.Returns<HttpRequestMessage, CancellationToken>((request, _) =>
			{
				capturedRequestUris?.Add(request.RequestUri!.ToString());
				return Task.FromResult(responseFactory(request));
			});
		return handlerMock;
	}

	private static HttpClient CreateHttpClient(Mock<HttpMessageHandler> handlerMock) =>
		new(handlerMock.Object) { BaseAddress = new Uri("https://example.test/") };

	private static void VerifyLog(Mock<ILogger<ImportService>> loggerMock, LogLevel level, string expectedSubstring, Times times)
	{
		loggerMock.Verify(
			l => l.Log(
				level,
				It.IsAny<EventId>(),
				It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains(expectedSubstring, StringComparison.Ordinal)),
				It.IsAny<Exception>(),
				It.Is<Func<It.IsAnyType, Exception?, string>>((_, _) => true)),
			times);
	}

	private static ImportService CreateService(
		ImportSettings settings,
		Mock<IMediator> mediatorMock,
		HttpClient httpClient,
		Mock<ILogger<ImportService>>? loggerMock = null,
		Mock<IDistributedCache>? cacheMock = null,
		ImportHealthState? healthState = null) =>
		new(
			(loggerMock ?? new Mock<ILogger<ImportService>>()).Object,
			httpClient,
			(cacheMock ?? new Mock<IDistributedCache>()).Object,
			mediatorMock.Object,
			settings,
			healthState ?? new ImportHealthState());

	private static async Task RunBrieflyAsync(ImportService service, int delayMilliseconds = 150)
	{
		using var cts = new CancellationTokenSource();
		await service.StartAsync(cts.Token);
		await Task.Delay(delayMilliseconds);
		await service.StopAsync(CancellationToken.None);
	}

	[Fact]
	public void Constructor_ValidSettings_LogsStartupWithCalculatedTimeout()
	{
		var rateLimits = new Dictionary<TimeSpan, int> { [TimeSpan.FromSeconds(1)] = 10 };
		var settings = CreateSettings(["BTC.main"], rateLimits: rateLimits);
		var loggerMock = new Mock<ILogger<ImportService>>();
		using var httpClient = CreateHttpClient(CreateHandlerMock(_ => new HttpResponseMessage(HttpStatusCode.OK)));

		var expectedTimeout = TimeSpan.FromMilliseconds(rateLimits.Max(v => (int)v.Key.TotalMilliseconds / v.Value));

		_ = CreateService(settings, CreateMediatorMock(), httpClient, loggerMock);

		VerifyLog(loggerMock, LogLevel.Information, "Import service started with timeout", Times.Once());
		VerifyLog(loggerMock, LogLevel.Information, expectedTimeout.ToString(), Times.Once());
	}

	[Fact]
	public void Constructor_MultipleRateLimitEntries_SelectsMaximumComputedTimeout()
	{
		var rateLimits = new Dictionary<TimeSpan, int>
		{
			[TimeSpan.FromSeconds(1)] = 10, // 100ms
			[TimeSpan.FromSeconds(4)] = 2, // 2000ms - this one should be chosen
		};
		var settings = CreateSettings(["BTC.main"], rateLimits: rateLimits);
		var loggerMock = new Mock<ILogger<ImportService>>();
		using var httpClient = CreateHttpClient(CreateHandlerMock(_ => new HttpResponseMessage(HttpStatusCode.OK)));

		var expectedTimeout = TimeSpan.FromMilliseconds(2000);

		_ = CreateService(settings, CreateMediatorMock(), httpClient, loggerMock);

		VerifyLog(loggerMock, LogLevel.Information, expectedTimeout.ToString(), Times.Once());
	}

	[Fact]
	public void Constructor_EmptyRateLimits_ThrowsInvalidOperationException()
	{
		var settings = CreateSettings(["BTC.main"], rateLimits: []);
		using var httpClient = CreateHttpClient(CreateHandlerMock(_ => new HttpResponseMessage(HttpStatusCode.OK)));

		Assert.Throws<InvalidOperationException>(() =>
			CreateService(settings, CreateMediatorMock(), httpClient));
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_SuccessfulSingleBlockResponseWithNewHash_UpdatesCacheAndReportsHealthy()
	{
		var settings = CreateSettings(["BTC.main"]);
		var mediatorMock = CreateMediatorMock();
		var cacheMock = new Mock<IDistributedCache>();
		var healthState = new ImportHealthState();
		var loggerMock = new Mock<ILogger<ImportService>>();
		var requestedUris = new List<string>();

		const string json = """{"name":"BTC","hash":"AABBCC"}""";
		using var httpClient = CreateHttpClient(CreateHandlerMock(
			_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) },
			requestedUris));

		var service = CreateService(settings, mediatorMock, httpClient, loggerMock, cacheMock, healthState);

		await RunBrieflyAsync(service);

		Assert.Contains(requestedUris, u => u.EndsWith("btc/main", StringComparison.Ordinal));
		Assert.False(healthState.IsDegraded);

		cacheMock.Verify(
			c => c.Set("BTC", It.Is<byte[]>(b => b.SequenceEqual(Convert.FromHexString("AABBCC"))), It.IsAny<DistributedCacheEntryOptions>()),
			Times.AtLeastOnce());

		mediatorMock.Verify(
			m => m.Send(It.Is<SaveBlockCommand>(c => c.BlockName == "BTC"), It.IsAny<CancellationToken>()),
			Times.AtLeastOnce());

		mediatorMock.Verify(
			m => m.Send(It.Is<GetBlockHistoryQuery>(q => q.BlockName == "BTC.main" && q.Depth == 1), It.IsAny<CancellationToken>()),
			Times.AtLeastOnce());

		VerifyLog(loggerMock, LogLevel.Information, "New block for", Times.AtLeastOnce());
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_SuccessfulBatchResponseWithMultipleBlocks_ProcessesAllArrayEntries()
	{
		var settings = CreateSettings(["BTC.main", "LTC.main"]);
		var mediatorMock = CreateMediatorMock();
		var healthState = new ImportHealthState();
		var requestedUris = new List<string>();

		const string json = """[{"name":"BTC","hash":"AA"},{"name":"LTC","hash":"BB"}]""";
		using var httpClient = CreateHttpClient(CreateHandlerMock(
			_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) },
			requestedUris));

		var service = CreateService(settings, mediatorMock, httpClient, healthState: healthState);

		await RunBrieflyAsync(service);

		Assert.Contains(requestedUris, u => u.EndsWith("btc;ltc/main", StringComparison.Ordinal));
		Assert.False(healthState.IsDegraded);

		mediatorMock.Verify(
			m => m.Send(It.Is<SaveBlockCommand>(c => c.BlockName == "BTC"), It.IsAny<CancellationToken>()),
			Times.AtLeastOnce());
		mediatorMock.Verify(
			m => m.Send(It.Is<SaveBlockCommand>(c => c.BlockName == "LTC"), It.IsAny<CancellationToken>()),
			Times.AtLeastOnce());
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_HashUnchanged_LogsNoNewBlockAndNeverSaves()
	{
		var settings = CreateSettings(["BTC.main"]);
		var mediatorMock = CreateMediatorMock();
		var cacheMock = new Mock<IDistributedCache>();
		cacheMock.Setup(c => c.Get("BTC")).Returns(Convert.FromHexString("AABBCC"));
		var healthState = new ImportHealthState();
		var loggerMock = new Mock<ILogger<ImportService>>();

		const string json = """{"name":"BTC","hash":"AABBCC"}""";
		using var httpClient = CreateHttpClient(CreateHandlerMock(
			_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) }));

		var service = CreateService(settings, mediatorMock, httpClient, loggerMock, cacheMock, healthState);

		await RunBrieflyAsync(service);

		Assert.False(healthState.IsDegraded);
		mediatorMock.Verify(m => m.Send(It.IsAny<SaveBlockCommand>(), It.IsAny<CancellationToken>()), Times.Never());
		VerifyLog(loggerMock, LogLevel.Information, "No new blocks for", Times.AtLeastOnce());
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_RateLimitResponse429_ReportsDegradedWithRateLimitReason()
	{
		var settings = CreateSettings(["BTC.main"]);
		var mediatorMock = CreateMediatorMock();
		var healthState = new ImportHealthState();
		var loggerMock = new Mock<ILogger<ImportService>>();

		using var httpClient = CreateHttpClient(CreateHandlerMock(
			_ => new HttpResponseMessage((HttpStatusCode)429)));

		var service = CreateService(settings, mediatorMock, httpClient, loggerMock, healthState: healthState);

		await RunBrieflyAsync(service);

		Assert.True(healthState.IsDegraded);
		Assert.NotNull(healthState.Reason);
		Assert.Contains("Rate limit exceeded", healthState.Reason, StringComparison.Ordinal);
		Assert.Contains("BTC/main", healthState.Reason, StringComparison.Ordinal);

		VerifyLog(loggerMock, LogLevel.Warning, "Rate limit exceeded", Times.AtLeastOnce());
		mediatorMock.Verify(m => m.Send(It.IsAny<SaveBlockCommand>(), It.IsAny<CancellationToken>()), Times.Never());
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_ErrorResponseNon429_ReportsDegradedWithFetchFailureReason()
	{
		var settings = CreateSettings(["BTC.main"]);
		var mediatorMock = CreateMediatorMock();
		var healthState = new ImportHealthState();
		var loggerMock = new Mock<ILogger<ImportService>>();

		using var httpClient = CreateHttpClient(CreateHandlerMock(
			_ => new HttpResponseMessage(HttpStatusCode.InternalServerError)));

		var service = CreateService(settings, mediatorMock, httpClient, loggerMock, healthState: healthState);

		await RunBrieflyAsync(service);

		Assert.True(healthState.IsDegraded);
		Assert.NotNull(healthState.Reason);
		Assert.Contains("Failed to fetch blocks for", healthState.Reason, StringComparison.Ordinal);
		Assert.Contains("InternalServerError", healthState.Reason, StringComparison.Ordinal);

		VerifyLog(loggerMock, LogLevel.Error, "Failed to fetch blocks for", Times.AtLeastOnce());
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_ExceptionDuringBlockProcessing_ReportsDegradedWithExceptionMessage()
	{
		var settings = CreateSettings(["BTC.main"]);
		var mediatorMock = CreateMediatorMock();
		var healthState = new ImportHealthState();
		var loggerMock = new Mock<ILogger<ImportService>>();

		// "ZZ" is not a valid hex string, so Convert.FromHexString will throw during processing.
		const string json = """{"name":"BTC","hash":"ZZ"}""";
		using var httpClient = CreateHttpClient(CreateHandlerMock(
			_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) }));

		var service = CreateService(settings, mediatorMock, httpClient, loggerMock, healthState: healthState);

		await RunBrieflyAsync(service);

		Assert.True(healthState.IsDegraded);
		Assert.NotNull(healthState.Reason);
		Assert.Contains("Failed to process blocks for", healthState.Reason, StringComparison.Ordinal);
		Assert.Contains("BTC/main", healthState.Reason, StringComparison.Ordinal);

		VerifyLog(loggerMock, LogLevel.Error, "Failed to process blocks for", Times.AtLeastOnce());
	}

	[Fact(Timeout = 5000)]
	public async Task ExecuteAsync_MultipleBranches_RequestsSeparateBatchUrlForEachBranch()
	{
		var settings = CreateSettings(["BTC.main", "ETH.test"]);
		var mediatorMock = CreateMediatorMock();
		var healthState = new ImportHealthState();
		var requestedUris = new List<string>();

		using var httpClient = CreateHttpClient(CreateHandlerMock(
			request =>
			{
				var json = request.RequestUri!.ToString().Contains("btc/main", StringComparison.Ordinal)
					? """{"name":"BTC","hash":"AA"}"""
					: """{"name":"ETH","hash":"BB"}""";
				return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) };
			},
			requestedUris));

		var service = CreateService(settings, mediatorMock, httpClient, healthState: healthState);

		await RunBrieflyAsync(service);

		Assert.Contains(requestedUris, u => u.EndsWith("btc/main", StringComparison.Ordinal));
		Assert.Contains(requestedUris, u => u.EndsWith("eth/test", StringComparison.Ordinal));
		Assert.False(healthState.IsDegraded);

		mediatorMock.Verify(
			m => m.Send(It.Is<SaveBlockCommand>(c => c.BlockName == "BTC"), It.IsAny<CancellationToken>()),
			Times.AtLeastOnce());
		mediatorMock.Verify(
			m => m.Send(It.Is<SaveBlockCommand>(c => c.BlockName == "ETH"), It.IsAny<CancellationToken>()),
			Times.AtLeastOnce());
	}
}
