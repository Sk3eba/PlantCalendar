namespace PlantCalendar.Api.Model;

public class Plant
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int WateringFrequencyDays { get; set; }
    public required string SpeciesName { get; set; }
    public DateTime? LastWateredAt { get; set; }
}
