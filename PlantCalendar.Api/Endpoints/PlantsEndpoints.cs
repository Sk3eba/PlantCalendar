using PlantCalendar.Api.Data;
using PlantCalendar.Api.DTOs;
using PlantCalendar.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace PlantCalendar.Api.Endpoints;

public static class PlantsEndpoints
{
    const string GetPlantEndpointName = "GetPlant";
    public static void MapPlantsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/plants");

        // GET /plants
        group.MapGet("/", async (PlantCalendarContext dbContext) =>
        {
            var plants = await dbContext.Plants
                .AsNoTracking()
                .ToListAsync();

            return plants.Select(plant => new PlantSummaryDto(
                plant.Id,
                plant.Name,
                plant.WateringFrequencyDays,
                plant.SpeciesName,
                plant.LastWateredAt is null
                    ? null
                    : DateTime.SpecifyKind(
                        plant.LastWateredAt.Value,
                        DateTimeKind.Utc
                    ).AddDays(plant.WateringFrequencyDays)
            )).ToList();
        });

        // GET /plants/1
        group.MapGet("/{id}", async (int id, PlantCalendarContext dbContext) => 
        {
            var plant = await dbContext.Plants.FindAsync(id);

            return plant is null ? Results.NotFound() : Results.Ok(
                new PlantDetailsDto(
                    plant.Id,
                    plant.Name,
                    plant.WateringFrequencyDays,
                    plant.SpeciesName
                )
            );
        })
        .WithName(GetPlantEndpointName);

        // POST /plants
        group.MapPost("/", async (CreatePlantDto newPlant, PlantCalendarContext dbContext) =>
        {   
            Plant plant = new()
            {
                Name = newPlant.Name,
                SpeciesName = newPlant.SpeciesName,
                WateringFrequencyDays = newPlant.WateringFrequencyDays
            };

            dbContext.Plants.Add(plant);
            await dbContext.SaveChangesAsync();

            PlantDetailsDto plantDto = new(
                plant.Id,
                plant.Name,
                plant.WateringFrequencyDays,
                plant.SpeciesName
            );

            return Results.CreatedAtRoute(GetPlantEndpointName, new { id = plantDto.Id }, plantDto);
        });

        // PUT /plants/1
        group.MapPut("/{id}", async (int id, UpdatePlantDto updatedPlant, PlantCalendarContext dbContext) =>
        {
            var existingPlant = await dbContext.Plants.FindAsync(id);

            if (existingPlant is null) return Results.NotFound();

            existingPlant.Name = updatedPlant.Name;
            existingPlant.WateringFrequencyDays = updatedPlant.WateringFrequencyDays;
            existingPlant.SpeciesName = updatedPlant.SpeciesName;

            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });

        // DELETE /plants/1
        group.MapDelete("/{id}", async (int id, PlantCalendarContext dbContext) =>
        {
            await dbContext.Plants.Where(plant => plant.Id == id).ExecuteDeleteAsync();

            return Results.NoContent();
        });


        group.MapPost("/{id:int}/water", async (int id, PlantCalendarContext dbContext) =>
        {
            var plant = await dbContext.Plants.FindAsync(id);

            if (plant is null) return Results.NotFound();

            plant.LastWateredAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });

        // GET /calendar/watering
        app.MapGet("/calendar/watering", async (PlantCalendarContext dbContext) =>
        {
            var wateredPlants = await dbContext.Plants
                .Where(plant => plant.LastWateredAt != null)
                .AsNoTracking()
                .ToListAsync();

            return wateredPlants
                .Select(plant => new WateringReminderDto(
                    plant.Id,
                    plant.Name,
                    plant.SpeciesName,
                    DateTime.SpecifyKind(
                        plant.LastWateredAt!.Value,
                        DateTimeKind.Utc
                    ).AddDays(plant.WateringFrequencyDays)
                ))
                .OrderBy(reminder => reminder.WateringDate)
                .ToList();
        });
    }
}
