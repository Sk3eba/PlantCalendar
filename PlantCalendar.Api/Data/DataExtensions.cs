using Microsoft.EntityFrameworkCore;
using PlantCalendar.Api.Model;
using System.Text.Json;

namespace PlantCalendar.Api.Data;

public static class DataExtensions
{
    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PlantCalendarContext>();
        dbContext.Database.Migrate();
    }

    public static void AddPlantCalendarDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("PlantCalendar");
        
        var catalogPath = Path.Combine(
            builder.Environment.ContentRootPath,
            "Data",
            "species.json"
        );

        builder.Services.AddSqlite<PlantCalendarContext>(
            connString,
            optionsAction: options => options.UseSeeding((context, _) =>
            {
                var speciesNames = JsonSerializer.Deserialize<string[]>(
                    File.ReadAllText(catalogPath)
                ) ?? throw new InvalidDataException(
                    $"Nie można odczytać katalogu gatunków: {catalogPath}"
                );

                var speciesSet = context.Set<Species>();

                var existingNames = speciesSet
                    .Select(species => species.Name)
                    .ToList()
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var missingSpecies = speciesNames
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Where(name => !existingNames.Contains(name))
                    .Select(name => new Species { Name = name })
                    .ToArray();

                if (missingSpecies.Length > 0)
                {
                    speciesSet.AddRange(missingSpecies);
                    context.SaveChanges();
                }
            })
        );
    }
}
