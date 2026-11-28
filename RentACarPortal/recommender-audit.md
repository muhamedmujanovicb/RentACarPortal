# Recommender audit

Based on commit `8c30335`. Findings come from reading the code.

## What is recommended, and to whom
- **Intended:** vehicles from one chosen rental company, recommended to a logged-in client.
- **Currently:** nothing is recommended. The form loads, but the `GetRecommendation` action is commented out.

## Where it appears
1. User dashboard: the "Recommendor" card
2. `RecommendorController.Index`: loads company names
3. `Views/Recommendor/Recommendor.cshtml`: the input form
4. `Views/Recommendor/Recommendations.cshtml`: the intended results page (the old code points to a different folder)

## Old algorithm (commented out)
1. Take the chosen company's vehicles.
2. Filter by seats, child safety (if children are travelling) and trip budget.
3. Score by drivetrain (blizzard or off-road), vehicle type (elderly passengers, long trips), dual-zone AC (long trips) and GPS.
4. Sort by score, highest first.

It is rule-based (knowledge-based). It does not use booking history.

## Why it cannot simply be uncommented
- It uses properties that don't exist (`Score`, `TypeOfVehicle`, `rentalFirm`) and compares a `Company` object to a name.
- Letter case differs (`awd` is stored, `AWD` is checked; the same applies to `4wd`, `2wd` and `dual`).
- Vehicle type names don't match the database (for example `SUV / Terenac` and `SUV`).
- `distance / 100` is integer division.
- `driveTerrain` is checked for `offroad`, which is a `terrainType` value.
- The results page prints lookup objects instead of their names, and the query doesn't load them.
- It doesn't filter by availability, and uses one fuel price for diesel and petrol.
- These inputs are unused: `seats`, `fuelConsumption`, `dailyRate`, `childrenSafety`, `bootSpace`, `acType`, `terrainType`.

## Available data

### Vehicle
| Purpose | Fields |
|---|---|
| Identity and ownership | `Id`, `CompanyId`, `RegisterNumberOfVehicle` |
| Lookups | `VehicleMakeId`, `VehicleModelId`, `VehicleTypeId` |
| Capacity | `NumberOfSeats`, `BootSpace` |
| Technical | `Year`, `IsDiesel`, `FuelEfficiency`, `FuelTankSize`, `DriveTerrain` |
| Features | `ACtype`, `HasNavigation`, `HasChildrenSafety`, `HasInsurance` |
| Price and availability | `DailyRate`, `Status`, `HoldExpiresAt` |
| Concurrency | `Version` |

`BootSpace`, `DriveTerrain` and `ACtype` are plain strings. There is no transmission field.

### Contract
| Purpose | Fields |
|---|---|
| Links | `Id`, `ClientId` (optional), `VehicleId` (optional), `CompanyId` (optional) |
| History | `Status`, `RentalStartDate`, `RentalEndDate`, `TotalPrice` |
| Vehicle snapshot | `RegisterNumberOfVehicle`, `TypeOfVehicle` |
| Rental details | `RentalStation`, `RentalStartPlace`, `RentalEndPlace`, `RentalStartTime`, `RentalEndTime` |
| Options and condition | `Insurance`, `Deposit`, `FuelRecieved`, `FuelReturned`, `FullTankSizeLiquid` |
| Notes | `Comment`, `Remarks` |
| Personal data, not needed for recommendations | `DriverFullName`, `RentDriver`, `Address`, `Telephone`, `PassportNumber`, `PlaceOfIssue`, `DateOfIssue`, `DateOfBirth`, `PersonalNumber`, `DrivingLicenseNumber` |

### Client
- Useful: `Id`, `Contracts`
- Account data, not needed for recommendations: `Username`, `Password`, `Email`, `IsEmailVerified`, verification and reset token fields

## Data gaps
- Declined and expired requests are deleted.
- Contracts created by a company have no `ClientId`, `VehicleId` or `TotalPrice`. They can be matched to a vehicle only by registration number.
- In client bookings, `TypeOfVehicle` stores the **model name**, not the vehicle type.
- There is no rating, feedback or add-on model.
- Contracts have no creation timestamp.
- Trip inputs from the recommender form are not stored.

## Open questions for my advisor
- [ ] **Same collection:** What did you mean: the same company's fleet, vehicle category, brand, or something else?
- [ ] **History:** Is this different from "customer past history"? Does it mean one client's bookings, all bookings, or other activity such as views?