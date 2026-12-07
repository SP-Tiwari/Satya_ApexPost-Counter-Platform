@shipment-api
Feature: Shipment delivery journey
	As an ApexPost courier
	I want each step of a parcel's journey recorded only in the order it really happens
	So that customers and counter staff can trust the status they see

	Runs against the Shipment API in memory, on a disposable SQL Server database.
	An administrator registers the parcel; only a courier may change its status.

Background:
	Given an administrator has registered shipment "APX-30000001"
	And I am signed in to the Shipment API as a courier

Scenario: A parcel is delivered after every step of its journey
	When I record these steps for shipment "APX-30000001":
		| status         |
		| PickedUp       |
		| InTransit      |
		| OutForDelivery |
		| Delivered      |
	Then every step is accepted
	And shipment "APX-30000001" has status "Delivered"

Scenario: A parcel that cannot be delivered is marked as failed
	Given shipment "APX-30000001" has reached "OutForDelivery"
	When I record status "Failed" for shipment "APX-30000001"
	Then the step is accepted
	And shipment "APX-30000001" has status "Failed"

Scenario Outline: A step that does not follow the parcel's journey is refused
	Given shipment "APX-30000001" has reached "<current>"
	When I record status "<requested>" for shipment "APX-30000001"
	Then the step is refused because a shipment cannot move from "<current>" to "<requested>"
	And shipment "APX-30000001" has status "<current>"

	Examples: Skipping a step
		| current  | requested      |
		| Created  | InTransit      |
		| Created  | Delivered      |
		| PickedUp | OutForDelivery |

	Examples: Going back
		| current   | requested |
		| PickedUp  | Created   |
		| Delivered | InTransit |

	Examples: Changing a final status
		| current   | requested      |
		| Delivered | Failed         |
		| Failed    | OutForDelivery |

Scenario: An administrator cannot record a delivery step
	Given I am signed in to the Shipment API as an administrator who is not a courier
	When I record status "PickedUp" for shipment "APX-30000001"
	Then the step is refused because I am not allowed to make this change
	And shipment "APX-30000001" has status "Created"

Scenario: A courier cannot register a shipment
	When I create shipment "APX-30000002" weighing 2 kg
	Then the shipment is refused because I am not allowed to make this change
	And no shipment "APX-30000002" exists
