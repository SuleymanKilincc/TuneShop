using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

Vehicle car1 = new Vehicle("Coupe GT", 200, 250, 1250, VehicleType.Sport, 2018);

car1.AddStockPart(new Engine
{
    Name = "Factory 2.0",
    Horsepower = 200,
    Torque = 250,
    Cylinders = 4,
    DisplacementCc = 1998,
    MaxRpm = 6500,
    FuelType = FuelType.Petrol,
    Weight = 150,
    Price = 0
});
car1.AddStockPart(new Tire
{
    Name = "Factory Tires",
    Diameter = 17,
    Width = 215,
    AspectRatio = 45,
    TireType = TireType.Street,
    Weight = 18,
    Price = 0
});
car1.AddStockPart(new Brake
{
    Name = "Factory Brakes",
    Diameter = 300,
    PadThickness = 12,
    RotorThickness = 24,
    BrakeType = BrakeType.Street,
    Weight = 12,
    Price = 0
});

Build build1 = new Build(car1);

Vehicle car2 = new Vehicle("Sedan LX", 150, 200, 1500, VehicleType.Sport, 2019);
Build build2 = new Build(car2);

Engine engine = new Engine
{
    Name = "V8 Turbo",
    Horsepower = 400,
    Torque = 500,
    Cylinders = 8,
    DisplacementCc = 4000,
    MaxRpm = 7000,
    FuelType = FuelType.Petrol,
    Weight = 250,
    Price = 8000
};

Tire tire = new Tire
{
    Name = "Performance Tires",
    Diameter = 20,
    Width = 250,
    AspectRatio = 35,
    TireType = TireType.Sport,
    Weight = 20,
    Price = 500
};

Brake brake = new Brake
{
    Name = "High-Performance Brakes",
    Diameter = 350,
    PadThickness = 30,
    RotorThickness = 20,    
    BrakeType = BrakeType.Sport,
    Weight = 15,
    Price = 1000
};


build1.AddPart(engine);
build1.AddPart(tire);
build1.AddPart(brake);


Console.WriteLine(build1.GetTotalWeight());       
Console.WriteLine(build1.GetTotalPrice());        
Console.WriteLine(build1.GetTotalHorsepower());  
Console.WriteLine(build1.GetTotalTorque());       
Console.WriteLine(build2.GetAveragePartScore());  

build1.RemovePart(engine);
Console.WriteLine(build1.GetTotalHorsepower());
Console.WriteLine(build1.Upgrades.Count);
Console.WriteLine(build1.GetInstalledPart(PartCategory.Engine)?.Name);

Console.WriteLine(build1.GetAveragePartScore());   
Console.WriteLine(build1.GetTotalWeight());        

var newTire = new Tire {
    Name = "Race Tires",
    Diameter = 20,
    Width = 250,
    AspectRatio = 35,
    TireType = TireType.Sport,
    Weight = 25,
    Price = 600
};
build1.ReplacePart(newTire);
Console.WriteLine(build1.GetTotalWeight());        
Console.WriteLine(build1.Upgrades.Count);

try { build1.RemovePart(engine); }                
catch (InvalidOperationException ex) { Console.WriteLine(ex.Message); }

