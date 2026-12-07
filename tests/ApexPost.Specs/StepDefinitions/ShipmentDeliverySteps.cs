using System.Net;
using System.Net.Http.Json;
using ApexPost.Api.IntegrationTests;
using ApexPost.Api.Models;
using ApexPost.Domain.Enums;
using ApexPost.Specs.Support;
using Reqnroll;
using ShipmentApi = ApexPost.Api.IntegrationTests.Api;

namespace ApexPost.Specs.StepDefinitions;

// A shipment's journey through version 1 of the Shipment API, end to end: the
// role rules of the JWT, the status transition rule, the application service
// and SQL Server. The full 36-pair matrix stays in ShipmentStatusTransitionRuleTests;
// these are the business examples of it.
[Binding]
public sealed class ShipmentDeliverySteps(ShipmentApiContext api)
{
	// The order a parcel moves in. Delivered and Failed both follow OutForDelivery.
	private static readonly ShipmentStatus[] Journey =
		[ShipmentStatus.PickedUp, ShipmentStatus.InTransit, ShipmentStatus.OutForDelivery];

	private readonly List<HttpStatusCode> _stepResults = [];

	[Given("an administrator has registered shipment {string}")]
	public async Task GivenAnAdministratorHasRegisteredTheShipment(string trackingNumber)
	{
		api.Client.WithToken(TestTokens.Admin());
		await api.Client.CreateAsync(trackingNumber);
	}

	[Given("I am signed in to the Shipment API as a courier")]
	public void GivenSignedInAsACourier() =>
		api.Client.WithToken(TestTokens.Courier());

	[Given("I am signed in to the Shipment API as an administrator who is not a courier")]
	public void GivenSignedInAsAnAdministratorOnly() =>
		api.Client.WithToken(TestTokens.Admin());

	[Given("shipment {string} has reached {string}")]
	public Task GivenTheShipmentHasReached(string trackingNumber, string status) =>
		api.Client.AdvanceAsync(trackingNumber, PathTo(Enum.Parse<ShipmentStatus>(status)));

	[When("I record these steps for shipment {string}:")]
	public async Task WhenIRecordTheseSteps(string trackingNumber, DataTable steps)
	{
		foreach (var row in steps.Rows)
		{
			using var response = await ChangeStatusAsync(trackingNumber, row["status"]);
			_stepResults.Add(response.StatusCode);
		}
	}

	[When("I record status {string} for shipment {string}")]
	public async Task WhenIRecordTheStatus(string status, string trackingNumber) =>
		api.ResponseOrNull = await ChangeStatusAsync(trackingNumber, status);

	[Then("every step is accepted")]
	public void ThenEveryStepIsAccepted()
	{
		Assert.NotEmpty(_stepResults);
		Assert.All(_stepResults, status => Assert.Equal(HttpStatusCode.OK, status));
	}

	[Then("the step is accepted")]
	public void ThenTheStepIsAccepted() =>
		Assert.Equal(HttpStatusCode.OK, api.Response.StatusCode);

	[Then("the step is refused because a shipment cannot move from {string} to {string}")]
	public async Task ThenTheStepIsRefusedForTheTransition(string current, string requested)
	{
		var problem = await api.Response.AssertProblemAsync(HttpStatusCode.Conflict);

		Assert.Equal(
			$"A shipment cannot move from {current} to {requested}.",
			problem.GetProperty("detail").GetString());
	}

	[Then("the step is refused because I am not allowed to make this change")]
	[Then("the shipment is refused because I am not allowed to make this change")]
	public Task ThenTheRequestIsForbidden() =>
		api.Response.AssertProblemAsync(HttpStatusCode.Forbidden);

	[Then("shipment {string} has status {string}")]
	public async Task ThenTheShipmentHasStatus(string trackingNumber, string status)
	{
		var shipment = await api.Client.GetFromJsonAsync<ShipmentResponse>(
			ShipmentApi.Shipment(trackingNumber));

		Assert.NotNull(shipment);
		Assert.Equal(Enum.Parse<ShipmentStatus>(status), shipment.Status);
	}

	[Then("no shipment {string} exists")]
	public async Task ThenNoShipmentExists(string trackingNumber)
	{
		using var response = await api.Client.GetAsync(ShipmentApi.Shipment(trackingNumber));

		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
	}

	// The accepted steps that bring a new shipment to the given status.
	private static ShipmentStatus[] PathTo(ShipmentStatus status) => status switch
	{
		ShipmentStatus.Created => [],
		ShipmentStatus.Delivered or ShipmentStatus.Failed => [.. Journey, status],
		_ => Journey[..(Array.IndexOf(Journey, status) + 1)]
	};

	private Task<HttpResponseMessage> ChangeStatusAsync(string trackingNumber, string status) =>
		api.Client.PatchAsJsonAsync(
			ShipmentApi.Status(trackingNumber), new { status = Enum.Parse<ShipmentStatus>(status) });
}