try
{
    build1.AddPart(engine);              
    Console.WriteLine(build1.Upgrades.Count);

    build1.AddPart(engine);              
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

// Turbo on a car that had none from the factory.
Build build3 = new Build(car1);
build3.AddPart(new Turbo
{
    Name = "Street Turbo Kit",
    BoostBar = 0.8,
    Weight = 25,
    Price = 2500
});

Console.WriteLine(build3.GetTotalHorsepower());
Console.WriteLine(build3.GetTotalTorque());
Console.WriteLine(build3.GetTotalWeight());

try
{
    var unsafeTurbo = new Turbo { Name = "Too Much", BoostBar = 5, Weight = 25, Price = 1 };
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine("Rejected: boost out of range");
}

// An intercooler only makes sense next to a turbo.
var intercooler = new Intercooler
{
    Name = "Front Mount Intercooler",
    TemperatureDropC = 40,
    Weight = 8,
    Price = 900
};
build3.AddPart(intercooler);

Console.WriteLine(build3.GetTotalHorsepower());
Console.WriteLine(build3.GetTotalTorque());
Console.WriteLine(build3.GetTotalWeight());

try { build3.RemovePart(build3.GetInstalledPart(PartCategory.Turbo)!); }
catch (InvalidOperationException ex) { Console.WriteLine(ex.Message); }

try { build2.AddPart(intercooler); }
catch (InvalidOperationException ex) { Console.WriteLine(ex.Message); }

// Breathing upgrades on a car without a turbo.
car1.AddStockPart(new Intake { Name = "Factory Airbox", IntakeType = IntakeType.Stock, Weight = 3, Price = 0 });

Build build4 = new Build(car1);
build4.AddPart(new Intake { Name = "Cold Air Kit", IntakeType = IntakeType.ColdAir, Weight = 4, Price = 350 });

Console.WriteLine(build4.GetTotalHorsepower());
Console.WriteLine(build4.GetTotalTorque());
Console.WriteLine(build4.GetTotalWeight());

car1.AddStockPart(new Exhaust { Name = "Factory Exhaust", ExhaustType = ExhaustType.Stock, Weight = 28, Price = 0 });
build4.AddPart(new Exhaust { Name = "Steel Cat-Back", ExhaustType = ExhaustType.CatBack, Weight = 18, Price = 1200 });

Console.WriteLine(build4.GetTotalHorsepower());
Console.WriteLine(build4.GetTotalTorque());
Console.WriteLine(build4.GetTotalWeight());
Console.WriteLine(build4.GetTotalPrice());

// Software on top of the intake and exhaust.
build4.AddPart(new EcuSoftware { Name = "Street Map", Stage = EcuStage.Stage1, Weight = 0, Price = 1500 });

Console.WriteLine(build4.GetTotalHorsepower());
Console.WriteLine(build4.GetTotalTorque());
Console.WriteLine(build4.GetTotalWeight());
Console.WriteLine(build4.GetTotalPrice());

// A faster gearbox changes shift time and weight, not engine power.
car1.AddStockPart(new Transmission { Name = "Factory Manual", TransmissionType = TransmissionType.Manual, GearCount = 6, Weight = 45, Price = 0 });
Build build5 = new Build(car1);

if (build5.GetInstalledPart(PartCategory.Transmission) is Transmission factoryBox)
    Console.WriteLine(factoryBox.ShiftTimeMs);

build5.AddPart(new Transmission { Name = "Seven Speed DCT", TransmissionType = TransmissionType.DualClutch, GearCount = 7, Weight = 70, Price = 4000 });

if (build5.GetInstalledPart(PartCategory.Transmission) is Transmission newBox)
    Console.WriteLine(newBox.ShiftTimeMs);

Console.WriteLine(build5.GetTotalHorsepower());
Console.WriteLine(build5.GetTotalWeight());
Console.WriteLine(build5.GetAveragePartScore());

try
{
    var oneSpeed = new Transmission { Name = "One Speed", TransmissionType = TransmissionType.Manual, GearCount = 1, Weight = 20, Price = 1 };
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine("Rejected: gear count out of range");
}

// Suspension changes handling, not engine power.
car1.AddStockPart(new Suspension { Name = "Factory Suspension", SuspensionType = SuspensionType.Stock, DropMm = 0, Weight = 40, Price = 0 });
Build build6 = new Build(car1);

var coilover = new Suspension { Name = "Street Coilovers", SuspensionType = SuspensionType.Coilover, DropMm = 40, Weight = 36, Price = 1800 };
build6.AddPart(coilover);

Console.WriteLine(build6.GetHandlingGainPercent());
Console.WriteLine(build6.GetTotalHorsepower());
Console.WriteLine(build6.GetTotalWeight());
Console.WriteLine(build6.GetTotalPrice());

build6.RemovePart(coilover);
Console.WriteLine(build6.GetHandlingGainPercent());

try
{
    var slammed = new Suspension { Name = "Too Low", SuspensionType = SuspensionType.Coilover, DropMm = 200, Weight = 36, Price = 1 };
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine("Rejected: drop out of range");
}

// Bigger wheels need tires of the same size.
car1.AddStockPart(new Wheel { Name = "Factory Alloys", Material = WheelMaterial.Alloy, Diameter = 17, Weight = 40, Price = 0 });
Build build7 = new Build(car1);
build7.AddPart(new Wheel { Name = "Forged Set", Material = WheelMaterial.Forged, Diameter = 18, Weight = 34, Price = 3000 });

foreach (string problem in build7.GetProblems())
    Console.WriteLine(problem);

build7.AddPart(new Tire { Name = "Sport 18", Width = 225, AspectRatio = 40, Diameter = 18, TireType = TireType.Sport, Weight = 19, Price = 800 });

Console.WriteLine(build7.GetProblems().Count);
Console.WriteLine(build7.GetHandlingGainPercent());
Console.WriteLine(build7.GetTotalWeight());
Console.WriteLine(build7.GetTotalPrice());

try
{
    var tooBig = new Wheel { Name = "Too Big", Material = WheelMaterial.Alloy, Diameter = 30, Weight = 40, Price = 1 };
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine("Rejected: wheel size out of range");
}

// Stripping the interior: 60 kg comes out, 14 kg of bucket seats go back in.
Build build8 = new Build(car1);
var lightSeats = new WeightReduction { Name = "Bucket Seats", Level = WeightReductionLevel.Sport, Weight = 14, Price = 2200 };
build8.AddPart(lightSeats);

Console.WriteLine(build8.GetTotalWeight());
Console.WriteLine(build8.GetTotalHorsepower());
Console.WriteLine(build8.GetTotalPrice());

build8.RemovePart(lightSeats);
Console.WriteLine(build8.GetTotalWeight());

// Paint costs money but must not drag the performance score down.
Build build9 = new Build(car1);
build9.AddPart(new Paint { Name = "Respray", Color = "Midnight Blue", Finish = PaintFinish.Metallic, Weight = 0, Price = 1500 });

Console.WriteLine(build9.GetAveragePartScore());
Console.WriteLine(build9.GetTotalPrice());

build9.AddPart(coilover);
Console.WriteLine(build9.GetAveragePartScore());

try
{
    var noColor = new Paint { Name = "Blank", Color = " ", Finish = PaintFinish.Solid, Weight = 0, Price = 1 };
}
catch (ArgumentException)
{
    Console.WriteLine("Rejected: paint without a color");
}

// This car left the factory with a lip spoiler. Taking it off trades grip for speed.
car1.AddStockPart(new Spoiler { Name = "Factory Lip", SpoilerType = SpoilerType.Lip, Weight = 3, Price = 0 });
Build build10 = new Build(car1);
build10.AddPart(new Spoiler { Name = "Spoiler Delete", SpoilerType = SpoilerType.None, Weight = 0, Price = 400 });

Console.WriteLine(build10.GetHandlingGainPercent());
Console.WriteLine(build10.GetTopSpeedChangePercent());
Console.WriteLine(build10.GetTotalWeight());

build10.ReplacePart(new Spoiler { Name = "Carbon GT Wing", SpoilerType = SpoilerType.GtWing, Weight = 8, Price = 1200 });

Console.WriteLine(build10.GetHandlingGainPercent());
Console.WriteLine(build10.GetTopSpeedChangePercent());
Console.WriteLine(build10.GetTotalWeight());

// Body kits are not all upgrades: the show kit only costs speed.
car1.AddStockPart(new BodyKit { Name = "Factory Bumpers", BodyKitType = BodyKitType.Stock, Weight = 20, Price = 0 });
Build build11 = new Build(car1);
build11.AddPart(new BodyKit { Name = "Show Kit", BodyKitType = BodyKitType.Show, Weight = 30, Price = 1500 });

Console.WriteLine(build11.GetHandlingGainPercent());
Console.WriteLine(build11.GetTopSpeedChangePercent());

build11.ReplacePart(new BodyKit { Name = "Splitter and Diffuser", BodyKitType = BodyKitType.Aero, Weight = 24, Price = 2500 });

Console.WriteLine(build11.GetHandlingGainPercent());
Console.WriteLine(build11.GetTopSpeedChangePercent());

build11.ReplacePart(new BodyKit { Name = "Smooth Bumpers", BodyKitType = BodyKitType.LowDrag, Weight = 18, Price = 1800 });

Console.WriteLine(build11.GetHandlingGainPercent());
Console.WriteLine(build11.GetTopSpeedChangePercent());

// Fitting takes shop time, charged by the hour on top of the parts.
Build build12 = new Build(car1);
build12.AddPart(new Turbo { Name = "Street Turbo Kit", BoostBar = 0.8, Weight = 25, Price = 2500, LaborHours = 12 });
build12.AddPart(new Intercooler { Name = "Front Mount Intercooler", TemperatureDropC = 40, Weight = 8, Price = 900, LaborHours = 5.5m });

Console.WriteLine(build12.GetTotalLaborHours());
Console.WriteLine(build12.GetTotalLaborCost(40));
Console.WriteLine(build12.GetGrandTotal(40));

// A part with no labor hours set costs nothing to fit.
build12.ReplacePart(new Intercooler { Name = "Bolt-on Intercooler", TemperatureDropC = 30, Weight = 6, Price = 700 });
Console.WriteLine(build12.GetTotalLaborCost(40));

try { build12.GetTotalLaborCost(-1); }
catch (ArgumentOutOfRangeException) { Console.WriteLine("Rejected: negative hourly rate"); }

try { var broken = new Spoiler { Name = "Broken", SpoilerType = SpoilerType.Lip, Weight = 1, Price = 1, LaborHours = -2 }; }
catch (ArgumentOutOfRangeException) { Console.WriteLine("Rejected: negative labor hours"); }

// The same ECU map gains much more with a turbo than without one.
Build build13 = new Build(car1);
build13.AddPart(new EcuSoftware { Name = "Stage 1 Map", Stage = EcuStage.Stage1, Weight = 0, Price = 1500 });

Console.WriteLine(build13.GetTotalHorsepower());
Console.WriteLine(build13.GetTotalTorque());

build13.AddPart(new Turbo { Name = "Street Turbo Kit", BoostBar = 0.8, Weight = 25, Price = 2500 });

Console.WriteLine(build13.GetTotalHorsepower());
Console.WriteLine(build13.GetTotalTorque());

build13.ReplacePart(new EcuSoftware { Name = "Stage 2 Map", Stage = EcuStage.Stage2, Weight = 0, Price = 2800 });

Console.WriteLine(build13.GetTotalHorsepower());
Console.WriteLine(build13.GetTotalTorque());

// Dyno run: the curve peaks exactly at the build's torque and horsepower.
Build stockBuild = new Build(car1);
DynoCurve stockCurve = DynoCalculator.Calculate(stockBuild);

Console.WriteLine(stockCurve.RedlineRpm);
Console.WriteLine($"{stockCurve.PeakPower.Horsepower} hp at {stockCurve.PeakPower.Rpm}");
Console.WriteLine($"{stockCurve.PeakTorque.Torque} Nm at {stockCurve.PeakTorque.Rpm}");

// Turbo build: torque comes earlier and the curve is fatter.
DynoCurve turboCurve = DynoCalculator.Calculate(build13);

Console.WriteLine(turboCurve.RedlineRpm);
Console.WriteLine($"{turboCurve.PeakPower.Horsepower} hp at {turboCurve.PeakPower.Rpm}");
Console.WriteLine($"{turboCurve.PeakTorque.Torque} Nm at {turboCurve.PeakTorque.Rpm}");

foreach (DynoPoint point in stockCurve.Points.Where(p => p.Rpm % 1000 == 0))
    Console.WriteLine($"{point.Rpm} rpm: {point.Horsepower} hp, {point.Torque} Nm");

// Top speed from power, weight and drag.
Console.WriteLine(PerformanceCalculator.CalculateTopSpeedKmh(stockBuild));
Console.WriteLine(PerformanceCalculator.CalculateTopSpeedKmh(build13));
Console.WriteLine(PerformanceCalculator.CalculateTopSpeedKmh(build11));

// Same car with a slippery body: less drag, higher top speed.
Vehicle slippery = new Vehicle("Slippery GT", 200, 250, 1250, VehicleType.Sport, 2018) { DragCoefficient = 0.26 };
Console.WriteLine(PerformanceCalculator.CalculateTopSpeedKmh(new Build(slippery)));

try { car1.DragCoefficient = 0; }
catch (ArgumentOutOfRangeException) { Console.WriteLine("Rejected: drag coefficient out of range"); }

// Grip: tire compound and width first, then suspension, wheels and aero on top.
Console.WriteLine(stockBuild.GetGrip());

Build gripBuild = new Build(car1);
gripBuild.AddPart(new Tire { Name = "Sport Tires", Diameter = 17, Width = 255, AspectRatio = 40, TireType = TireType.Sport, Weight = 20, Price = 900 });
Console.WriteLine(gripBuild.GetGrip());

gripBuild.AddPart(new Suspension { Name = "Track Coilovers", SuspensionType = SuspensionType.Coilover, DropMm = 30, Weight = 12, Price = 2200 });
Console.WriteLine(gripBuild.GetGrip());

gripBuild.ReplacePart(new Tire { Name = "Slicks", Diameter = 17, Width = 265, AspectRatio = 35, TireType = TireType.Race, Weight = 22, Price = 1800 });
Console.WriteLine(gripBuild.GetGrip());
Console.WriteLine(gripBuild.GetInstalledPart(PartCategory.Tire)!.Describe());

// 0-100 km/h: engine curve, gears, shift time and tire traction all play a part.
Console.WriteLine(PerformanceCalculator.CalculateZeroToHundredSeconds(stockBuild));
Console.WriteLine(PerformanceCalculator.CalculateZeroToHundredSeconds(build13));
Console.WriteLine(PerformanceCalculator.CalculateZeroToHundredSeconds(build5));
Console.WriteLine(PerformanceCalculator.CalculateZeroToHundredSeconds(gripBuild));

// A weak car never reaches 100 km/h.
Vehicle weakCar = new Vehicle("City Mouse", 15, 30, 900, VehicleType.Street, 1990);
Console.WriteLine(PerformanceCalculator.CalculateZeroToHundredSeconds(new Build(weakCar)) is null ? "Cannot reach 100 km/h" : "Reaches 100 km/h");

// Power is wasted without grip: the turbo car with slick tires.
build13.AddPart(new Tire { Name = "Slicks", Diameter = 17, Width = 265, AspectRatio = 35, TireType = TireType.Race, Weight = 22, Price = 1800 });
Console.WriteLine(PerformanceCalculator.CalculateZeroToHundredSeconds(build13));

// Braking from 100 km/h: tires decide most of it, brakes decide how much of the tire is used.
Console.WriteLine(PerformanceCalculator.CalculateBrakingDistanceMeters(stockBuild));

Build brakeBuild = new Build(car1);
brakeBuild.AddPart(brake);
Console.WriteLine(PerformanceCalculator.CalculateBrakingDistanceMeters(brakeBuild));

brakeBuild.AddPart(new Tire { Name = "Slicks", Diameter = 17, Width = 265, AspectRatio = 35, TireType = TireType.Race, Weight = 22, Price = 1800 });
Console.WriteLine(PerformanceCalculator.CalculateBrakingDistanceMeters(brakeBuild));

// Performance class: one rating to compare builds at a glance.
foreach (Build rated in new[] { stockBuild, build13, new Build(weakCar) })
{
    PerformanceRating rating = PerformanceCalculator.CalculateRating(rated);
    Console.WriteLine($"{rated.Vehicle.Model}: {rating.Class} {rating.Index}");
}

// Compatibility: a disc too big for the rim, and high boost without an intercooler.
Build fitBuild = new Build(car1);
fitBuild.AddPart(new Brake { Name = "Big Brake Kit", Diameter = 380, PadThickness = 15, RotorThickness = 32, BrakeType = BrakeType.Race, Weight = 18, Price = 3000 });
fitBuild.AddPart(new Turbo { Name = "Big Turbo", BoostBar = 1.4, Weight = 30, Price = 4000 });

foreach (string problem in fitBuild.GetProblems())
    Console.WriteLine(problem);

// Bigger wheels with matching tires and an intercooler solve both.
fitBuild.AddPart(new Wheel { Name = "19 Inch Forged", Material = WheelMaterial.Forged, Diameter = 19, Weight = 38, Price = 3500 });
fitBuild.AddPart(new Tire { Name = "19 Inch Sport", Diameter = 19, Width = 255, AspectRatio = 35, TireType = TireType.Sport, Weight = 23, Price = 1200 });
fitBuild.AddPart(new Intercooler { Name = "Front Mount", TemperatureDropC = 40, Weight = 8, Price = 900 });
Console.WriteLine($"Problems left: {fitBuild.GetProblems().Count}");
